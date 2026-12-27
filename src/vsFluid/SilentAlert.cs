using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

namespace VsFluid;

// The Forms balloon API has no silent flag. Use the Windows shell directly for badge alerts.
internal sealed class SilentAlert
{
    const int Callback = 0x8000 + 177;
    const uint Add = 0, Delete = 2, Message = 1, Icon = 2, Tip = 4, Info = 16;
    const uint NoSound = 0x10, RespectQuietTime = 0x80;
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NotifyData
    {
        public int Size;
        public IntPtr Window;
        public uint Id, Flags, MessageId;
        public IntPtr IconHandle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=128)] public string Tooltip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=256)] public string Body;
        public uint Timeout;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=64)] public string Title;
        public uint InfoFlags;
        public Guid Guid;
        public IntPtr BalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern bool Shell_NotifyIcon(uint message, ref NotifyData data);

    static readonly List<SilentAlert> active = new();
    static uint serial;
    readonly BrowserTab tab;
    readonly HwndSource source;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(30) };
    NotifyData data;
    System.Windows.Controls.Button? fallback;

    SilentAlert(BrowserTab target, HwndSource owner)
    {
        tab = target;
        source = owner;
        timer.Tick += (_, _) => Close();
    }

    internal static void Show(BrowserTab target, Uri site, int count)
    {
        if (HwndSource.FromVisual(target.Owner) is not HwndSource owner) return;
        foreach (var previous in active.Where(x => x.tab.Attention.Origin == target.Attention.Origin).ToArray()) previous.Close();
        if (active.Count >= 4) active[0].Close();
        using var stream = typeof(App).Assembly.GetManifestResourceStream("vsFluid.ico")!;
        using var icon = new System.Drawing.Icon(stream, 32, 32);
        var alert = new SilentAlert(target, owner);
        var host = site.IsDefaultPort ? site.IdnHost : site.IdnHost + ":" + site.Port;
        alert.data = new NotifyData {
            Size = Marshal.SizeOf<NotifyData>(), Window = owner.Handle, Id = ++serial,
            Flags = Message | Icon | Tip | Info, MessageId = Callback, IconHandle = icon.Handle,
            Tooltip = "vsFluid · Site activity", Title = host.Length > 60 ? "…" + host[^59..] : host,
            Body = count < 0 ? "New activity" : count == 1 ? "1 unread item" : Attention.Label(count) + " unread items",
            InfoFlags = NoSound | RespectQuietTime
        };
        if (Shell_NotifyIcon(Add, ref alert.data)) owner.AddHook(alert.Handle);
        else
        {
            // Keep the origin visible even on desktops where the notification area is unavailable.
            var banner = target.Owner.ActivityBanner;
            foreach (var previous in active.Where(x => x.fallback?.Parent == banner).ToArray()) previous.Close();
            alert.fallback = Ui.Button(host + "   ·   " + alert.data.Body + "    →", () =>
            {
                if (!active.Contains(alert)) return;
                alert.Close();
                Attention.Focus(target);
            }, "Open site activity");
            alert.fallback.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "Card");
            banner.Children.Add(alert.fallback);
            alert.timer.Interval = TimeSpan.FromSeconds(8);
        }
        active.Add(alert);
        alert.timer.Start();
    }

    IntPtr Handle(IntPtr hwnd, int message, IntPtr id, IntPtr action, ref bool handled)
    {
        if (message != Callback || id.ToInt64() != data.Id) return IntPtr.Zero;
        handled = true;
        switch (action.ToInt64())
        {
            case 0x405: // NIN_BALLOONUSERCLICK
            case 0x202: // WM_LBUTTONUP
                Close();
                Attention.Focus(tab);
                break;
            case 0x205: Attention.Menu(tab.Owner.AttentionBell); break;
            case 0x403: case 0x404: Close(); break;
        }
        return IntPtr.Zero;
    }

    void Close()
    {
        if (!active.Remove(this)) return;
        timer.Stop();
        if (fallback != null)
        {
            tab.Owner.ActivityBanner.Children.Remove(fallback);
            return;
        }
        if (!source.IsDisposed) source.RemoveHook(Handle);
        Shell_NotifyIcon(Delete, ref data);
    }

    internal static void Remove(BrowserTab target)
    {
        foreach (var item in active.Where(x => x.tab == target).ToArray()) item.Close();
    }

    internal static void Clear()
    {
        foreach (var item in active.ToArray()) item.Close();
    }
}

