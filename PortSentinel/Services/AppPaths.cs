namespace PortSentinel.Services;

public static class AppPaths
{
    public static string AppDataRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PortSentinel");

    public static string BaselineFile => Path.Combine(AppDataRoot, "baseline.json");
    public static string SettingsFile => Path.Combine(AppDataRoot, "settings.json");
    public static string LogsDirectory => Path.Combine(AppDataRoot, "logs");

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(AppDataRoot);
        Directory.CreateDirectory(LogsDirectory);
    }
}
