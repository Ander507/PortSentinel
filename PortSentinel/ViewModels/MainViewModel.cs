using System.Collections.ObjectModel;
using System.Diagnostics;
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
    private readonly ProcessInfoService _processInfoService = new();
    private readonly HashSet<string> _glowPlayedKeys = new(StringComparer.OrdinalIgnoreCase);
    private List<LanDevice> _currentDevices = [];
    private string _lastScannedBase = "Not scanned yet";
    private CancellationTokenSource? _enrichCts;

    public MainViewModel(ScanCoordinator scanCoordinator)
    {
        _scanCoordinator = scanCoordinator;
        _scanCoordinator.ScanCompleted += OnScanCompleted;
        _scanCoordinator.IsScanningActive = true;
        RefreshLastScannedText();
    }

    public ObservableCollection<PortRowViewModel> Ports { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(KillSelectedCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenFileLocationCommand))]
    [NotifyCanExecuteChangedFor(nameof(CopyConnectionStringCommand))]
    [NotifyCanExecuteChangedFor(nameof(CopyCommandLineCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenInBrowserCommand))]
    private PortRowViewModel? _selectedPort;

    [ObservableProperty]
    private string _lastScannedText = "Not scanned yet";

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private bool _isScanningActive = true;

    [ObservableProperty]
    private bool _hasNewDetections;

    [ObservableProperty]
    private string? _statusNotice;

    [ObservableProperty]
    private bool _isStatusNoticeVisible;

    public string MonitoringToggleLabel => IsScanningActive ? "Pause Monitoring" : "Resume Monitoring";

    public Func<PortRowViewModel, bool>? ConfirmKill { get; set; }

    partial void OnIsScanningActiveChanged(bool value)
    {
        _scanCoordinator.IsScanningActive = value;
        LogService.Info(value ? "Monitoring active" : "Monitoring paused");
        RefreshLastScannedText();
        OnPropertyChanged(nameof(MonitoringToggleLabel));
    }

    [RelayCommand]
    private void ToggleScanning()
    {
        IsScanningActive = !IsScanningActive;
    }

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

    [RelayCommand(CanExecute = nameof(CanKillRow))]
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
                KillRowCommand.NotifyCanExecuteChanged();
                break;
            default:
                ShowNotice(outcome.Message ?? "Couldn't stop the process.");
                break;
        }
    }

    private bool CanKillRow(PortRowViewModel? row) => row?.CanKill == true;

    [RelayCommand(CanExecute = nameof(CanOpenFileLocation))]
    private void OpenFileLocation(PortRowViewModel? row)
    {
        if (row is null || !row.CanOpenFileLocation || string.IsNullOrWhiteSpace(row.ExecutablePath))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{row.ExecutablePath}\"",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to open file location.", ex);
            ShowNotice("Couldn't open file location.");
        }
    }

    private bool CanOpenFileLocation(PortRowViewModel? row) => row?.CanOpenFileLocation == true;

    [RelayCommand]
    private void CopyConnectionString(PortRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        try
        {
            Clipboard.SetText($"http://localhost:{row.Port}");
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to copy connection string.", ex);
            ShowNotice("Couldn't copy to clipboard.");
        }
    }

    [RelayCommand(CanExecute = nameof(CanCopyCommandLine))]
    private void CopyCommandLine(PortRowViewModel? row)
    {
        if (row is null || string.IsNullOrWhiteSpace(row.CommandLine))
        {
            return;
        }

        try
        {
            Clipboard.SetText(row.CommandLine);
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to copy command line.", ex);
            ShowNotice("Couldn't copy to clipboard.");
        }
    }

    private bool CanCopyCommandLine(PortRowViewModel? row) => row?.CanCopyCommandLine == true;

    [RelayCommand(CanExecute = nameof(CanOpenInBrowser))]
    private void OpenInBrowser(PortRowViewModel? row)
    {
        if (row is null || !row.CanOpenInBrowser)
        {
            return;
        }

        try
        {
            var url = row.Port is 443 or 8443
                ? $"https://localhost:{row.Port}"
                : $"http://localhost:{row.Port}";

            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            LogService.Error("Failed to open browser.", ex);
            ShowNotice("Couldn't open browser.");
        }
    }

    private bool CanOpenInBrowser(PortRowViewModel? row) => row?.CanOpenInBrowser == true;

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

    private void RefreshLastScannedText()
    {
        LastScannedText = IsScanningActive
            ? _lastScannedBase
            : $"{_lastScannedBase} (Paused)";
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

            _lastScannedBase = $"Last scanned: {result.ScannedAt.ToLocalTime():g}";
            RefreshLastScannedText();
            IsScanning = false;
            HasNewDetections = false;
            HasNewDetections = hadNew;
            KillSelectedCommand.NotifyCanExecuteChanged();

            _ = EnrichProcessDetailsAsync();
        });
    }

    private async Task EnrichProcessDetailsAsync()
    {
        _enrichCts?.Cancel();
        _enrichCts?.Dispose();
        _enrichCts = new CancellationTokenSource();
        var token = _enrichCts.Token;

        List<PortRowViewModel> snapshot;
        try
        {
            snapshot = await Application.Current.Dispatcher.InvokeAsync(() => Ports.ToList());
        }
        catch
        {
            return;
        }

        var pids = snapshot
            .Where(p => p.Pid is > 0 && p.Status != PortStatus.Closed)
            .Select(p => p.Pid!.Value)
            .Distinct()
            .ToList();

        if (pids.Count == 0)
        {
            return;
        }

        try
        {
            var metadata = await _processInfoService.ResolveManyAsync(pids, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                foreach (var row in Ports)
                {
                    if (row.Pid is int pid && metadata.TryGetValue(pid, out var meta))
                    {
                        row.ApplyMetadata(meta);
                    }
                }

                OpenFileLocationCommand.NotifyCanExecuteChanged();
                CopyCommandLineCommand.NotifyCanExecuteChanged();
                OpenInBrowserCommand.NotifyCanExecuteChanged();
            });
        }
        catch (OperationCanceledException)
        {
            // Newer scan superseded this enrichment pass.
        }
        catch (Exception ex)
        {
            LogService.Error("Process detail enrichment failed.", ex);
        }
    }
}
