using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Microsoft.Win32;

namespace VsFluid;

internal static class SmartScrollbars
{
    internal static bool AutoHide { get; } = ReadPreference();

    static bool ReadPreference()
    {
        if (SystemParameters.HighContrast) return false;
        try
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Accessibility", "DynamicScrollbars", 1) is not 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
        {
            return true;
        }
    }

    internal static void Install(Style style)
    {
        if (!AutoHide) return;
        // Opacity keeps hit testing and the viewport width stable while the thumb is idle.
        style.Setters.Add(new Setter(UIElement.OpacityProperty, 0d));
        style.Setters.Add(new EventSetter(RangeBase.ValueChangedEvent, new RoutedPropertyChangedEventHandler<double>(Changed)));
        style.Setters.Add(new EventSetter(UIElement.MouseEnterEvent, new MouseEventHandler(Hold)));
        style.Setters.Add(new EventSetter(UIElement.MouseLeaveEvent, new MouseEventHandler(Release)));
        style.Setters.Add(new EventSetter(UIElement.LostMouseCaptureEvent, new MouseEventHandler(Release)) { HandledEventsToo = true });
        style.Setters.Add(new EventSetter(UIElement.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(Hold)));
        style.Setters.Add(new EventSetter(UIElement.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(Release)));
        foreach (var property in new[] { UIElement.IsMouseOverProperty, UIElement.IsMouseCaptureWithinProperty, UIElement.IsKeyboardFocusWithinProperty })
        {
            var trigger = new Trigger { Property = property, Value = true };
            trigger.Setters.Add(new Setter(UIElement.OpacityProperty, 1d));
            style.Triggers.Add(trigger);
        }
    }

    static void Hold(object sender, RoutedEventArgs args) =>
        ((ScrollBar)sender).BeginAnimation(UIElement.OpacityProperty, null);

    static void Changed(object sender, RoutedPropertyChangedEventArgs<double> args) => Release(sender, args);

    static readonly DoubleAnimationUsingKeyFrames fade = BuildFade();

    static void Release(object sender, RoutedEventArgs args)
    {
        var bar = (ScrollBar)sender;
        if (!bar.IsVisible || bar.IsMouseOver || bar.IsMouseCaptureWithin || bar.IsKeyboardFocusWithin) return;
        bar.BeginAnimation(UIElement.OpacityProperty, fade);
    }

    static DoubleAnimationUsingKeyFrames BuildFade()
    {
        var fade = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(850))));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? 1050 : 851))));
        fade.Freeze();
        return fade;
    }
}
