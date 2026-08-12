using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using PortSentinel.Models;
using PortSentinel.Native;

namespace PortSentinel.Services;

public class PortScanService
{
    public List<PortEntry> ScanListeningPorts()
    {
        var results = new Dictionary<string, PortEntry>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> pidMap;
        Dictionary<int, int> portPidMap;

        try
        {
            pidMap = IpHlpApi.GetListeningPidMap();
            portPidMap = IpHlpApi.GetListeningPortPidMap();
        }
        catch (Exception ex)
        {
            LogService.Error("GetExtendedTcpTable failed; continuing without PID data.", ex);
            pidMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            portPidMap = new Dictionary<int, int>();
        }

        try
        {
            var properties = IPGlobalProperties.GetIPGlobalProperties();
            AddListeners(properties.GetActiveTcpListeners(), Protocol.Tcp, pidMap, portPidMap, results);
        }
        catch (Exception ex)
        {
            LogService.Error("IPGlobalProperties TCP listener scan failed.", ex);
        }

        return results.Values
            .OrderBy(p => p.Port)
            .ThenBy(p => p.Protocol)
            .ToList();
    }

    private static void AddListeners(
        IPEndPoint[] listeners,
        Protocol protocol,
        Dictionary<string, int> pidMap,
        Dictionary<int, int> portPidMap,
        Dictionary<string, PortEntry> results)
    {
        var now = DateTime.UtcNow;

        foreach (var endpoint in listeners)
        {
            var key = PortKey(endpoint.Port, protocol);
            var pidKey = $"{endpoint.Address}:{endpoint.Port}";
            if (!pidMap.TryGetValue(pidKey, out var pid) || pid <= 0)
            {
                portPidMap.TryGetValue(endpoint.Port, out pid);
            }
            var processName = ResolveProcessName(pid);

            if (results.TryGetValue(key, out var existing))
            {
                if (existing.Pid is null && pid > 0)
                {
                    results[key] = existing with
                    {
                        ProcessName = processName ?? existing.ProcessName,
                        Pid = pid
                    };
                }

                continue;
            }

            results[key] = new PortEntry(
                endpoint.Port,
                protocol,
                processName,
                pid > 0 ? pid : null,
                now,
                PortStatus.Baseline);
        }
    }

    private static string PortKey(int port, Protocol protocol) => $"{protocol}:{port}";

    private static string? ResolveProcessName(int pid)
    {
        if (pid <= 0)
        {
            return null;
        }

        try
        {
            using var process = Process.GetProcessById(pid);
            return process.ProcessName;
        }
        catch (Exception ex)
        {
            LogService.Warning($"Could not resolve process name for PID {pid}: {ex.Message}");
            return null;
        }
    }
}
