using System.Windows.Media;
using PortSentinel.Services;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace PortSentinel;

public partial class SettingsWindow : FluentWindow
{
    public SettingsWindow()
    {
        InitializeComponent();
        ApplyBackdrop();
    }

    private void ApplyBackdrop()
    {
        var backdrop = BackdropHelper.ResolvePreferredBackdrop();
        WindowBackdropType = backdrop;

        if (backdrop == WindowBackdropType.None)
        {
            Background = (Brush)FindResource("GlassBaseSolidBrush");
        }
        else
        {
            Background = Brushes.Transparent;
            ApplicationThemeManager.Apply(ApplicationTheme.Dark, backdrop, updateAccent: false);
        }
    }
}
