using System.Collections.Concurrent;
using System.Diagnostics;
using System.Management;
using System.Security.Cryptography.X509Certificates;
using PortSentinel.Models;

namespace PortSentinel.Services;

public sealed class ProcessInfoService
{
    private readonly ConcurrentDictionary<string, ProcessMetadata> _cache = new(StringComparer.Ordinal);

    private static readonly HashSet<int> CommonHttpPorts =
    [
        80, 443, 3000, 3001, 4000, 4173, 4200, 5000, 5001, 5173, 8000, 8080, 8081, 8443, 8888, 9000, 9090
    ];

    private static readonly HashSet<string> WebProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "node", "nodejs", "deno", "bun", "python", "pythonw", "nginx", "httpd", "apache",
        "iisexpress", "w3wp", "dotnet", "java", "php", "ruby", "caddy"
    };

    public ProcessMetadata? TryGetCached(int pid, DateTime startTimeUtc)
    {
        _cache.TryGetValue(CacheKey(pid, startTimeUtc), out var meta);
        return meta;
    }

    public async Task<ProcessMetadata> ResolveAsync(int pid, CancellationToken cancellationToken = default)
    {
        return await Task.Run(() => Resolve(pid), cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyDictionary<int, ProcessMetadata>> ResolveManyAsync(
        IEnumerable<int> pids,
        CancellationToken cancellationToken = default)
    {
        var distinct = pids.Where(p => p > 0).Distinct().ToList();
        var map = new ConcurrentDictionary<int, ProcessMetadata>();

        await Task.Run(() =>
        {
            Parallel.ForEach(
                distinct,
                new ParallelOptions
                {
                    CancellationToken = cancellationToken,
                    MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2)
                },
                pid =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    map[pid] = Resolve(pid);
                });
        }, cancellationToken).ConfigureAwait(false);

        return map;
    }

    public static bool IsLikelyHttpListener(int port, string? processName) =>
        CommonHttpPorts.Contains(port) ||
        (!string.IsNullOrWhiteSpace(processName) && WebProcessNames.Contains(processName));

    private ProcessMetadata Resolve(int pid)
    {
        DateTime startTimeUtc;
        try
        {
            using var process = Process.GetProcessById(pid);
            startTimeUtc = process.StartTime.ToUniversalTime();
        }
        catch
        {
            startTimeUtc = DateTime.MinValue;
        }

        var key = CacheKey(pid, startTimeUtc);
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        string? executablePath = null;
        string? commandLine = null;

        try
        {
            using var process = Process.GetProcessById(pid);
            try
            {
                executablePath = process.MainModule?.FileName;
            }
            catch
            {
                // Access denied for elevated / protected processes is expected.
            }
        }
        catch (Exception ex)
        {
            LogService.Warning($"Process open failed for PID {pid}: {ex.Message}");
        }

        TryFillFromWmi(pid, ref executablePath, ref commandLine);

        var signature = SignatureStatus.Unknown;
        if (!string.IsNullOrWhiteSpace(executablePath) && File.Exists(executablePath))
        {
            signature = CheckSignature(executablePath);
        }
        else if (pid > 0)
        {
            // Path unknown — treat as unsigned/unknown for UI purposes.
            signature = SignatureStatus.Unknown;
        }

        var meta = new ProcessMetadata(pid, startTimeUtc, executablePath, commandLine, signature);
        if (startTimeUtc != DateTime.MinValue)
        {
            _cache[key] = meta;
        }

        return meta;
    }

    private static void TryFillFromWmi(int pid, ref string? executablePath, ref string? commandLine)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                $"SELECT ExecutablePath, CommandLine FROM Win32_Process WHERE ProcessId = {pid}");
            using var results = searcher.Get();
            foreach (ManagementObject obj in results)
            {
                using (obj)
                {
                    executablePath ??= obj["ExecutablePath"] as string;
                    commandLine ??= obj["CommandLine"] as string;
                }

                break;
            }
        }
        catch (Exception ex)
        {
            LogService.Warning($"WMI process query failed for PID {pid}: {ex.Message}");
        }
    }

    private static SignatureStatus CheckSignature(string path)
    {
        try
        {
            var cert = X509Certificate.CreateFromSignedFile(path);
            return cert is not null ? SignatureStatus.Signed : SignatureStatus.Unsigned;
        }
        catch (Exception)
        {
            return SignatureStatus.Unsigned;
        }
    }

    private static string CacheKey(int pid, DateTime startTimeUtc) =>
        $"{pid}:{startTimeUtc.Ticks}";

    public void Prune(IEnumerable<(int Pid, DateTime StartTimeUtc)> live)
    {
        var liveKeys = new HashSet<string>(
            live.Select(x => CacheKey(x.Pid, x.StartTimeUtc)),
            StringComparer.Ordinal);

        foreach (var key in _cache.Keys.ToList())
        {
            if (!liveKeys.Contains(key))
            {
                _cache.TryRemove(key, out _);
            }
        }
    }
}
