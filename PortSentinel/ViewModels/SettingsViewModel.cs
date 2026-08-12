using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PortSentinel.Models;
using PortSentinel.Services;

namespace PortSentinel.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsStore _settingsStore;
    private readonly StartupRegistryService _startupRegistryService;
    private readonly Action<AppSettings> _onSettingsSaved;

    public SettingsViewModel(
        AppSettings currentSettings,
        SettingsStore settingsStore,
        StartupRegistryService startupRegistryService,
        Action<AppSettings> onSettingsSaved)
    {
        _settingsStore = settingsStore;
        _startupRegistryService = startupRegistryService;
        _onSettingsSaved = onSettingsSaved;

        ScanIntervalSeconds = currentSettings.ScanIntervalSeconds;
        StartWithWindows = currentSettings.StartWithWindows;
        NotifyOnClosedPorts = currentSettings.NotifyOnClosedPorts;
        NotifyOnNewLanDevices = currentSettings.NotifyOnNewLanDevices;
    }

    public ObservableCollection<ScanIntervalOption> IntervalOptions { get; } =
    [
        new("30 seconds", 30),
        new("60 seconds", 60),
        new("5 minutes", 300),
        new("15 minutes", 900)
    ];

    [ObservableProperty]
    private int _scanIntervalSeconds;

    [ObservableProperty]
    private bool _startWithWindows;

    [ObservableProperty]
    private bool _notifyOnClosedPorts;

    [ObservableProperty]
    private bool _notifyOnNewLanDevices;

    public event Action? RequestClose;

    [RelayCommand]
    private void Save()
    {
        var settings = new AppSettings
        {
            ScanIntervalSeconds = ScanIntervalSeconds,
            StartWithWindows = StartWithWindows,
            NotifyOnClosedPorts = NotifyOnClosedPorts,
            NotifyOnNewLanDevices = NotifyOnNewLanDevices
        };

        _settingsStore.Save(settings);

        try
        {
            _startupRegistryService.Apply(settings);
        }
        catch
        {
            StartWithWindows = _startupRegistryService.IsRegistered();
        }

        _onSettingsSaved(settings);
        RequestClose?.Invoke();
    }

    [RelayCommand]
    private void Cancel() => RequestClose?.Invoke();
}

public record ScanIntervalOption(string Label, int Seconds);
