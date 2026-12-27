using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Forms = System.Windows.Forms;
using Kind = Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind;
using State = Microsoft.Web.WebView2.Core.CoreWebView2PermissionState;

namespace VsFluid;

internal static class SiteNotifications
{
    // All operations run on the browser dispatcher. Never retain a document after navigation.
    sealed record Entry(BrowserTab Tab, string Origin, string Tag, Action Close);
    static readonly List<Entry> active = new();

    internal static void Clear(BrowserTab tab)
    {
        foreach (var item in active.Where(x => x.Tab == tab).ToArray()) item.Close();
    }

    internal static void Receive(BrowserTab tab, CoreWebView2NotificationReceivedEventArgs args)
    {
        args.Handled = true;
        var notification = args.Notification;
        Action? close = null;
        void Requested(object? sender, object e) => close?.Invoke();
        void Closed()
        {
            notification.CloseRequested -= Requested;
            notification.ReportClosed();
        }
        notification.CloseRequested += Requested;
        close = Deliver(tab, args.SenderOrigin, notification.Tag, notification.Title, notification.Body,
            notification.ReportShown, notification.ReportClicked, Closed, ShowBalloon);
    }

    internal static Action Deliver(BrowserTab tab, string sender, string tag, string title, string body,
        Action shown, Action clicked, Action closed,
        Func<string,string,string,Action,Action,IDisposable> display)
    {
        if (tab.Agent != null || tab.Disposed || tab.Failed ||
            !Uri.TryCreate(sender, UriKind.Absolute, out var site) || site.Scheme != "https" ||
            !Uri.TryCreate(tab.Url, UriKind.Absolute, out var page) ||
            page.GetLeftPart(UriPartial.Authority) != site.GetLeftPart(UriPartial.Authority))
        {
            Report(closed);
            return () => { };
        }
        var origin = site.GetLeftPart(UriPartial.Authority);
        if (!string.IsNullOrEmpty(tag))
            active.FirstOrDefault(x => x.Origin == origin && x.Tag == tag)?.Close();
        if (active.Count >= 5) active[0].Close();
        var generation = tab.Generation;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(2) };
        IDisposable? desktop = null;
        Entry? entry = null;
        void Close()
        {
            if (entry == null || !active.Remove(entry)) return;
            timer.Stop();
            desktop?.Dispose();
            Report(closed);
        }
        void Click()
        {
            if (entry == null || !active.Contains(entry)) return;
            if (!tab.Disposed && !tab.Failed && tab.Generation == generation && tab.Owner.Tabs.Contains(tab))
            {
                if (tab.Owner.WindowState == WindowState.Minimized) tab.Owner.WindowState = WindowState.Normal;
                tab.Owner.Select(tab);
                tab.Owner.Activate();
                Report(clicked);
            }
            Close();
        }
        entry = new Entry(tab, origin, tag, Close);
        active.Add(entry);
        timer.Tick += (_, _) => Close();
        try
        {
            desktop = display(site.IsDefaultPort ? site.IdnHost : site.IdnHost + ":" + site.Port,
                Clean(title, 80), Clean(body, 160), Click, Close);
            timer.Start();
            Report(shown);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or ArgumentException or System.Runtime.InteropServices.ExternalException)
        {
            Close();
            tab.Owner.SetStatus("Windows could not display the notification.");
        }
        return Close;
    }

    static string Clean(string text, int length) => new string((text ?? "").Where(c =>
        !char.IsControl(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format).Take(length).ToArray()).Trim();

    static void Report(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException) { }
    }

    static IDisposable ShowBalloon(string host, string title, string body, Action click, Action close)
    {
        using var stream = typeof(App).Assembly.GetManifestResourceStream("vsFluid.ico")!;
        using var icon = new System.Drawing.Icon(stream, 32, 32);
        var tray = new Forms.NotifyIcon { Text = "vsFluid", Icon = (System.Drawing.Icon)icon.Clone() };
        var ownedIcon = tray.Icon;
        tray.Disposed += (_, _) => ownedIcon?.Dispose();
        tray.BalloonTipClicked += (_, _) => click();
        tray.BalloonTipClosed += (_, _) => close();
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) click(); };
        try
        {
            tray.Visible = true;
            var label = host.Length <= 60 ? host : "…" + host[^59..];
            var text = (title + "\n" + body).Trim();
            tray.ShowBalloonTip(10000, label, text.Length == 0 ? "New notification" : text, Forms.ToolTipIcon.None);
            return tray;
        }
        catch { tray.Dispose(); throw; }
    }

    internal static async void Manage(Window owner)
    {
        var dialog = Surfaces.Dialog(owner, "Site notifications", "Websites can send Windows alerts while vsFluid is open. Reset a site to ask again.", 500, out var panel);
        var rows = new StackPanel();
        panel.Children.Add(new ScrollViewer { Content = rows, MaxHeight = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Surfaces.Actions(panel).Children.Add(Surfaces.Cancel(dialog, "Done"));
        async Task Refresh()
        {
            rows.Children.Clear();
            var core = Application.Current.Windows.OfType<MainWindow>().SelectMany(w => w.Tabs)
                .FirstOrDefault(t => t.Agent == null && !t.Disposed && !t.Failed && t.Web?.CoreWebView2 != null)?.Web?.CoreWebView2;
            if (core == null) { rows.Children.Add(Surfaces.Muted("Open a website in a personal tab to manage site access.")); return; }
            var settings = await core.Profile.GetNonDefaultPermissionSettingsAsync();
            foreach (var setting in settings.Where(s => s.PermissionKind == Kind.Notifications))
            {
                var row = new DockPanel();
                var reset = Ui.Button("Reset", async () =>
                {
                    try
                    {
                        await core.Profile.SetPermissionStateAsync(Kind.Notifications, setting.PermissionOrigin, State.Default);
                        foreach (var item in active.Where(x => x.Origin == setting.PermissionOrigin.TrimEnd('/')).ToArray()) item.Close();
                        await Refresh();
                    }
                    catch (Exception) { rows.Children.Add(Surfaces.Muted("Could not reset access. Reopen this panel and try again.")); }
                });
                DockPanel.SetDock(reset, Dock.Right);
                row.Children.Add(reset);
                row.Children.Add(Ui.Text(setting.PermissionOrigin + "\n" + (setting.PermissionState == State.Allow ? "Allowed" : "Blocked")));
                rows.Children.Add(Surfaces.Card(row));
            }
            if (rows.Children.Count == 0) rows.Children.Add(Surfaces.Muted("No sites have saved notification permissions."));
        }
        try { await Refresh(); }
        catch (Exception) { rows.Children.Add(Surfaces.Muted("Site permissions are unavailable in this browser session.")); }
        if (owner.IsVisible) dialog.ShowDialog();
    }
}


