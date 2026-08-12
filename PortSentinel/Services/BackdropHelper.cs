using Wpf.Ui.Controls;

namespace PortSentinel.Services;

public static class BackdropHelper
{
    /// <summary>
    /// Prefer Acrylic for frosted-glass translucency; fall back to Mica, then solid.
    /// </summary>
    public static WindowBackdropType ResolvePreferredBackdrop()
    {
        if (WindowBackdrop.IsSupported(WindowBackdropType.Acrylic))
        {
            return WindowBackdropType.Acrylic;
        }

        if (WindowBackdrop.IsSupported(WindowBackdropType.Mica))
        {
            return WindowBackdropType.Mica;
        }

        return WindowBackdropType.None;
    }
}
