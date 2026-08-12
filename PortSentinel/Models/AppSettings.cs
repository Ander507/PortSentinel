namespace PortSentinel.Models;

public class AppSettings
{
    public int ScanIntervalSeconds { get; set; } = 60;
    public bool StartWithWindows { get; set; }
    public bool NotifyOnClosedPorts { get; set; }
    public bool NotifyOnNewLanDevices { get; set; } = true;
}
