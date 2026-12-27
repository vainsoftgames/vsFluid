using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;

namespace VsFluid;

internal sealed class Attention
{
    // -1 means a dot. A page that uses the badge API takes priority over title hints.
    int count;
    bool explicitBadge;
    readonly BrowserTab tab;
    static readonly Dictionary<string,long> lastAlert = new();
    internal bool Muted { get; private set; }
    internal string Origin { get; private set; } = "";
    internal int Count => Muted || !App.Preferences.TabBadges || tab.Disposed ? 0 : count;
    internal Attention(BrowserTab tab) => this.tab = tab;
    internal static string Label(int value) => value < 0 ? "●" : value > 99 ? "99+" : value.ToString();

    internal const string Script = """
        (() => {
          if (self !== top || location.protocol !== 'https:') return;
          let pending, timer;
          const send = value => {
            pending = value;
            timer ??= setTimeout(() => {
              timer = undefined;
              window.chrome.webview.postMessage('vsfluid:badge:' + pending);
            }, 120);
          };
          const set = navigator.setAppBadge?.bind(navigator);
          const clear = navigator.clearAppBadge?.bind(navigator);
          Object.defineProperties(navigator, {
            setAppBadge: { configurable:true, writable:true, value: async function(n) {
              if (n !== undefined && (!Number.isInteger(n) || n < 0)) throw new TypeError('Invalid badge count');
              send(n === undefined ? -1 : Math.min(100, n));
              if (set) await (n === undefined ? set() : set(n));
            }},
            clearAppBadge: { configurable:true, writable:true, value: async function() {
              send(0);
              if (clear) await clear();
            }}
          });
        })();
        """;

    internal void Message(string source, string message)
    {
        const string prefix = "vsfluid:badge:";
        if (source != tab.Url || string.IsNullOrEmpty(message) || !message.StartsWith(prefix, StringComparison.Ordinal) ||
            message.Length > prefix.Length + 3 || !int.TryParse(message.AsSpan(prefix.Length), out int value) ||
            value is < -1 or > 100) return;
        Set(value, true);
    }

    internal void Title(string title)
    {
        if (explicitBadge) return;
        var match = Regex.Match(title, @"^\s*[\(\[]([0-9]{1,9})\+?[\)\]](?:\s|$)", RegexOptions.CultureInvariant);
        Set(match.Success ? Math.Min(100, int.Parse(match.Groups[1].Value)) : 0, false);
    }

    void Set(int value, bool fromApi)
    {
        if (tab.Agent != null || tab.Disposed || tab.Failed ||
            !Uri.TryCreate(tab.Url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length != 0) return;
        explicitBadge |= fromApi;
        if (count == value) return;
        Origin = uri.GetLeftPart(UriPartial.Authority);
        int before = Maximum(Origin);
        count = value;
        Refresh();
        if (Count == 0) SilentAlert.Remove(tab);
        if (!App.Preferences.SmartAlerts || Count == 0 || Maximum(Origin) <= before ||
            Windows().Any(w => w.IsActive && w.Selected is { Agent: null } current &&
                Uri.TryCreate(current.Url, UriKind.Absolute, out var shown) && shown.Scheme == "https" &&
                shown.GetLeftPart(UriPartial.Authority) == Origin)) return;
        if (CanAlert(Origin, Environment.TickCount64)) SilentAlert.Show(tab, uri, Count);
    }

    static bool CanAlert(string origin, long now)
    {
        if (lastAlert.TryGetValue(origin, out long last) && now - last < 30000) return false;
        foreach (var key in lastAlert.Where(pair => now - pair.Value >= 30000).Select(pair => pair.Key).ToArray())
            lastAlert.Remove(key);
        if (lastAlert.Count >= 256) return false;
        lastAlert[origin] = now;
        return true;
    }

    internal void Reset()
    {
        explicitBadge = false;
        SilentAlert.Remove(tab);
        Origin = "";
        if (count == 0) return;
        count = 0;
        Refresh();
    }

    internal void Toggle()
    {
        Muted = !Muted;
        if (Muted) SilentAlert.Remove(tab);
        Refresh();
    }

    static IEnumerable<MainWindow> Windows() => Application.Current.Windows.OfType<MainWindow>();
    static IEnumerable<BrowserTab> Active() => Windows().SelectMany(w => w.Tabs).Where(t => t.Attention.Count != 0);
    static int Maximum(string origin) => Active().Where(t => t.Attention.Origin == origin)
        .Select(t => Math.Max(1, t.Attention.Count)).DefaultIfEmpty(0).Max();
    internal static BrowserTab[] Groups() => Active().GroupBy(t => t.Attention.Origin)
        .Select(group => group.OrderByDescending(t => t.Attention.Count).First()).ToArray();

    internal static void Refresh()
    {
        var groups = Groups();
        int total = groups.Sum(t => Math.Max(1, t.Attention.Count));
        if (!App.Preferences.SmartAlerts || !App.Preferences.TabBadges) SilentAlert.Clear();
        foreach (var window in Windows())
        {
            window.UpdateAttention(total);
            foreach (var item in window.Tabs) window.UpdateBadge(item);
        }
    }

    internal static void Focus(BrowserTab target)
    {
        if (target.Disposed || !target.Owner.Tabs.Contains(target)) return;
        if (target.Owner.WindowState == WindowState.Minimized) target.Owner.WindowState = WindowState.Normal;
        target.Owner.Select(target);
        target.Owner.Activate();
    }

    internal static void Menu(FrameworkElement anchor)
    {
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var target in Groups())
        {
            var origin = target.Attention.Origin;
            var item = new MenuItem { Header = origin, InputGestureText = Label(target.Attention.Count) };
            item.Click += (_, _) => { if (target.Attention.Origin == origin && target.Attention.Count != 0) Focus(target); };
            menu.Items.Add(item);
        }
        if (menu.Items.Count > 0) menu.IsOpen = true;
    }

    internal static ImageSource Overlay(int total)
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.DrawEllipse(Brushes.Crimson, null, new Point(16,16),16,16);
            var text = new FormattedText(Label(total), System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI Bold"), total > 99 ? 14 : 18, Brushes.White, 1);
            dc.DrawText(text,new Point(16 - text.Width / 2, 16 - text.Height / 2));
        }
        drawing.Freeze();
        return new DrawingImage(drawing);
    }
}

