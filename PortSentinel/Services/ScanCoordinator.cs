using PortSentinel.Models;

namespace PortSentinel.Services;

public sealed class ScanResult
{
    public required List<PortEntry> Ports { get; init; }
    public required List<LanDevice> Devices { get; init; }
    public required DateTime ScannedAt { get; init; }
    public required bool IsFirstBaseline { get; init; }
}

public class ScanCoordinator : IDisposable
{
    private readonly PortScanService _portScanService = new();
    private readonly LanScanService _lanScanService = new();
    private readonly DiffService _diffService = new();
    private readonly BaselineStore _baselineStore = new();
    private readonly NotificationService _notificationService;
    private readonly object _timerLock = new();
    private Timer? _timer;
    private AppSettings _settings;
    private bool _isScanning;
    private bool _isScanningActive = true;

    public event Action<ScanResult>? ScanCompleted;

    public bool IsScanningActive
    {
        get => _isScanningActive;
        set => _isScanningActive = value;
    }

    public ScanCoordinator(AppSettings settings, NotificationService notificationService)
    {
        _settings = settings;
        _notificationService = notificationService;
    }

    public void Start()
    {
        ApplyInterval(_settings.ScanIntervalSeconds);
        _ = RunScanAsync(manual: false);
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        ApplyInterval(settings.ScanIntervalSeconds);
    }

    public async Task RunScanAsync(bool manual)
    {
        // Timed cycles respect pause; manual Rescan always runs.
        if (!manual && !_isScanningActive)
        {
            return;
        }

        if (_isScanning)
        {
            return;
        }

        _isScanning = true;
        try
        {
            var scannedAt = DateTime.UtcNow;
            var rawPorts = await Task.Run(_portScanService.ScanListeningPorts);
            var rawDevices = await Task.Run(_lanScanService.ScanDevices);

            var baseline = _baselineStore.Load();
            var isFirstBaseline = baseline is null;

            if (isFirstBaseline)
            {
                baseline = _diffService.CreateBaseline(rawPorts, rawDevices);
                _baselineStore.Save(baseline);
                LogService.Info("Created initial baseline from first scan.");
            }

            var ports = _diffService.DiffPorts(rawPorts, baseline);
            var devices = _diffService.DiffDevices(rawDevices, baseline);

            _notificationService.NotifyScanResults(_settings, ports, devices, suppressAll: isFirstBaseline && !manual);

            ScanCompleted?.Invoke(new ScanResult
            {
                Ports = ports,
                Devices = devices,
                ScannedAt = scannedAt,
                IsFirstBaseline = isFirstBaseline
            });
        }
        catch (Exception ex)
        {
            LogService.Error("Scan cycle failed.", ex);
        }
        finally
        {
            _isScanning = false;
        }
    }

    public void SetCurrentAsBaseline(IReadOnlyList<PortEntry> ports, IReadOnlyList<LanDevice> devices)
    {
        var baselinePorts = ports
            .Where(p => p.Status != PortStatus.Closed)
            .Select(p => p with { Status = PortStatus.Baseline })
            .ToList();

        var baselineDevices = devices
            .Where(d => d.Status != PortStatus.Closed)
            .Select(d => d with { Status = PortStatus.Baseline })
            .ToList();

        var baseline = _diffService.CreateBaseline(baselinePorts, baselineDevices);
        _baselineStore.Save(baseline);
        LogService.Info("Baseline updated by user.");
    }

    private void ApplyInterval(int seconds)
    {
        lock (_timerLock)
        {
            _timer?.Dispose();
            _timer = new Timer(
                _ => _ = RunScanAsync(manual: false),
                null,
                TimeSpan.FromSeconds(seconds),
                TimeSpan.FromSeconds(seconds));
        }
    }

    public void Dispose()
    {
        lock (_timerLock)
        {
            _timer?.Dispose();
            _timer = null;
        }
    }
}
