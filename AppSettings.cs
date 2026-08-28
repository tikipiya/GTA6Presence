using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTA6Presence;

internal sealed class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string ApplicationId { get; set; } = "1542902680295448686";
    public string LargeImage { get; set; } = string.Empty;
    public string LargeImageText { get; set; } = "Grand Theft Auto VI";

    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "gta6-presence.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return new AppSettings();
            }

            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions)
                   ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
    }

    public bool HasValidApplicationId =>
        ApplicationId.Length is >= 17 and <= 20 && ApplicationId.All(char.IsDigit);
}
