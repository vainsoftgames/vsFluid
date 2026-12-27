using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace VsFluid;

// Part of the browser chrome so the WebView child HWND can never cover the decision.
internal sealed class PermissionBar : Border
{
    sealed record Request(BrowserTab Tab, long Generation, string Origin, string Kind, Action<bool> Complete);
    readonly Queue<Request> waiting = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(45) };
    Request? current;

    internal PermissionBar()
    {
        Visibility = Visibility.Collapsed;
        SetResourceReference(BackgroundProperty, "Nav");
        Padding = new Thickness(12, 0, 12, 10);
        timer.Tick += (_, _) => Cancel();
    }

    static bool Valid(BrowserTab tab) => tab.Owner.Selected == tab && tab.Agent == null &&
        !tab.Failed && !tab.Disposed && tab.Owner.IsVisible && tab.Owner.WindowState != WindowState.Minimized;

    internal void Ask(BrowserTab tab, string uri, string kind, Action<bool> complete)
    {
        if (!Valid(tab) || !Uri.TryCreate(uri, UriKind.Absolute, out var site) ||
            site.Scheme is not ("https" or "http") || site.UserInfo.Length != 0 || waiting.Count >= 3)
        {
            complete(false);
            return;
        }
        var origin = new UriBuilder(site.Scheme, site.IdnHost, site.IsDefaultPort ? -1 : site.Port)
            .Uri.GetLeftPart(UriPartial.Authority);
        var request = new Request(tab, tab.Generation, origin, kind, complete);
        if (current != null) waiting.Enqueue(request);
        else Present(request);
    }

    internal void Cancel(BrowserTab? tab = null)
    {
        if (current is not { } active || (tab != null && active.Tab != tab)) return;
        var pending = waiting.ToArray();
        waiting.Clear();
        HideRequest();
        active.Complete(false);
        foreach (var request in pending) request.Complete(false);
    }

    void HideRequest()
    {
        timer.Stop();
        current = null;
        Child = null;
        Visibility = Visibility.Collapsed;
    }

    void Decide(Request request, bool allow)
    {
        if (current != request) return;
        if (!Valid(request.Tab) || request.Generation != request.Tab.Generation) { Cancel(); return; }
        HideRequest();
        if (waiting.TryDequeue(out var next)) Present(next);
        request.Complete(allow);
    }

    void Present(Request request)
    {
        current = request;
        var (glyph, title) = request.Kind switch
        {
            "Popups" => ("\uE8A7", "Open a pop-up window?"),
            "Microphone" => ("\uE720", "Use your microphone?"),
            "Camera" => ("\uE722", "Use your camera?"),
            "Geolocation" => ("\uE707", "Share your location?"),
            "Notifications" => ("\uEA8F", "Allow Windows notifications from this site?"),
            "ClipboardRead" => ("\uE77F", "Read your clipboard?"),
            "MultipleAutomaticDownloads" => ("\uE896", "Download multiple files?"),
            "ScreenCapture" => ("\uE7F4", "Capture your screen?"),
            _ => ("\uE72E", "Allow " + System.Text.RegularExpressions.Regex.Replace(request.Kind, "(?<=[a-z])([A-Z])", " $1").ToLowerInvariant() + " access?")
        };
        var body = new DockPanel();
        var card = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 12, 12, 12),
            BorderThickness = new Thickness(1), Child = body };
        card.SetResourceReference(BackgroundProperty, "Surface");
        card.SetResourceReference(BorderBrushProperty, "Line");
        var symbol = Ui.Text(glyph, 21);
        symbol.FontFamily = new FontFamily("Segoe MDL2 Assets");
        symbol.Foreground = Brushes.White;
        symbol.HorizontalAlignment = HorizontalAlignment.Center;
        body.Children.Add(new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(14),
            Margin = new Thickness(0, 0, 14, 0), Child = symbol,
            Background = new LinearGradientBrush(Color.FromRgb(0, 176, 190), Color.FromRgb(41, 86, 232), 55) });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(actions, Dock.Right);
        body.Children.Add(actions);
        var deny = Ui.Button("Block", () => Decide(request, false));
        deny.SetResourceReference(Control.BorderBrushProperty, "Line");
        var allow = Surfaces.Primary(request.Kind == "Notifications" ? "Always allow" : "Allow once", () => Decide(request, true));
        foreach (var button in new[] { deny, allow })
        {
            button.Padding = new Thickness(20, 8, 20, 8);
            button.Margin = new Thickness(4, 0, 4, 0);
            actions.Children.Add(button);
        }
        actions.Children.Add(Ui.Button("×", () => Decide(request, false), "Dismiss permission request"));
        var message = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        var heading = Ui.Text(title, 16, true);
        var origin = Surfaces.Muted(request.Origin, 13);
        origin.TextWrapping = TextWrapping.Wrap;
        origin.Margin = new Thickness(0, 3, 0, 0);
        message.Children.Add(heading);
        message.Children.Add(origin);
        body.Children.Add(message);
        Child = card;
        Visibility = Visibility.Visible;
        timer.Start();
    }
}

