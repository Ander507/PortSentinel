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
        CanOpenInBrowser = ProcessInfoService.IsLikelyHttpListener(entry.Port, entry.ProcessName);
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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProcessTooltip))]
    [NotifyPropertyChangedFor(nameof(CanOpenFileLocation))]
    [NotifyPropertyChangedFor(nameof(CanCopyCommandLine))]
    private string? _executablePath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProcessTooltip))]
    [NotifyPropertyChangedFor(nameof(CanCopyCommandLine))]
    private string? _commandLine;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProcessTooltip))]
    [NotifyPropertyChangedFor(nameof(ShowSignedShield))]
    [NotifyPropertyChangedFor(nameof(ShowUnsignedShield))]
    private SignatureStatus _signatureStatus = SignatureStatus.Unknown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProcessTooltip))]
    [NotifyPropertyChangedFor(nameof(ShowSignedShield))]
    [NotifyPropertyChangedFor(nameof(ShowUnsignedShield))]
    private bool _isDetailsLoaded;

    [ObservableProperty]
    private bool _canOpenInBrowser;

    public string Identity => $"{Protocol}:{Port}";

    public bool CanOpenFileLocation =>
        !string.IsNullOrWhiteSpace(ExecutablePath) && File.Exists(ExecutablePath);

    public bool CanCopyCommandLine => !string.IsNullOrWhiteSpace(CommandLine);

    public bool ShowSignedShield => IsDetailsLoaded && SignatureStatus == SignatureStatus.Signed;

    public bool ShowUnsignedShield =>
        IsDetailsLoaded && SignatureStatus is SignatureStatus.Unsigned or SignatureStatus.Unknown;

    public string ProcessTooltip
    {
        get
        {
            if (!IsDetailsLoaded)
            {
                return "Loading process details…";
            }

            var path = string.IsNullOrWhiteSpace(ExecutablePath) ? "(path unavailable)" : ExecutablePath;
            var cmd = string.IsNullOrWhiteSpace(CommandLine) ? "(command line unavailable)" : CommandLine;
            var sig = SignatureStatus switch
            {
                SignatureStatus.Signed => "Digitally signed",
                SignatureStatus.Unsigned => "Unsigned binary",
                _ => "Signature unknown"
            };

            return $"Path:\n{path}\n\nCommand line:\n{cmd}\n\nSignature: {sig}";
        }
    }

    public PortEntry ToEntry() =>
        new(Port, Protocol, ProcessName, Pid, FirstSeen, Status);

    public void ApplyMetadata(ProcessMetadata meta)
    {
        ExecutablePath = meta.ExecutablePath;
        CommandLine = meta.CommandLine;
        SignatureStatus = meta.SignatureStatus;
        IsDetailsLoaded = true;
        CanOpenInBrowser = ProcessInfoService.IsLikelyHttpListener(Port, ProcessName);
    }

    public void MarkClosed()
    {
        Status = PortStatus.Closed;
        CanKill = false;
        ShouldPlayGlow = false;
    }

    public void ClearGlowFlag() => ShouldPlayGlow = false;
}
