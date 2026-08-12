using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using PortSentinel.Models;

namespace PortSentinel.Services;

public partial class LanScanService
{
    [GeneratedRegex(@"^\s*(?<ip>(?:\d{1,3}\.){3}\d{1,3})\s+(?<mac>[0-9a-fA-F\-]+)\s+", RegexOptions.Compiled)]
    private static partial Regex ArpLineRegex();

    public List<LanDevice> ScanDevices()
    {
        var devices = new List<LanDevice>();
        var now = DateTime.UtcNow;

        try
        {
            var output = RunArpCommand();
            foreach (var line in output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Contains("Interface", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Internet Address", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var match = ArpLineRegex().Match(line);
                if (!match.Success)
                {
                    continue;
                }

                var ip = match.Groups["ip"].Value;
                var mac = NormalizeMac(match.Groups["mac"].Value);
                if (mac is "ff-ff-ff-ff-ff-ff" or "00-00-00-00-00-00")
                {
                    continue;
                }

                devices.Add(new LanDevice(ip, mac, now, PortStatus.Baseline));
            }
        }
        catch (Exception ex)
        {
            LogService.Error("LAN scan via arp -a failed.", ex);
        }

        return devices
            .GroupBy(d => d.MacAddress, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(d => d.IpAddress, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string RunArpCommand()
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "arp",
            Arguments = "-a",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start arp process.");

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(5000);

        if (process.ExitCode != 0 && string.IsNullOrWhiteSpace(stdout))
        {
            throw new InvalidOperationException($"arp -a failed: {stderr}".Trim());
        }

        return stdout;
    }

    private static string NormalizeMac(string mac) =>
        mac.Replace(':', '-').ToLowerInvariant();
}
