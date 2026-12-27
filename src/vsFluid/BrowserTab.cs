using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using VsFluid.Core;

namespace VsFluid;

public sealed class BrowserTab : IDisposable
{
    internal Attention Attention { get; }
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public AgentSession? Agent { get; }
    public MainWindow Owner { get; }
    public string Title { get; private set; } = "Start Page";
    public string Url { get; private set; } = "";
    public bool Loading { get; private set; }
    public Grid Surface { get; } = new();
    public WebView2? Web { get; private set; }
    public StartPage? Start { get; private set; }
    public bool Failed { get; private set; }
    public bool Disposed { get; private set; }
    public long Generation { get; private set; }
    Task? initialization;
    bool offline;
    long iconRequest;
    string? savedIconUrl;
    public System.Windows.Media.Imaging.BitmapSource? Favicon { get; private set; }

    void SetIcon(System.Windows.Media.Imaging.BitmapSource? icon)
    {
        if (Favicon == icon) return;
        Favicon = icon;
        Owner.UpdateHeader(this);
        // A page can animate its favicon. Persist at most once per bookmarked document.
        if (Agent == null && icon != null && savedIconUrl != Url && App.Preferences.Bookmarks.Any(b => b.Url == Url))
        {
            savedIconUrl = Url;
            SiteIcons.SaveBookmark(Url, icon);
        }
    }

