using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using PortSentinel.ViewModels;

namespace PortSentinel.Behaviors;

public static class NewRowGlowBehavior
{
    public static readonly DependencyProperty EnableProperty =
        DependencyProperty.RegisterAttached(
            "Enable",
            typeof(bool),
            typeof(NewRowGlowBehavior),
            new PropertyMetadata(false, OnEnableChanged));

    public static void SetEnable(DependencyObject element, bool value) =>
        element.SetValue(EnableProperty, value);

    public static bool GetEnable(DependencyObject element) =>
        (bool)element.GetValue(EnableProperty);

    private static void OnEnableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGridRow row)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            row.Loaded += OnRowLoaded;
            row.DataContextChanged += OnDataContextChanged;
        }
        else
        {
            row.Loaded -= OnRowLoaded;
            row.DataContextChanged -= OnDataContextChanged;
        }
    }

    private static void OnRowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is DataGridRow row)
        {
            TryAnimate(row);
        }
    }

    private static void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is DataGridRow row)
        {
            TryAnimate(row);
        }
    }

    private static void TryAnimate(DataGridRow row)
    {
        if (row.DataContext is not PortRowViewModel vm || !vm.ShouldPlayGlow)
        {
            return;
        }

        vm.ClearGlowFlag();

        var effect = new DropShadowEffect
        {
            Color = (System.Windows.Media.Color)Application.Current.FindResource("AccentNewColor"),
            BlurRadius = 18,
            ShadowDepth = 0,
            Opacity = 0
        };
        row.Effect = effect;

        var fadeIn = new DoubleAnimation(0, 0.85, TimeSpan.FromMilliseconds(400))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        var hold = new DoubleAnimation(0.85, 0.85, TimeSpan.FromMilliseconds(600))
        {
            BeginTime = TimeSpan.FromMilliseconds(400)
        };
        var fadeOut = new DoubleAnimation(0.85, 0.15, TimeSpan.FromMilliseconds(700))
        {
            BeginTime = TimeSpan.FromMilliseconds(1000),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };

        var storyboard = new Storyboard();
        storyboard.Children.Add(fadeIn);
        storyboard.Children.Add(hold);
        storyboard.Children.Add(fadeOut);

        foreach (var anim in storyboard.Children.OfType<DoubleAnimation>())
        {
            Storyboard.SetTarget(anim, effect);
            Storyboard.SetTargetProperty(anim, new PropertyPath(DropShadowEffect.OpacityProperty));
        }

        storyboard.Completed += (_, _) =>
        {
            // Keep a subtle resting glow so New rows stay distinct alongside the status pill.
            effect.Opacity = 0.18;
        };

        storyboard.Begin();
    }
}
