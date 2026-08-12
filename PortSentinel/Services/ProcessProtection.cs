namespace PortSentinel.Services;

public static class ProcessProtection
{
    private static readonly HashSet<string> ProtectedProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "svchost", "csrss", "wininit", "winlogon", "services", "lsass", "smss", "System", "Registry"
    };

    private static readonly HashSet<int> ProtectedPids = [0, 4];

    public static bool IsProtected(string? processName, int? pid)
    {
        if (pid is int p && ProtectedPids.Contains(p))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(processName) && ProtectedProcessNames.Contains(processName))
        {
            return true;
        }

        return false;
    }

    public static bool CanKill(string? processName, int? pid) =>
        pid is > 0 && !IsProtected(processName, pid);
}
