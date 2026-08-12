using CommunityToolkit.Mvvm.ComponentModel;
using PortSentinel.Models;
using PortSentinel.Services;

namespace PortSentinel.ViewModels;

public partial class PortRowViewModel : ObservableObject
{
    public PortRowViewModel(PortEntry entry, bool playNewGlow)
    {
        Port = entry.Port;
        Protocol = entry.Protocol;
        ProcessName = entry.ProcessName;
        Pid = entry.Pid;
        FirstSeen = entry.FirstSeen;
        Status = entry.Status;
        CanKill = ProcessProtection.CanKill(entry.ProcessName, entry.Pid);
        ShouldPlayGlow = playNewGlow && entry.Status == PortStatus.New;
    }

    public int Port { get; }
    public Protocol Protocol { get; }
    public string? ProcessName { get; private set; }
    public int? Pid { get; private set; }
    public DateTime FirstSeen { get; }

    [ObservableProperty]
    private PortStatus _status;

    [ObservableProperty]
    private bool _canKill;

    [ObservableProperty]
    private bool _shouldPlayGlow;

    public string Identity => $"{Protocol}:{Port}";

    public PortEntry ToEntry() =>
        new(Port, Protocol, ProcessName, Pid, FirstSeen, Status);

    public void MarkClosed()
    {
        Status = PortStatus.Closed;
        CanKill = false;
        ShouldPlayGlow = false;
    }

    public void ClearGlowFlag() => ShouldPlayGlow = false;
}
