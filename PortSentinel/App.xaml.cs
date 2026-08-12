using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Hardcodet.Wpf.TaskbarNotification;
using PortSentinel.Models;
using PortSentinel.Services;
using PortSentinel.ViewModels;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace PortSentinel;

public partial class App : Application
{
    private TaskbarIcon? _trayIcon;
    private MainWindow? _mainWindow;
    private SettingsWindow? _settingsWindow;
    private ScanCoordinator? _scanCoordinator;
    private System.Windows.Controls.MenuItem? _monitoringMenuItem;

    private SettingsStore _settingsStore = null!;
    private StartupRegistryService _startupRegistryService = null!;
    private NotificationService _notificationService = null!;
    private AppSettings _settings = null!;
    private MainViewModel _mainViewModel = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var backdrop = BackdropHelper.ResolvePreferredBackdrop();
        ApplicationThemeManager.Apply(ApplicationTheme.Dark, backdrop, updateAccent: false);

        AppPaths.EnsureDirectories();
        LogService.Info($"PortSentinel starting (backdrop={backdrop}).");

        _settingsStore = new SettingsStore();
        _startupRegistryService = new StartupRegistryService();
        _notificationService = new NotificationService();
        _notificationService.Initialize();

        _settings = _settingsStore.Load();
        _scanCoordinator = new ScanCoordinator(_settings, _notificationService);

        _mainViewModel = new MainViewModel(_scanCoordinator);
        _mainViewModel.PropertyChanged += OnMainViewModelPropertyChanged;
        _mainWindow = new MainWindow { DataContext = _mainViewModel };

        InitializeTrayIcon();
        _scanCoordinator.Start();
    }

    private void OnMainViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsScanningActive) or nameof(MainViewModel.MonitoringToggleLabel))
        {
            UpdateMonitoringMenuHeader();
        }
    }

    private void InitializeTrayIcon()
    {
        _trayIcon = new TaskbarIcon
        {
            IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/tray-icon.png", UriKind.Absolute)),
            ToolTipText = "PortSentinel",
            ContextMenu = BuildTrayMenu()
        };

        _trayIcon.TrayMouseDoubleClick += (_, _) => ShowMainWindow();
        UpdateMonitoringMenuHeader();
    }

    private ContextMenu BuildTrayMenu()
    {
        var menu = new ContextMenu
        {
            Background = (System.Windows.Media.Brush)FindResource("GlassPanelSolidBrush"),
            Foreground = (System.Windows.Media.Brush)FindResource("TextPrimaryBrush"),
            BorderBrush = (System.Windows.Media.Brush)FindResource("GlassBorderBrush"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(4)
        };

        menu.Items.Add(CreateMenuItem("Open", ShowMainWindow));
        menu.Items.Add(CreateMenuItem("Rescan Now", async () => await _scanCoordinator!.RunScanAsync(manual: true)));

        _monitoringMenuItem = CreateMenuItem(
            _mainViewModel.MonitoringToggleLabel,
            () => _mainViewModel.ToggleScanningCommand.Execute(null));
        menu.Items.Add(_monitoringMenuItem);

        menu.Items.Add(CreateMenuItem("Set Current as Baseline", () => _mainViewModel.SetBaselineCommand.Execute(null)));
        menu.Items.Add(new Separator());
        menu.Items.Add(CreateMenuItem("Settings", ShowSettingsWindow));
        menu.Items.Add(new Separator());
        menu.Items.Add(CreateMenuItem("Exit", ShutdownApplication));

        return menu;
    }

    private void UpdateMonitoringMenuHeader()
    {
        if (_monitoringMenuItem is null)
        {
            return;
        }

        void Apply() => _monitoringMenuItem.Header = _mainViewModel.MonitoringToggleLabel;

        if (Dispatcher.CheckAccess())
        {
            Apply();
        }
        else
        {
            Dispatcher.Invoke(Apply);
        }
    }

    private System.Windows.Controls.MenuItem CreateMenuItem(string header, Action action)
    {
        var item = new System.Windows.Controls.MenuItem
        {
            Header = header,
            Style = TryFindResource("TrayMenuItemStyle") as Style
        };
        item.Click += (_, _) => action();
        return item;
    }

    private void ShowMainWindow()
    {
        if (_mainWindow is null)
        {
            return;
        }

        _mainWindow.Show();
        _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }

    private void ShowSettingsWindow()
    {
        if (_settingsWindow is { IsVisible: true })
        {
            _settingsWindow.Activate();
            return;
        }

        var viewModel = new SettingsViewModel(
            _settings,
            _settingsStore,
            _startupRegistryService,
            OnSettingsSaved);

        _settingsWindow = new SettingsWindow { DataContext = viewModel };
        viewModel.RequestClose += () => _settingsWindow.Close();
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void OnSettingsSaved(AppSettings settings)
    {
        _settings = settings;
        _scanCoordinator?.UpdateSettings(settings);
    }

    private void ShutdownApplication()
    {
        _mainViewModel.PropertyChanged -= OnMainViewModelPropertyChanged;
        _trayIcon?.Dispose();
        _scanCoordinator?.Dispose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mainViewModel.PropertyChanged -= OnMainViewModelPropertyChanged;
        _trayIcon?.Dispose();
        _scanCoordinator?.Dispose();
        base.OnExit(e);
    }
}
