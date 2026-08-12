using PortSentinel.Models;

namespace PortSentinel.Services;

public class DiffService
{
    public List<PortEntry> DiffPorts(IReadOnlyList<PortEntry> current, Baseline? baseline)
    {
        if (baseline is null)
        {
            return current
                .Select(p => p with { Status = PortStatus.Baseline })
                .ToList();
        }

        var baselineMap = baseline.Ports.ToDictionary(PortIdentity, p => p, StringComparer.OrdinalIgnoreCase);
        var currentMap = current.ToDictionary(PortIdentity, p => p, StringComparer.OrdinalIgnoreCase);
        var result = new List<PortEntry>();

        foreach (var (key, entry) in currentMap)
        {
            if (baselineMap.TryGetValue(key, out var baselineEntry))
            {
                result.Add(entry with
                {
                    FirstSeen = baselineEntry.FirstSeen,
                    Status = PortStatus.Baseline
                });
            }
            else
            {
                result.Add(entry with { Status = PortStatus.New });
            }
        }

        foreach (var (key, baselineEntry) in baselineMap)
        {
            if (currentMap.ContainsKey(key))
            {
                continue;
            }

            result.Add(baselineEntry with { Status = PortStatus.Closed });
        }

        return result
            .OrderBy(p => p.Status == PortStatus.Closed ? 1 : 0)
            .ThenBy(p => p.Port)
            .ToList();
    }

    public List<LanDevice> DiffDevices(IReadOnlyList<LanDevice> current, Baseline? baseline)
    {
        if (baseline is null)
        {
            return current
                .Select(d => d with { Status = PortStatus.Baseline })
                .ToList();
        }

        var baselineMap = baseline.Devices
            .GroupBy(DeviceIdentity)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var currentMap = current
            .GroupBy(DeviceIdentity)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var result = new List<LanDevice>();

        foreach (var (key, device) in currentMap)
        {
            if (baselineMap.TryGetValue(key, out var baselineDevice))
            {
                result.Add(device with
                {
                    FirstSeen = baselineDevice.FirstSeen,
                    Status = PortStatus.Baseline
                });
            }
            else
            {
                result.Add(device with { Status = PortStatus.New });
            }
        }

        foreach (var (key, baselineDevice) in baselineMap)
        {
            if (currentMap.ContainsKey(key))
            {
                continue;
            }

            result.Add(baselineDevice with { Status = PortStatus.Closed });
        }

        return result
            .OrderBy(d => d.Status == PortStatus.Closed ? 1 : 0)
            .ThenBy(d => d.IpAddress, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Baseline CreateBaseline(IReadOnlyList<PortEntry> ports, IReadOnlyList<LanDevice> devices) =>
        new(
            ports.Select(p => p with { Status = PortStatus.Baseline }).ToList(),
            devices.Select(d => d with { Status = PortStatus.Baseline }).ToList(),
            DateTime.UtcNow);

    private static string PortIdentity(PortEntry entry) => $"{entry.Protocol}:{entry.Port}";

    private static string DeviceIdentity(LanDevice device) => device.MacAddress.ToLowerInvariant();
}
