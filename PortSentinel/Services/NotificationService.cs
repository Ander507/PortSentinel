using CommunityToolkit.WinUI.Notifications;
using PortSentinel.Models;

namespace PortSentinel.Services;

public class NotificationService
{
    public void Initialize()
    {
        ToastNotificationManagerCompat.OnActivated += args =>
        {
            LogService.Info($"Toast activated: {args.Argument}");
        };
    }

    public void NotifyScanResults(
        AppSettings settings,
        IReadOnlyList<PortEntry> ports,
        IReadOnlyList<LanDevice> devices,
        bool suppressAll = false)
    {
        if (suppressAll)
        {
            return;
        }

        var newPorts = ports.Where(p => p.Status == PortStatus.New).Select(p => p.Port).OrderBy(p => p).ToList();
        var closedPorts = ports.Where(p => p.Status == PortStatus.Closed).Select(p => p.Port).OrderBy(p => p).ToList();
        var newDevices = devices.Where(d => d.Status == PortStatus.New).Select(d => d.IpAddress).ToList();

        var messages = new List<string>();

        if (newPorts.Count > 0)
        {
            var portList = string.Join(", ", newPorts);
            messages.Add(newPorts.Count == 1
                ? $"1 new port opened — {portList}"
                : $"{newPorts.Count} new ports opened — {portList}");
        }

        if (settings.NotifyOnClosedPorts && closedPorts.Count > 0)
        {
            var portList = string.Join(", ", closedPorts);
            messages.Add(closedPorts.Count == 1
                ? $"1 port closed — {portList}"
                : $"{closedPorts.Count} ports closed — {portList}");
        }

        if (settings.NotifyOnNewLanDevices && newDevices.Count > 0)
        {
            var deviceList = string.Join(", ", newDevices);
            messages.Add(newDevices.Count == 1
                ? $"1 new LAN device — {deviceList}"
                : $"{newDevices.Count} new LAN devices — {deviceList}");
        }

        if (messages.Count == 0)
        {
            return;
        }

        ShowToast("PortSentinel", string.Join(Environment.NewLine, messages));
    }

    private static void ShowToast(string title, string body)
    {
        try
        {
            new ToastContentBuilder()
                .AddText(title)
                .AddText(body)
                .Show();
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to show toast notification.", ex);
        }
    }
}
