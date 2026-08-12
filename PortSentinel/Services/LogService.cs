namespace PortSentinel.Services;

public static class LogService
{
    private static readonly object Lock = new();
    private const int MaxLogFiles = 5;
    private const long MaxLogBytes = 512 * 1024;

    public static void Info(string message) => Write("INFO", message);
    public static void Warning(string message) => Write("WARN", message);
    public static void Error(string message, Exception? ex = null)
    {
        var text = ex is null ? message : $"{message}{Environment.NewLine}{ex}";
        Write("ERROR", text);
    }

    private static void Write(string level, string message)
    {
        try
        {
            AppPaths.EnsureDirectories();
            var logFile = Path.Combine(AppPaths.LogsDirectory, $"portsentinel-{DateTime.UtcNow:yyyy-MM-dd}.log");
            lock (Lock)
            {
                RotateIfNeeded(logFile);
                File.AppendAllText(logFile, $"[{DateTime.UtcNow:O}] [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Never crash the app because logging failed.
        }
    }

    private static void RotateIfNeeded(string logFile)
    {
        if (!File.Exists(logFile))
        {
            return;
        }

        var info = new FileInfo(logFile);
        if (info.Length < MaxLogBytes)
        {
            return;
        }

        var directory = Path.GetDirectoryName(logFile)!;
        var baseName = Path.GetFileNameWithoutExtension(logFile);
        var rotated = Path.Combine(directory, $"{baseName}-{DateTime.UtcNow:HHmmss}.log");
        File.Move(logFile, rotated, overwrite: true);

        var oldLogs = Directory.GetFiles(directory, "portsentinel-*.log")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Skip(MaxLogFiles)
            .ToList();

        foreach (var old in oldLogs)
        {
            try
            {
                File.Delete(old);
            }
            catch
            {
                // Best effort cleanup.
            }
        }
    }
}
