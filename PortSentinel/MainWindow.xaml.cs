using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using PortSentinel.Services;
using PortSentinel.ViewModels;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace PortSentinel;

public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();
        ApplyBackdrop();
        Loaded += OnLoaded;
        Hide();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.ConfirmKill = ShowConfirmKill;
        }
    }

    private void ApplyBackdrop()
    {
        var backdrop = BackdropHelper.ResolvePreferredBackdrop();
        WindowBackdropType = backdrop;

        if (backdrop == WindowBackdropType.None)
        {
            // Solid fallback — never leave a broken/black translucent window.
            Background = (Brush)FindResource("GlassBaseSolidBrush");
        }
        else
        {
            Background = Brushes.Transparent;
            ApplicationThemeManager.Apply(ApplicationTheme.Dark, backdrop, updateAccent: false);
        }
    }

    private bool ShowConfirmKill(PortRowViewModel row)
    {
        var dialog = new ConfirmKillWindow(
            row.ProcessName ?? "unknown",
            row.Pid ?? 0,
            row.Port)
        {
            Owner = this
        };

        return dialog.ShowDialog() == true;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }
}
