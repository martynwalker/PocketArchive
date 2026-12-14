namespace PocketArchive.Core;

public static class AppPaths
{
    public static string ProgramData =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PocketArchive");

    public static string SettingsFile => Path.Combine(ProgramData, "settings.json");
    public static string SecretFile => Path.Combine(ProgramData, "api-key.dat");
    public static string StateFile => Path.Combine(ProgramData, "state.json");
    public static string LogDirectory => Path.Combine(ProgramData, "Logs");
    public static string SyncRequestFile => Path.Combine(ProgramData, "sync.now");

    public static void Ensure()
    {
        Directory.CreateDirectory(ProgramData);
        Directory.CreateDirectory(LogDirectory);
    }
}
