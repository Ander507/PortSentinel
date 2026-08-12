using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PortSentinel.Models;
using PortSentinel.Services;

namespace PortSentinel.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ScanCoordinator _scanCoordinator;
    private readonly ProcessKillService _killService = new();
    private readonly HashSet<string> _glowPlayedKeys = new(StringComparer.OrdinalIgnoreCase);
    private List<LanDevice> _currentDevices = [];

    public MainViewModel(ScanCoordinator scanCoordinator)
    {
        _scanCoordinator = scanCoordinator;
        _scanCoordinator.ScanCompleted += OnScanCompleted;
    }

    public ObservableCollection<PortRowViewModel> Ports { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(KillSelectedCommand))]
    private PortRowViewModel? _selectedPort;

    [ObservableProperty]
    private string _lastScannedText = "Not scanned yet";

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private bool _hasNewDetections;

    [ObservableProperty]
    private string? _statusNotice;

    [ObservableProperty]
    private bool _isStatusNoticeVisible;

    public Func<PortRowViewModel, bool>? ConfirmKill { get; set; }

    [RelayCommand]
    private async Task RescanAsync()
    {
        if (IsScanning)
        {
            return;
        }

        IsScanning = true;
        try
        {
            await _scanCoordinator.RunScanAsync(manual: true);
        }
        finally
        {
            IsScanning = false;
        }
    }

    [RelayCommand]
    private async Task SetBaselineAsync()
    {
        _scanCoordinator.SetCurrentAsBaseline(
            Ports.Select(p => p.ToEntry()).ToList(),
            _currentDevices);
        await _scanCoordinator.RunScanAsync(manual: true);
    }

    [RelayCommand(CanExecute = nameof(CanKillSelected))]
    private void KillSelected()
    {
        if (SelectedPort is null)
        {
            return;
        }

        KillRow(SelectedPort);
    }

    private bool CanKillSelected() => SelectedPort?.CanKill == true;

    [RelayCommand]
    private void KillRow(PortRowViewModel? row)
    {
        if (row is null || !row.CanKill || row.Pid is not int pid)
        {
            return;
        }

        if (ConfirmKill is not null && !ConfirmKill(row))
        {
            return;
        }

        var outcome = _killService.Kill(pid, row.ProcessName);
        switch (outcome.Result)
        {
            case KillProcessResult.Succeeded:
            case KillProcessResult.AlreadyExited:
                row.MarkClosed();
                ClearNotice();
                KillSelectedCommand.NotifyCanExecuteChanged();
                break;
            default:
                ShowNotice(outcome.Message ?? "Couldn't stop the process.");
                break;
        }
    }

    [RelayCommand]
    private void DismissNotice() => ClearNotice();

    private void ShowNotice(string message)
    {
        StatusNotice = message;
        IsStatusNoticeVisible = true;
    }

    private void ClearNotice()
    {
        StatusNotice = null;
        IsStatusNoticeVisible = false;
    }

    private void OnScanCompleted(ScanResult result)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            _currentDevices = result.Devices;

            var previousSelection = SelectedPort?.Identity;
            var activeNewKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hadNew = false;

            Ports.Clear();
            foreach (var port in result.Ports)
            {
                var key = $"{port.Protocol}:{port.Port}";
                var playGlow = false;
                if (port.Status == PortStatus.New)
                {
                    activeNewKeys.Add(key);
                    hadNew = true;
                    playGlow = _glowPlayedKeys.Add(key);
                }

                Ports.Add(new PortRowViewModel(port, playGlow));
            }

            _glowPlayedKeys.RemoveWhere(k => !activeNewKeys.Contains(k));

            if (!string.IsNullOrEmpty(previousSelection))
            {
                SelectedPort = Ports.FirstOrDefault(p => p.Identity == previousSelection);
            }

            LastScannedText = $"Last scanned: {result.ScannedAt.ToLocalTime():g}";
            IsScanning = false;
            HasNewDetections = false;
            HasNewDetections = hadNew;
            KillSelectedCommand.NotifyCanExecuteChanged();
        });
    }
}
