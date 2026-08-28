using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace GTA6Presence;

internal sealed class DiscordRpcClient : IAsyncDisposable
{
    private const int OpHandshake = 0;
    private const int OpFrame = 1;
    private const int OpClose = 2;
    private const int OpPing = 3;
    private const int OpPong = 4;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private NamedPipeClientStream? _pipe;

    public async Task RunAsync(
        AppSettings settings,
        long startedAtUnixSeconds,
        Action<string> reportStatus,
        CancellationToken cancellationToken)
    {
        reportStatus("Discordを検索中...");
        _pipe = await ConnectToDiscordAsync(cancellationToken);
        reportStatus("Discordに接続中...");

        await WriteFrameAsync(
            OpHandshake,
            JsonSerializer.Serialize(new { v = 1, client_id = settings.ApplicationId }),
            cancellationToken);

        var handshake = await ReadFrameAsync(cancellationToken);
        if (handshake.OpCode == OpClose)
        {
            throw new InvalidOperationException(GetCloseMessage(handshake.Json));
        }

        if (handshake.OpCode != OpFrame || !ContainsEvent(handshake.Json, "READY"))
        {
            throw new InvalidOperationException("DiscordからREADY応答がありませんでした。");
        }

        var activity = new Dictionary<string, object?>
        {
            ["timestamps"] = new { start = startedAtUnixSeconds },
            ["instance"] = false
        };

        if (!string.IsNullOrWhiteSpace(settings.LargeImage))
        {
            activity["assets"] = new
            {
                large_image = settings.LargeImage.Trim(),
                large_text = string.IsNullOrWhiteSpace(settings.LargeImageText)
                    ? "Grand Theft Auto VI"
                    : settings.LargeImageText.Trim()
            };
        }

        var nonce = Guid.NewGuid().ToString("N");
        var payload = JsonSerializer.Serialize(new
        {
            cmd = "SET_ACTIVITY",
            args = new
            {
                pid = Environment.ProcessId,
                activity
            },
            nonce
        });

        await WriteFrameAsync(OpFrame, payload, cancellationToken);

        var response = await ReadFrameAsync(cancellationToken);
        if (response.OpCode == OpClose)
        {
            throw new InvalidOperationException(GetCloseMessage(response.Json));
        }

        if (response.OpCode != OpFrame || !ContainsCommand(response.Json, "SET_ACTIVITY"))
        {
            throw new InvalidOperationException("プレゼンスの設定がDiscordに受理されませんでした。");
        }

        reportStatus("表示中: Grand Theft Auto VI");

        while (!cancellationToken.IsCancellationRequested)
        {
            var frame = await ReadFrameAsync(cancellationToken);
            switch (frame.OpCode)
            {
                case OpPing:
                    await WriteFrameAsync(OpPong, frame.Json, cancellationToken);
                    break;
                case OpClose:
                    throw new InvalidOperationException(GetCloseMessage(frame.Json));
            }
        }
    }

    private static bool ContainsEvent(string json, string expected)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty("evt", out var value)
                   && value.GetString() == expected;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool ContainsCommand(string json, string expected)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty("cmd", out var value)
                   && value.GetString() == expected;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string GetCloseMessage(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("message", out var message))
            {
                return $"Discord接続エラー: {message.GetString()}";
            }
        }
        catch (JsonException)
        {
            // The fallback below is enough for malformed close frames.
        }

        return "Discordとの接続が終了しました。";
    }

    private static async Task<NamedPipeClientStream> ConnectToDiscordAsync(CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        for (var index = 0; index < 10; index++)
        {
            var pipe = new NamedPipeClientStream(
                ".",
                $"discord-ipc-{index}",
                PipeDirection.InOut,
                PipeOptions.Asynchronous);
            try
            {
                await pipe.ConnectAsync(400, cancellationToken);
                return pipe;
            }
            catch (Exception ex) when (ex is IOException or TimeoutException)
            {
                lastError = ex;
                await pipe.DisposeAsync();
            }
        }

        throw new IOException(
            "Discordデスクトップアプリが見つかりません。Discordを起動してから再接続してください。",
            lastError);
    }

    private async Task WriteFrameAsync(int opCode, string json, CancellationToken cancellationToken)
    {
        var pipe = _pipe ?? throw new InvalidOperationException("Discordに接続されていません。");
        var body = Encoding.UTF8.GetBytes(json);
        var header = new byte[8];
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(0, 4), opCode);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4, 4), body.Length);

        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await pipe.WriteAsync(header, cancellationToken);
            await pipe.WriteAsync(body, cancellationToken);
            await pipe.FlushAsync(cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task<(int OpCode, string Json)> ReadFrameAsync(CancellationToken cancellationToken)
    {
        var pipe = _pipe ?? throw new InvalidOperationException("Discordに接続されていません。");
        var header = new byte[8];
        await pipe.ReadExactlyAsync(header, cancellationToken);

        var opCode = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(0, 4));
        var length = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4, 4));
        if (length is < 0 or > 1024 * 1024)
        {
            throw new InvalidDataException("Discord IPCから不正なフレームを受信しました。");
        }

        var body = new byte[length];
        await pipe.ReadExactlyAsync(body, cancellationToken);
        return (opCode, Encoding.UTF8.GetString(body));
    }

    public async ValueTask DisposeAsync()
    {
        if (_pipe is not null)
        {
            await _pipe.DisposeAsync();
            _pipe = null;
        }

        _writeLock.Dispose();
    }
}