    async Task RefreshIcon(CoreWebView2 core)
    {
        if (Disposed || Failed || offline || Loading || Agent?.Revoked == true || Web?.CoreWebView2 != core) return;
        var request = ++iconRequest;
        try
        {
            var source = core.Source;
            if (string.IsNullOrEmpty(core.FaviconUri)) { SetIcon(null); return; }
            using var stream = await core.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);
            if (request != iconRequest || Disposed || Failed || Agent?.Revoked == true || Web?.CoreWebView2 != core) return;
            if (source != core.Source) return;
            SetIcon(stream == null ? null : SiteIcons.Read(stream));
        }
        catch (Exception e) when (e is IOException or ArgumentException or InvalidOperationException or
            NotSupportedException or System.Runtime.InteropServices.COMException or OperationCanceledException)
        {
            if (request == iconRequest && !Disposed) SetIcon(null);
        }
    }
    public BrowserTab(MainWindow owner, AgentSession? agent = null)
    {
        Owner = owner; Agent = agent; Attention = new Attention(this);
        if (agent is null) { Start = new StartPage(owner); Surface.Children.Add(Start); }
    }
    // WebView2 environments are dispatcher-affine. Share setup, never controller options.
    static readonly Dictionary<string, Task<CoreWebView2Environment>> environments = new();
    async Task Initialize()
    {
        // The native browser child window receives its own mouse messages.
        // Keep it inside the window resize perimeter while restored.
        var view = new WebView2();
        var style = new Style(typeof(WebView2));
        var restored = new DataTrigger
        {
            Binding = new System.Windows.Data.Binding(nameof(Window.WindowState)) { Source = Owner },
            Value = WindowState.Normal
        };
        restored.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(6, 0, 6, 6)));
        style.Triggers.Add(restored);
        view.Style = style;
        // Match the shell during initialization, then restore normal page background semantics.
        bool darkStartup = App.Dark;
        if (darkStartup) view.DefaultBackgroundColor = System.Drawing.Color.FromArgb(29, 37, 46);
        Web = view;
        Surface.Children.Clear();
        Surface.Children.Add(view);
        Start = null;
        string directory = Path.Combine(App.DataPath, Agent is null ? "Personal" : "Agents");
        if (!environments.TryGetValue(directory, out var setup))
        {
            var environmentOptions = new CoreWebView2EnvironmentOptions();
            if (SmartScrollbars.AutoHide)
                environmentOptions.ScrollBarStyle = CoreWebView2ScrollbarStyle.FluentOverlay;
            environments[directory] = setup = CoreWebView2Environment.CreateAsync(null, directory, environmentOptions);
        }
        void ForgetEnvironment()
        {
            if (environments.TryGetValue(directory, out var cached) && cached == setup)
                environments.Remove(directory);
        }
        CoreWebView2Environment environment;
        try { environment = await setup; }
        catch { ForgetEnvironment(); throw; }
        if (Disposed) return;
        var options = environment.CreateCoreWebView2ControllerOptions();
        options.ProfileName = Agent?.Id ?? "Personal"; options.IsInPrivateModeEnabled = Agent is not null;
        try { await Web.EnsureCoreWebView2Async(environment, options); }
        catch { ForgetEnvironment(); throw; }
        if (Disposed) return;
        var core = Web.CoreWebView2;
        if (darkStartup)
        {
            void RevealDocument(object? sender, CoreWebView2DOMContentLoadedEventArgs args)
            {
                core.DOMContentLoaded -= RevealDocument;
                if (!Disposed && Web == view) view.DefaultBackgroundColor = System.Drawing.Color.White;
            }
            core.DOMContentLoaded += RevealDocument;
        }
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDevToolsEnabled = Agent is null;
        core.Settings.IsPasswordAutosaveEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = Agent is null;
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.IsWebMessageEnabled = Agent == null;
        if (Agent == null)
        {
            // CoreWebView2.WebMessageReceived is top-document only. No host objects or commands.
            core.WebMessageReceived += (_, e) =>
            {
                if (offline || Web != view || Disposed || Failed || e.Source != core.Source) return;
                string text;
                try { text = e.TryGetWebMessageAsString(); }
                catch (ArgumentException) { return; }
                Attention.Message(e.Source, text);
            };
            await core.AddScriptToExecuteOnDocumentCreatedAsync(Attention.Script);
            if (Disposed || Web != view) return;
        }
        core.Settings.AreDefaultScriptDialogsEnabled = Agent is null;
        core.ScriptDialogOpening += (_, _) => { /* Agent dialogs are dismissed, never automatically accepted. */ };
        core.FaviconChanged += (_, _) => _ = RefreshIcon(core);
        core.NavigationStarting += (_, e) =>
        {
            try
            {
                if (e.Uri != "about:blank") AddressRouter.ValidateUrl(e.Uri);
                if (offline && e.Uri != "about:blank") throw new ArgumentException("Offline previews cannot navigate.");
                if (Agent is not null && (!App.Server.Enabled || Agent.Revoked)) throw new ArgumentException("Agent access has ended.");
                Owner.Permissions.Cancel(this);
                Attention.Reset(); SiteNotifications.Clear(this);
                savedIconUrl = null;
                iconRequest++; SetIcon(null);
                Generation++; Loading = true; if (Owner.Selected == this) Owner.UpdateChrome();
            }
            catch (ArgumentException ex) { e.Cancel = true; Owner.SetStatus(ex.Message); }
        };
        core.NavigationCompleted += (_, e) =>
        {
            Loading = false;
            if (e.IsSuccess && Agent == null && !offline && !Disposed && Web == view && !Failed)
                App.History.Record(core.Source, core.DocumentTitle);
            if (e.IsSuccess) _ = RefreshIcon(core);
            if (Owner.Selected != this) return;
            if (!e.IsSuccess && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled) Owner.SetStatus("Page could not load: " + e.WebErrorStatus + ". Use Reload to retry.");
            else Owner.SetStatus(Agent is null ? "" : "Agent workspace · " + Agent.Name);
            if (Owner.Selected == this) Owner.UpdateChrome();
        };
        core.SourceChanged += (_, _) => { if (!offline) Url = core.Source; if (Owner.Selected == this) Owner.UpdateChrome(); };
        core.DocumentTitleChanged += (_, _) => { Title = core.DocumentTitle; if (!offline && Web == view) Attention.Title(Title); if (Owner.Selected == this) Owner.UpdateChrome(); else Owner.UpdateHeader(this); };
        core.NewWindowRequested += OpenPopout;
        core.NotificationReceived += (_, e) =>
        {
            if (Web != view || offline || Agent != null) { e.Handled = true; return; }
            SiteNotifications.Receive(this, e);
        };
        core.PermissionRequested += (_, e) =>
        {
            bool notifications = e.PermissionKind == CoreWebView2PermissionKind.Notifications;
            if (notifications && (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var origin) || origin.Scheme != "https" ||
                !Uri.TryCreate(core.Source, UriKind.Absolute, out var page) || origin.GetLeftPart(UriPartial.Authority) != page.GetLeftPart(UriPartial.Authority)))
            {
                e.SavesInProfile = false;
                e.State = CoreWebView2PermissionState.Deny;
                return;
            }
            e.SavesInProfile = false;
            e.State = CoreWebView2PermissionState.Deny;
            if (Agent != null || offline || Failed || Disposed || Owner.Selected != this || Web != view) return;
            var deferral = e.GetDeferral();
            var generation = Generation;
            void Complete(bool allowed)
            {
                try
                {
                    if (allowed && !Disposed && !Failed && Web == view && Generation == generation && Owner.Selected == this)
                    {
                        e.SavesInProfile = notifications;
                        e.State = CoreWebView2PermissionState.Allow;
                    }
                }
                catch (System.Runtime.InteropServices.COMException) { /* Renderer disconnected. */ }
                finally
                {
                    try { deferral.Complete(); }
                    catch (System.Runtime.InteropServices.COMException) { /* Renderer disconnected. */ }
                }
            }
            Owner.Permissions.Ask(this, e.Uri, e.PermissionKind.ToString(), Complete);
        };
        core.DownloadStarting += (_, e) => { if (Agent is not null || offline) { e.Cancel = true; Owner.SetStatus("Downloads from agent and offline pages are unavailable in this preview."); } };
        core.ProcessFailed += (_, e) =>
        {
            iconRequest++; SetIcon(null);
            Owner.Permissions.Cancel(this);
            Attention.Reset(); SiteNotifications.Clear(this);
            ForgetEnvironment();
            Failed = true; Loading = false; Generation++;
            var message = "Browser process stopped: " + e.ProcessFailedKind + ". Reload to create a fresh browser view.";
            Owner.SetStatus(message);
            var error = new StackPanel { Margin = new Thickness(40), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            error.Children.Add(Ui.Text("The browser engine stopped", 24, true)); var detail = Surfaces.Muted(message); detail.Margin = new Thickness(0, 12, 0, 18); detail.MaxWidth = 420; error.Children.Add(detail);
            error.Children.Add(Surfaces.Primary("Retry", async () => { try { await Navigate(Url); } catch (Exception ex) { Owner.SetStatus(ex.Message); } }));
            Surface.Children.Clear(); Surface.Children.Add(error); if (Owner.Selected == this) Owner.UpdateChrome();
        };
    }
    bool CanPopOut() => Agent == null && !offline && !Disposed && !Failed &&
        Owner.Selected == this && Owner.IsVisible && Owner.WindowState != WindowState.Minimized;

    internal static bool ValidPopoutTarget(string uri)
    {
        // window.open() often starts blank and the opener then writes the document.
        if (uri is "" or "about:blank") return true;
        try { AddressRouter.ValidateUrl(uri); return true; }
        catch (ArgumentException) { return false; }
    }

    async void OpenPopout(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (!CanPopOut() || !ValidPopoutTarget(e.Uri)) return;
        var generation = Generation;
        var opener = Web;
        bool Current() => CanPopOut() && Generation == generation && Web == opener;
        var deferral = e.GetDeferral();
        MainWindow? child = null;
        try
        {
            if (!e.IsUserInitiated)
            {
                var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                Owner.Permissions.Ask(this, e.OriginalSourceFrameInfo?.Source ?? Url, "Popups",
                    allow => decision.TrySetResult(allow));
                if (!await decision.Task || !Current()) return;
            }

            // Leave the WebView event stack before creating another WPF window.
            await System.Windows.Threading.Dispatcher.Yield();
            if (!Current()) return;
            child = new MainWindow { ShowActivated = false, ShowInTaskbar = false, Opacity = 0 };
            var tab = child.Selected!;
            var features = e.WindowFeatures;
            if (features.HasSize)
            {
                var area = SystemParameters.WorkArea;
                child.Width = Math.Clamp((double)features.Width, child.MinWidth, Math.Max(area.Width, child.MinWidth));
                child.Height = Math.Clamp((double)features.Height + 88, child.MinHeight, Math.Max(area.Height, child.MinHeight));
            }
            child.Show();
            // Give WebView2 a fresh, unnavigated controller in the opener's environment
            // and profile. Navigating the URL ourselves would lose the WindowProxy.
            tab.initialization = tab.Initialize();
            await tab.initialization.WaitAsync(TimeSpan.FromSeconds(20));
            if (!Current() || tab.Disposed || tab.Failed || tab.Generation != 0) return;
            var target = tab.Web!.CoreWebView2;
            target.WindowCloseRequested += (_, _) => tab.Owner.Dispatcher.InvokeAsync(() =>
            {
                if (tab.Disposed) return;
                if (tab.Owner.Tabs.Count == 1) tab.Owner.Close();
                else tab.Owner.CloseTab(tab);
            });
            e.NewWindow = target;
            child.ShowInTaskbar = true;
            child.Opacity = 1;
            child.Activate();
            tab.Web.Focus();
            child = null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (Current()) Owner.SetStatus("Could not open the popout. Try again.");
        }
        finally
        {
            try { deferral.Complete(); }
            catch (System.Runtime.InteropServices.COMException) { /* Opener disconnected. */ }
            if (child?.IsVisible == true) child.Close();
        }
    }

    public async Task Navigate(string url)
    {
        if (Disposed) throw new InvalidOperationException("Tab closed.");
        if (url != "vsfluid://playground") url = AddressRouter.ValidateUrl(url);
        if (Failed) { Web?.Dispose(); Web = null; initialization = null; Failed = false; }
        initialization ??= Initialize();
        try { await initialization; }
        catch { Failed = true; throw; }
        if (Disposed) throw new InvalidOperationException("Tab closed.");
        iconRequest++; SetIcon(null);
        offline = url == "vsfluid://playground"; Url = url; Loading = true;
        if (offline) Web!.CoreWebView2.NavigateToString(DemoDocuments.Mission);
        else Web!.CoreWebView2.Navigate(url);
        if (Owner.Selected == this) Owner.UpdateChrome();
    }
    public Task<JsonNode?> Snapshot(int offset, int start) => Inspect(offset, start, false);
    internal Task<JsonNode?> PageText() => Inspect(0, 0, true);
    async Task<JsonNode?> Inspect(int offset, int start, bool textOnly)
    {
        if (Failed || Web?.CoreWebView2 is null || Loading) throw new InvalidOperationException("Page is not ready. Try again after navigation completes.");
        var generation = Generation;
        // Read-only script in a separate JavaScript world; page-defined globals cannot replace the inspector.
        var tree = JsonNode.Parse(await Web.CoreWebView2.CallDevToolsProtocolMethodAsync("Page.getFrameTree", "{}"))!;
        var frame = tree["frameTree"]!["frame"]!["id"]!.GetValue<string>();
        var world = JsonNode.Parse(await Web.CoreWebView2.CallDevToolsProtocolMethodAsync("Page.createIsolatedWorld", new JsonObject { ["frameId"] = frame, ["worldName"] = "vsFluid.Inspector" }.ToJsonString()))!;
        var expression = textOnly ? "(document.body?.innerText || '').slice(0,12000)" : $$"""
        (() => {
          const text = (document.body?.innerText || '');
          const visible = [];
          let skip = {{start}};
          for (const e of document.querySelectorAll('a[href],button,input,textarea,select,[role="button"],[contenteditable="true"]')) {
            const r = e.getBoundingClientRect();
            if (r.width <= 0 || r.height <= 0) continue;
            const style = getComputedStyle(e);
            if (style.visibility === 'hidden' || style.display === 'none') continue;
            if (skip > 0) { skip--; continue; }
            visible.push(e);
            if (visible.length === 101) break;
          }
          const controls = visible.slice(0,100).map((e,i) => ({
            ref: '{{generation}}:' + (i+{{start}}), tag: e.tagName.toLowerCase(), type: e.type || '',
            name: (e.getAttribute('aria-label') || e.labels?.[0]?.innerText || e.innerText || e.getAttribute('placeholder') || '').slice(0,200),
            disabled: !!e.disabled
          }));
          return { title: document.title, url: location.href, text: text.slice({{offset}},{{offset + 12000}}),
            nextOffset: text.length > {{offset + 12000}} ? {{offset + 12000}} : null, controls,
            nextStart: visible.length > 100 ? {{start + 100}} : null, untrusted: true };
        })()
        """;
        var response = JsonNode.Parse(await Web.CoreWebView2.CallDevToolsProtocolMethodAsync("Runtime.evaluate", new JsonObject
        { ["expression"] = expression, ["contextId"] = world["executionContextId"]!.DeepClone(), ["returnByValue"] = true }.ToJsonString()))!;
        if (generation != Generation || Disposed || Agent?.Revoked == true) throw new InvalidOperationException("Document or access changed during snapshot.");
        if (response["exceptionDetails"] is not null) throw new InvalidOperationException("Could not inspect this document.");
        return response["result"]?["value"]?.DeepClone();
    }
    public object Info() => new { id = Id, window = Owner.Id, title = Title, url = Url, selected = Owner.Selected == this, loading = Loading };
    public void Dispose() { Disposed = true; Attention.Reset(); SiteNotifications.Clear(this); Owner.Permissions.Cancel(this); iconRequest++; Favicon = null; Generation++; Web?.Dispose(); Surface.Children.Clear(); }
}












