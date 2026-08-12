using System.ComponentModel;
using System.Diagnostics;

namespace PortSentinel.Services;

public enum KillProcessResult
{
    Succeeded,
    AlreadyExited,
    AccessDenied,
    Failed
}

public sealed class KillProcessOutcome
{
    public required KillProcessResult Result { get; init; }
    public string? Message { get; init; }
}

public class ProcessKillService
{
    public KillProcessOutcome Kill(int pid, string? processName)
    {
        if (ProcessProtection.IsProtected(processName, pid))
        {
            return new KillProcessOutcome
            {
                Result = KillProcessResult.Failed,
                Message = $"Refused to stop protected process {processName ?? "unknown"} (PID {pid})."
            };
        }

        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill(entireProcessTree: false);
            try
            {
                process.WaitForExit(3000);
            }
            catch
            {
                // Best effort — process may already be gone.
            }

            return new KillProcessOutcome { Result = KillProcessResult.Succeeded };
        }
        catch (ArgumentException)
        {
            return new KillProcessOutcome { Result = KillProcessResult.AlreadyExited };
        }
        catch (Win32Exception)
        {
            return AccessDenied(processName);
        }
        catch (InvalidOperationException)
        {
            return AccessDenied(processName);
        }
        catch (UnauthorizedAccessException)
        {
            return AccessDenied(processName);
        }
        catch (Exception ex)
        {
            LogService.Error($"Failed to kill PID {pid}.", ex);
            return new KillProcessOutcome
            {
                Result = KillProcessResult.Failed,
                Message = $"Couldn't stop {processName ?? "process"} — {ex.Message}"
            };
        }
    }

    private static KillProcessOutcome AccessDenied(string? processName) =>
        new()
        {
            Result = KillProcessResult.AccessDenied,
            Message = $"Couldn't stop {processName ?? "process"} — try running PortSentinel as administrator"
        };
}
