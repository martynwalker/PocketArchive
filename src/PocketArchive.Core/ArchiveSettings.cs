using System.Text.Json;

namespace PocketArchive.Core;

public sealed class ArchiveSettings
{
    public string ArchiveRoot { get; set; } = Path.Combine(AppPaths.ProgramData, "Archive");
    public int PollMinutes { get; set; } = 15;
    public bool KeepHistory { get; set; } = true;
    public int RequestTimeoutSeconds { get; set; } = 60;

    public static ArchiveSettings Load()
    {
        AppPaths.Ensure();

        if (!File.Exists(AppPaths.SettingsFile))
        {
            var settings = new ArchiveSettings();
            settings.Save();
            return settings;
        }

        return JsonSerializer.Deserialize<ArchiveSettings>(
            File.ReadAllText(AppPaths.SettingsFile),
            JsonOptions) ?? new ArchiveSettings();
    }

    public void Save()
    {
        AppPaths.Ensure();
        var temp = AppPaths.SettingsFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, JsonOptions));
        File.Move(temp, AppPaths.SettingsFile, true);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };
}
