namespace GTA6Presence;

internal sealed class PresenceApplicationContext : ApplicationContext
{
    private readonly Control _uiInvoker = new();
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _statusItem;
    private readonly long _startedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    private CancellationTokenSource? _clientCancellation;
    private AppSettings _settings;
    private bool _isExiting;

    public PresenceApplicationContext()
    {
        _ = _uiInvoker.Handle;
        _settings = AppSettings.Load();
        _statusItem = new ToolStripMenuItem("開始待ち") { Enabled = false };

        var menu = new ContextMenuStrip();
        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("設定...", null, (_, _) => ShowSettings());
        menu.Items.Add("今すぐ再接続", null, (_, _) => RestartClient());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("終了", null, (_, _) => Exit());

        _notifyIcon = new NotifyIcon
        {
            Text = "Grand Theft Auto VI Presence",
            Icon = SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => ShowSettings();

        if (!_settings.HasValidApplicationId)
        {
            BeginOnUiThread(() =>
            {
                if (!ShowSettings())
                {
                    Exit();
                }
            });
        }
        else
        {
            RestartClient();
        }
    }

    private bool ShowSettings()
    {
        if (_isExiting)
        {
            return false;
        }

        using var form = new SettingsForm(_settings);
        var result = form.ShowDialog();
        if (result == DialogResult.OK && form.WasSaved)
        {
            _settings = form.Settings;
            RestartClient();
            return true;
        }

        return false;
    }

    private void RestartClient()
    {
        _clientCancellation?.Cancel();
        _clientCancellation?.Dispose();
        _clientCancellation = new CancellationTokenSource();
        _ = MaintainConnectionAsync(_clientCancellation.Token);
    }

    private async Task MaintainConnectionAsync(CancellationToken cancellationToken)
    {
        var delaySeconds = 2;
        while (!cancellationToken.IsCancellationRequested && !_isExiting)
        {
            try
            {
                await using var client = new DiscordRpcClient();
                await client.RunAsync(_settings, _startedAtUnixSeconds, UpdateStatus, cancellationToken);
                delaySeconds = 2;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                UpdateStatus(ex.Message);
                WriteLog(ex);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
                delaySeconds = Math.Min(delaySeconds * 2, 30);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private void UpdateStatus(string message)
    {
        BeginOnUiThread(() =>
        {
            _statusItem.Text = message.Length > 70 ? message[..67] + "..." : message;
            _notifyIcon.Text = message.Length > 60 ? message[..57] + "..." : message;
        });
    }

    private static void WriteLog(Exception exception)
    {
        try
        {
            var logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GTA6Presence");
            Directory.CreateDirectory(logDirectory);
            File.AppendAllText(
                Path.Combine(logDirectory, "presence.log"),
                $"[{DateTimeOffset.Now:O}] {exception}\r\n");
        }
        catch
        {
            // Logging must never stop the tray application.
        }
    }

    private void BeginOnUiThread(Action action)
    {
        if (_uiInvoker.IsDisposed)
        {
            return;
        }

        if (_uiInvoker.InvokeRequired)
        {
            _uiInvoker.BeginInvoke(action);
        }
        else
        {
            action();
        }
    }

    private void Exit()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        _clientCancellation?.Cancel();
        _clientCancellation?.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _uiInvoker.Dispose();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_isExiting)
        {
            Exit();
        }

        base.Dispose(disposing);
    }
}
