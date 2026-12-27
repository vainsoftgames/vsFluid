using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using VsFluid.Core;

namespace VsFluid;

public sealed class MainWindow : Window
{
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public List<BrowserTab> Tabs { get; } = [];
    public BrowserTab? Selected { get; private set; }
    internal StackPanel ActivityBanner { get; } = new();
    internal Button AttentionBell { get; }
    internal AddressCompletion Completion { get; }
    readonly Grid page = new();
    internal PermissionBar Permissions { get; } = new();
    readonly StackPanel strip = new() { Orientation = Orientation.Horizontal };
    readonly ScrollViewer tabScroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
    readonly TextBox address = new() { FontSize = 13, Padding = new Thickness(8, 3, 8, 3), VerticalContentAlignment = VerticalAlignment.Center, BorderThickness = new Thickness(0), Background = Brushes.Transparent };
    readonly Border agents = new() { Width = 292, Padding = new Thickness(16), Visibility = Visibility.Collapsed };
    readonly TextBlock status = Ui.Text("", 11);
    readonly Button back, forward, reload, star, settingsButton;
    string? updateVersion;
    internal void ShowUpdate(string version)
    {
        updateVersion = version;
        settingsButton.Content = "\uE896";
        settingsButton.ToolTip = "Update available · vsFluid " + version;
        settingsButton.SetResourceReference(Control.ForegroundProperty, "Accent");
    }
    readonly System.Windows.Shapes.Ellipse agentStatus = new() { Width = 6, Height = 6, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
    readonly TextBox find = new() { Width = 225 };
    readonly DockPanel findBar = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(12, 4, 12, 4) };
    readonly Stack<string> closed = new();
    TasksWindow? tasks;
    bool updating;
    public MainWindow()
    {
        Icon = App.WindowIcon();
        Title = "vsFluid"; Width = 1180; Height = 780; MinWidth = 780; MinHeight = 510;
        FontFamily = new FontFamily("Segoe UI"); FontSize = 13;
        SetResourceReference(BackgroundProperty, "Base"); SetResourceReference(ForegroundProperty, "Ink");
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 36, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
        var root = new DockPanel { LastChildFill = true }; root.SetResourceReference(Panel.BackgroundProperty, "Base"); var frame = new Grid();
        frame.Children.Add(root);
        // Keep WindowChrome in charge of the perimeter, even over interactive caption controls.
        var grip = new Border { BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(6) };
        frame.Children.Add(grip);
        Content = frame;
        StateChanged += (_, _) => grip.Visibility = WindowState == WindowState.Normal ? Visibility.Visible : Visibility.Collapsed;
        var title = new DockPanel { Height = 36, Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(title, Dock.Top); root.Children.Add(title);
        var caption = new StackPanel { Orientation = Orientation.Horizontal, Width = 138 };
        DockPanel.SetDock(caption, Dock.Right); title.Children.Add(caption); WindowChrome.SetIsHitTestVisibleInChrome(caption, true);
        Button Caption(string glyph, string label, Action action)
        {
            var button = Ui.Button(glyph, action, label); button.Width = 46; button.Height = 36; button.Margin = new Thickness(0); button.Padding = new Thickness(0); button.Tag = new CornerRadius(0); button.FontFamily = new FontFamily("Segoe MDL2 Assets"); button.FontSize = 10; button.HorizontalContentAlignment = HorizontalAlignment.Center;
            caption.Children.Add(button); return button;
        }
        Caption("\uE921", "Minimize", () => WindowState = WindowState.Minimized);
        var maximize = Caption("\uE922", "Maximize", () => { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; });
        StateChanged += (_, _) => { maximize.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922"; maximize.ToolTip = WindowState == WindowState.Maximized ? "Restore" : "Maximize"; System.Windows.Automation.AutomationProperties.SetName(maximize, maximize.ToolTip.ToString()); };
        var closeWindow = Caption("\uE8BB", "Close window", () => Close());
        closeWindow.MouseEnter += (_, _) => { closeWindow.Background = Ui.Brush("#C42B1C"); closeWindow.Foreground = Brushes.White; };
        closeWindow.MouseLeave += (_, _) => { closeWindow.Background = Brushes.Transparent; closeWindow.SetResourceReference(Control.ForegroundProperty, "Ink"); };
        var actions = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(actions, Dock.Right); title.Children.Add(actions);
        actions.Children.Add(Ui.Button("⌄", SearchTabs, "Search tabs"));
        AttentionBell = Ui.Button("", () => Attention.Menu(AttentionBell!), "Site activity");
        AttentionBell.Visibility = Visibility.Collapsed;
        AttentionBell.FontSize = 12;
        AttentionBell.Padding = new Thickness(6, 2, 6, 2);
        actions.Children.Add(AttentionBell);
        var live = Ui.Button("≋  Live", () => { }, "Live voice is not available in this Windows preview"); live.IsEnabled = false; ToolTipService.SetShowOnDisabled(live, true); live.Tag = new CornerRadius(16); live.FontSize = 13; live.FontWeight = FontWeights.SemiBold; live.SetResourceReference(Control.BackgroundProperty, "Selected"); actions.Children.Add(live);
        var agentButton = Ui.Button("Agents", ToggleAgents, "Agents (Ctrl+Shift+A)"); agentButton.Tag = new CornerRadius(16); agentButton.FontWeight = FontWeights.SemiBold; agentButton.SetResourceReference(Control.BackgroundProperty, "Selected"); var agentLabel = new StackPanel { Orientation = Orientation.Horizontal }; agentLabel.Children.Add(new ShortcutIcon("Playground") { Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }); agentLabel.Children.Add(Ui.Text("Agents", 13, true)); agentStatus.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Muted"); agentLabel.Children.Add(agentStatus); agentButton.Content = agentLabel; actions.Children.Add(agentButton);
        WindowChrome.SetIsHitTestVisibleInChrome(actions, true);
        var plus = Ui.Button("+", () => NewTab(), "New tab (Ctrl+T)"); plus.Width = 28; DockPanel.SetDock(plus, Dock.Right); title.Children.Add(plus); WindowChrome.SetIsHitTestVisibleInChrome(plus, true);
        tabScroll.Content = strip; title.Children.Remove(plus); DockPanel.SetDock(tabScroll, Dock.Left); title.Children.Add(tabScroll); DockPanel.SetDock(plus, Dock.Left); title.Children.Add(plus); title.Children.Add(new Border()); WindowChrome.SetIsHitTestVisibleInChrome(tabScroll, true);
        var navFrame = new Border { Height = 47, Padding = new Thickness(12, 6, 12, 6), BorderThickness = new Thickness(0, 0, 0, 1) };
        navFrame.SetResourceReference(Border.BackgroundProperty, "Nav"); navFrame.SetResourceReference(Border.BorderBrushProperty, "Line");
        DockPanel.SetDock(navFrame, Dock.Top); root.Children.Add(navFrame);
        var nav = new DockPanel(); navFrame.Child = nav;
        back = Ui.Button("❮", () => Selected?.Web?.GoBack(), "Back (Alt+Left)");
        forward = Ui.Button("❯", () => Selected?.Web?.GoForward(), "Forward (Alt+Right)");
        reload = Ui.Button("↻", Reload, "Reload / Stop (Ctrl+R)");
        back.Padding = new Thickness(0); forward.Padding = new Thickness(0); reload.Padding = new Thickness(0); back.Width = 32; forward.Width = 32; reload.Width = 32; back.FontSize = 15; forward.FontSize = 15; reload.FontSize = 20;
        nav.Children.Add(back); nav.Children.Add(forward); nav.Children.Add(reload);
        var more = Ui.Button("•••", More, "More"); DockPanel.SetDock(more, Dock.Right); nav.Children.Add(more);
        settingsButton = Ui.Button("\uE713", () => ShowSettings(updateVersion == null ? 0 : 2), "Settings (Ctrl+,)");
        settingsButton.FontFamily = new FontFamily("Segoe MDL2 Assets");
        settingsButton.FontSize = 16;
        DockPanel.SetDock(settingsButton, Dock.Right);
        nav.Children.Add(settingsButton);
        var bookmarks = Ui.Button("▤", ShowBookmarks, "Bookmarks"); DockPanel.SetDock(bookmarks, Dock.Right); nav.Children.Add(bookmarks);
        var addressFrame = new Border { CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Margin = new Thickness(8, 0, 8, 0), Padding = new Thickness(8, 0, 4, 0) };
        addressFrame.SetResourceReference(Border.BackgroundProperty, "Base"); addressFrame.SetResourceReference(Border.BorderBrushProperty, "Line"); nav.Children.Add(addressFrame);
        var addressRow = new DockPanel(); addressFrame.Child = addressRow; addressRow.Children.Add(new ShortcutIcon("Search") { Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4,0,4,0) });
        star = Ui.Button("☆", ToggleBookmark, "Bookmark page (Ctrl+D)"); DockPanel.SetDock(star, Dock.Right); addressRow.Children.Add(star);
        var editor = new Grid(); var placeholder = Ui.Text("Search or enter website address", 13); placeholder.Opacity = .55; placeholder.IsHitTestVisible = false; placeholder.Margin = new Thickness(8, 0, 0, 0);
        editor.Children.Add(address); editor.Children.Add(placeholder); addressRow.Children.Add(editor);
        address.TextChanged += (_, _) => placeholder.Visibility = address.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        System.Windows.Automation.AutomationProperties.SetName(address, "Website address or search");
        Completion = new AddressCompletion(this);
        Completion.Attach(address,addressFrame);
        address.GotKeyboardFocus += (_, _) => address.SelectAll();
        address.PreviewMouseLeftButtonDown += (_, e) => { if (!address.IsKeyboardFocusWithin) { address.Focus(); e.Handled = true; } };
        address.LostKeyboardFocus += (_, _) => { if (Selected != null) address.Text = Selected.Url; };
        DockPanel.SetDock(Permissions, Dock.Top);
        root.Children.Add(Permissions);
        DockPanel.SetDock(ActivityBanner, Dock.Top);
        root.Children.Add(ActivityBanner);
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && Completion.Close()) { e.Handled = true; return; }
            if (e.Key != Key.Escape || !Permissions.IsVisible) return;
            Permissions.Cancel();
            e.Handled = true;
        };
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized) Permissions.Cancel(); };
        DockPanel.SetDock(findBar, Dock.Top); root.Children.Add(findBar);
        findBar.LastChildFill = false;
        var closeFind = Ui.Button("×", () => findBar.Visibility = Visibility.Collapsed, "Close find"); DockPanel.SetDock(closeFind, Dock.Right); findBar.Children.Add(closeFind);
        var findLabel = Surfaces.Muted("Find in page", 12); findLabel.Margin = new Thickness(0, 0, 12, 0); findBar.Children.Add(findLabel);
        find.Height = 32; find.Padding = new Thickness(10, 4, 10, 4); findBar.Children.Add(find);
        findBar.Children.Add(Ui.Button("↑", () => Find(true), "Previous match")); findBar.Children.Add(Ui.Button("↓", () => Find(false), "Next match"));
        find.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Find(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)); e.Handled = true; } };
        var footer = new Border { Padding = new Thickness(12, 2, 12, 2), Child = status, Visibility = Visibility.Collapsed };
 DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        agents.SetResourceReference(Border.BackgroundProperty, "Nav"); DockPanel.SetDock(agents, Dock.Right); root.Children.Add(agents);
        root.Children.Add(page);
        SizeChanged += (_, e) => { if (e.WidthChanged) SizeTabs(); };
        PreviewKeyDown += Keys;
        Closed += (_, _) => { foreach (var tab in Tabs) tab.Dispose(); Tabs.Clear(); headers.Clear(); };
        NewTab();
        Loaded += (_, _) => { if (ShowActivated && Selected is { Agent: null, Url: "" }) address.Focus(); Attention.Refresh(); };
    }
    public BrowserTab NewTab(AgentSession? agent = null, bool focusAddress = true)
    {
        var tab = new BrowserTab(this, agent); Tabs.Add(tab); page.Children.Add(tab.Surface); AddTabHeader(tab); SizeTabs();
        // Keep an already empty editor focused when opening another blank tab.
        bool keepFocus = focusAddress && agent == null && address.IsKeyboardFocused && address.Text.Length == 0;
        SelectTab(tab, keepFocus);
        if (!keepFocus && focusAddress && agent == null && IsLoaded) address.Focus();
        return tab;
    }
    public void Select(BrowserTab tab) => SelectTab(tab, false);

    void SelectTab(BrowserTab tab, bool keepAddressFocus)
    {
        if (!Tabs.Contains(tab)) throw new InvalidOperationException("Tab no longer exists.");
        if (Selected != tab)
        {
            bool transferFocus = address.IsKeyboardFocusWithin || Selected?.Start?.Search.IsKeyboardFocusWithin == true;
            if (Selected is { } old)
            {
                Completion.Close();
                if (transferFocus && !keepAddressFocus) headers[tab].Choose.Focus();
                Permissions.Cancel(old);
                old.Surface.Visibility = Visibility.Collapsed;
                old.Surface.IsHitTestVisible = false;
                if (headers.TryGetValue(old, out var previous)) previous.Shell.ClearValue(Border.BackgroundProperty);
            }
            Selected = tab;
            if (transferFocus) address.Text = tab.Url;
            tab.Surface.Visibility = Visibility.Visible;
            tab.Surface.IsHitTestVisible = true;
            var shell = headers[tab].Shell;
            shell.SetResourceReference(Border.BackgroundProperty, "Selected");
            if (shell.IsLoaded) shell.BringIntoView();
        }
        UpdateChrome();
    }
    public void CloseTab(BrowserTab tab)
    {
        int index = Tabs.IndexOf(tab);
        if (index < 0) return;
        if (closed.Count < 10 && App.Preferences.AddressHistory && tab.Agent == null &&
            tab.Url.Length != 0 && AddressHistory.SafeUrl(tab.Url) == tab.Url) closed.Push(tab.Url);
        Tabs.RemoveAt(index); page.Children.Remove(tab.Surface); tab.Dispose();
        strip.Children.Remove(headers[tab].Shell);
        headers.Remove(tab);
        SizeTabs();
        if (Tabs.Count == 0) { NewTab(); return; }
        if (Selected == tab) Select(Tabs[Math.Min(index, Tabs.Count - 1)]); else UpdateChrome();
    }
    public async void NavigateInput(string input)
    {
        try { if (Selected is not null) await Selected.Navigate(AddressRouter.Resolve(input, App.Preferences.Search)); }
        catch (Exception ex) { SetStatus(ex.Message); }
    }
    public void UpdateChrome()
    {
        if (updating || Selected is null) return;
        updating = true;
        if (!address.IsKeyboardFocusWithin) address.Text = Selected.Url;
        address.ToolTip = Selected.Agent is null ? "Personal tab" : "Isolated agent workspace";
        back.IsEnabled = !Selected.Failed && Selected.Web?.CanGoBack == true; forward.IsEnabled = !Selected.Failed && Selected.Web?.CanGoForward == true;
        reload.Content = Selected.Loading ? "×" : "↻";
        star.Content = App.Preferences.Bookmarks.Any(b => b.Url == Selected.Url) ? "★" : "☆";
        Title = (Selected.Title.Length > 0 ? Selected.Title + " — " : "") + "vsFluid";
        UpdateHeader(Selected); updating = false;
    }
    sealed record HeaderParts(Border Shell, DockPanel Row, Button Choose, Button Close, TextBlock Label, Border Icon, Border Badge);
    readonly Dictionary<BrowserTab, HeaderParts> headers = new();

    bool revealPending;
    void SizeTabs()
    {
        double allocated = Math.Max(116, Math.Min(Tabs.Count * 218, Math.Max(MinWidth, ActualWidth) - 470 - (AttentionBell.Visibility == Visibility.Visible ? 70 : 0)));
        bool changed = tabScroll.Width != allocated;
        tabScroll.Width = allocated;
        if (changed && !revealPending && IsLoaded)
        {
            revealPending = true;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
            {
                revealPending = false;
                if (Selected != null && headers.TryGetValue(Selected, out var selected)) selected.Shell.BringIntoView();
            }));
        }
        double width = Math.Clamp(allocated / Math.Max(1, Tabs.Count) - 4, 116, 214);
        foreach (var header in headers.Values)
        {
            if (header.Row.Width == width) continue;
            header.Row.Width = width;
            header.Label.MaxWidth = width - (header.Badge.Visibility == Visibility.Visible ? 98 : 64);
        }
    }

    internal void UpdateHeader(BrowserTab tab)
    {
        if (!headers.TryGetValue(tab, out var header)) return;
        if (tab.Favicon is { } favicon)
        {
            if (header.Icon.Child is Image image) image.Source = favicon;
            else header.Icon.Child = new Image { Source = favicon };
        }
        else if (header.Icon.Child is not FluidMark) header.Icon.Child = new FluidMark();
        var text = (tab.Agent is null ? "" : "● ") + tab.Title;
        if (header.Label.Text == text && header.Choose.ToolTip != null) return;
        header.Label.Text = text;
        header.Choose.ToolTip = tab.Title;
        header.Close.ToolTip = "Close " + tab.Title;
        System.Windows.Automation.AutomationProperties.SetName(header.Choose, tab.Title);
        System.Windows.Automation.AutomationProperties.SetName(header.Close, "Close " + tab.Title);
    }

    void AddTabHeader(BrowserTab tab)
    {
        var row = new DockPanel { Background = Brushes.Transparent };
        var shell = new Border { CornerRadius = new CornerRadius(8), Child = row,
            Height = 30, Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center };
        shell.SetResourceReference(StyleProperty, "TabPill");
        var close = Ui.Button("\uE8BB", () => CloseTab(tab), "Close " + tab.Title);
        close.Margin = new Thickness(2, 0, 5, 0);
        close.Padding = new Thickness(0);
        close.Width = close.Height = close.MinHeight = 20;
        close.Tag = new CornerRadius(10);

        close.FontFamily = new FontFamily("Segoe MDL2 Assets");
        close.FontSize = 9;
        close.HorizontalContentAlignment = HorizontalAlignment.Center;
        close.VerticalAlignment = VerticalAlignment.Center;
        // Reserve the hit target so titles and badges never jump on hover.
        close.Visibility = Visibility.Hidden;
        shell.MouseEnter += (_, _) => close.Visibility = Visibility.Visible;
        shell.MouseLeave += (_, _) => close.Visibility = Visibility.Hidden;
        DockPanel.SetDock(close, Dock.Right);
        row.Children.Add(close);
        var badge = new Border { CornerRadius = new CornerRadius(9), Background = Ui.Brush("#D72D50"),
            VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
        DockPanel.SetDock(badge, Dock.Right);
        row.Children.Add(badge);
        if (tab.Agent == null)
        {
            var mute = new MenuItem { Header = "Mute tab badges" };
            mute.Click += (_, _) => {
                tab.Attention.Toggle();
                mute.Header = tab.Attention.Muted ? "Unmute tab badges" : "Mute tab badges";
            };
            shell.ContextMenu = new ContextMenu();
            shell.ContextMenu.Items.Add(mute);
        }
        var choose = Ui.Button("", () => Select(tab), tab.Title);
        // Resolve a tab press before the editor loses focus or a popup changes mouse capture.
        shell.PreviewMouseDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left || e.OriginalSource is not DependencyObject hit ||
                hit == close || close.IsAncestorOf(hit)) return;
            e.Handled = true;
            Select(tab);
            choose.Focus();
        };
        choose.SetResourceReference(Control.TemplateProperty, "TabSelector");
        choose.Margin = new Thickness(0);
        choose.HorizontalContentAlignment = HorizontalAlignment.Left;
        choose.Padding = new Thickness(8, 0, 0, 0);
        choose.FontSize = 12;
        var tabLabel = new StackPanel { Orientation = Orientation.Horizontal };
        var icon = new Border { Width = 16, Height = 16, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        tabLabel.Children.Add(icon);
        var label = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center };
        tabLabel.Children.Add(label);
        choose.Content = tabLabel;
        row.Children.Add(choose);
        headers.Add(tab, new HeaderParts(shell, row, choose, close, label, icon, badge));
        UpdateHeader(tab);
        shell.Loaded += (_, _) => { if (Selected == tab) shell.BringIntoView(); };
        strip.Children.Add(shell);
    }

    internal void UpdateBadge(BrowserTab tab)
    {
        if (!headers.TryGetValue(tab, out var header)) return;
        var badge = header.Badge;
        int value = tab.Attention.Count;
        if ((badge.Tag as int? ?? 0) == value) return;
        badge.Tag = value;
        badge.Visibility = value == 0 ? Visibility.Collapsed : Visibility.Visible;
        header.Label.MaxWidth = header.Row.Width - (value == 0 ? 64 : 98);
        badge.Height = badge.MinWidth = value < 0 ? 9 : 17;
        badge.Padding = new Thickness(value < 0 ? 0 : 4, 0, value < 0 ? 0 : 4, 0);
        badge.Child = value <= 0 ? null : new TextBlock { Text = Attention.Label(value), FontSize = 10,
            FontWeight = FontWeights.Bold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center };
    }

    internal void UpdateAttention(int total)
    {
        bool visible = total > 0;
        var visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (AttentionBell.Visibility != visibility) { AttentionBell.Visibility = visibility; SizeTabs(); }
        if (visible)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(new TextBlock { Text = "\uEA8F", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 15, VerticalAlignment = VerticalAlignment.Center });
            line.Children.Add(Ui.Text("  " + Attention.Label(total), 12, true));
            AttentionBell.Content = line;
        }
        if (visible && App.Preferences.TaskbarTotal)
        {
            TaskbarItemInfo ??= new TaskbarItemInfo();
            TaskbarItemInfo.Overlay = Attention.Overlay(total);
        }
        else if (TaskbarItemInfo != null) TaskbarItemInfo.Overlay = null;
    }

    public void SetStatus(string text) { status.Text = text; if (status.Parent is Border footer) footer.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible; }
    public void RefreshTheme() { foreach (var tab in Tabs) tab.Start?.Refresh(); }
    void Reload()
    {
        if (Selected?.Failed == true) { NavigateInput(Selected.Url); return; }
        if (Selected?.Web is not { } web) return;
        if (Selected.Loading) web.Stop(); else web.Reload();
    }
    void ToggleAgents()
    {
        agents.Visibility = agents.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        RenderAgents();
    }
    void RenderAgents()
    {
        var stack = new StackPanel(); agents.Child = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var heading = new DockPanel { Margin = new Thickness(0, 0, 0, 18) }; var close = Ui.Button("×", ToggleAgents, "Close Agents panel"); DockPanel.SetDock(close, Dock.Right); heading.Children.Add(close); heading.Children.Add(Ui.Text("Agents", 20, true)); stack.Children.Add(heading);
        var intro = Surfaces.Muted("A private place for your agent to explore. Your personal tabs stay yours."); intro.Margin = new Thickness(0, 0, 0, 18); stack.Children.Add(intro);
        stack.Children.Add(Surfaces.Primary("Open Agent Tasks  ↗", ShowTasks));
        var access = new StackPanel();
        var enabled = new CheckBox { Content = "External MCP access", IsChecked = App.Server.Enabled, Margin = new Thickness(0, 0, 0, 10) };
        enabled.Click += (_, _) => { App.Server.SetEnabled(enabled.IsChecked == true); RenderAgents(); }; access.Children.Add(enabled);
        var badge = Ui.Text(App.Server.Enabled ? "●  Ready for a connection" : "○  Access is off", 12, true); badge.Foreground = Ui.Brush(App.Server.Enabled ? "#62CFAE" : App.Dark ? "#AFBFCD" : "#536A80"); access.Children.Add(badge);
        var note = Surfaces.Muted("Every new client needs your approval. Turn this off to end agent sessions.", 12); note.Margin = new Thickness(0, 9, 0, 0); access.Children.Add(note);
        var card = Surfaces.Card(access); card.Margin = new Thickness(0, 20, 0, 12); stack.Children.Add(card);
        var copy = Ui.Button("Copy MCP configuration", CopyConfig); copy.SetResourceReference(Control.BackgroundProperty, "Surface"); copy.Padding = new Thickness(10, 10, 10, 10); stack.Children.Add(copy);
        var supported = Surfaces.Muted("Private workspaces · page reading · viewport captures\n\nClicking, typing and shared teams are coming later.", 12); supported.Margin = new Thickness(0, 12, 0, 22); stack.Children.Add(supported);
        stack.Children.Add(Ui.Text("RECENT ACTIVITY", 11, true));
        if (App.Server.Activity.Count == 0) { var empty = Surfaces.Muted("Nothing here yet. Activity appears when an agent connects.", 12); empty.Margin = new Thickness(0, 12, 0, 0); stack.Children.Add(empty); }
        foreach (var line in App.Server.Activity.TakeLast(10).Reverse()) { var item = Surfaces.Muted(line, 11); item.Margin = new Thickness(0, 9, 0, 0); stack.Children.Add(item); }
    }
    void CopyConfig()
    {
        var helper = Path.Combine(AppContext.BaseDirectory, "vsFluid.Mcp.exe");
        if (!File.Exists(helper)) { SetStatus("Build with build.ps1 to place the MCP helper beside the browser."); return; }
        Clipboard.SetText(JsonSerializer.Serialize(new { mcpServers = new Dictionary<string, object> { ["vsFluid"] = new { command = helper, args = new[] { "--agent", "My agent" } } } }, new JsonSerializerOptions { WriteIndented = true }));
        SetStatus("MCP configuration copied.");
    }
    public void ShowTasks()
    {
        if (tasks is null) { tasks = new TasksWindow(); tasks.Closed += (_, _) => tasks = null; }
        tasks.Show(); tasks.Activate();
    }
    public void AddBookmark()
    {
        var dialog = Surfaces.Dialog(this, "Add bookmark", "Keep a favorite within easy reach on your Start Page.", 440, out var stack);
        var fields = new StackPanel();
        var name = new TextBox { Text = string.IsNullOrEmpty(Selected?.Url) ? "" : Selected?.Title ?? "", MaxLength = 100, Margin = new Thickness(0, 7, 0, 18) };
        var url = new TextBox { Text = Selected?.Url ?? "", MaxLength = 8192, Margin = new Thickness(0, 7, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(name, "Bookmark name"); System.Windows.Automation.AutomationProperties.SetName(url, "Website address");
        fields.Children.Add(Ui.Text("Name", 12, true)); fields.Children.Add(name); fields.Children.Add(Ui.Text("Website address", 12, true)); fields.Children.Add(url);
        stack.Children.Add(Surfaces.Card(fields));
        var validation = Surfaces.Muted("Use a complete https:// or http:// address.", 12); validation.Margin = new Thickness(0, 12, 0, 0); stack.Children.Add(validation);
        var actions = Surfaces.Actions(stack); actions.Children.Add(Surfaces.Cancel(dialog));
        var add = Surfaces.Primary("Add bookmark", () =>
        {
            var target = AddressRouter.ValidateUrl(url.Text.Trim());
            App.Preferences.Bookmarks.Add(new(name.Text.Trim(), target));
            App.SavePreferences();
            if (Selected is { Agent: null, Favicon: { } icon } && Selected.Url == target) SiteIcons.SaveBookmark(target, icon);
            RefreshTheme();
            UpdateChrome();
            dialog.Close();
        });
        add.IsDefault = true;
        actions.Children.Add(add);
        void Validate()
        {
            try { AddressRouter.ValidateUrl(url.Text.Trim()); add.IsEnabled = !string.IsNullOrWhiteSpace(name.Text); validation.Text = add.IsEnabled ? "Ready to add to your bookmarks." : "Give this bookmark a name."; }
            catch (ArgumentException) { add.IsEnabled = false; validation.Text = "Use a complete https:// or http:// address."; }
        }
        name.TextChanged += (_, _) => Validate(); url.TextChanged += (_, _) => Validate(); Validate(); dialog.Loaded += (_, _) => name.Focus(); dialog.ShowDialog();
    }
    void ToggleBookmark()
    {
        if (Selected is null || Selected.Url.Length == 0) return;
        if (App.Preferences.Bookmarks.RemoveAll(b => b.Url == Selected.Url) == 0) { AddBookmark(); return; }
        App.SavePreferences(); RefreshTheme(); UpdateChrome();
    }
    void ShowBookmarks()
    {
        var menu = new ContextMenu();
        foreach (var bookmark in App.Preferences.Bookmarks.ToArray())
        {
            var item = new MenuItem { Header = bookmark.Name };
            if (bookmark.Icon is { } icon) item.Icon = new Image { Source = icon, Width = 16, Height = 16 };
            item.Click += (_, _) => NavigateInput(bookmark.Url); menu.Items.Add(item);
        }
        var add = new MenuItem { Header = "Add Bookmark…" }; add.Click += (_, _) => AddBookmark(); menu.Items.Add(add); menu.IsOpen = true;
    }
    void More()
    {
        var menu = new ContextMenu();
        void Item(string title, Action action, string shortcut = "")
        {
            var item = new MenuItem { Header = title, InputGestureText = shortcut };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
        Item("New window", () => new MainWindow().Show(), "Ctrl+N");
        Item("Start Page", () => NewTab(), "Alt+Home");
        Item("Find on page", ShowFind, "Ctrl+F");
        Item("Agent Tasks", ShowTasks, "Ctrl+Shift+J");
        Item("Site notifications", () => SiteNotifications.Manage(this));
        Item("Settings", Settings, "Ctrl+,");
        Item(updateVersion == null ? "Updates" : "Update to " + updateVersion, OpenUpdates);
        Item("About vsFluid", About);
        menu.IsOpen = true;
    }
    void About()
    {
        var dialog = Surfaces.Dialog(this, "vsFluid", "A small browser. Room for big ideas.", 430, out var panel);
        panel.Children.Insert(0, new FluidMark { Width = 52, Height = 52, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) });
        panel.Children.Add(Ui.Text("Windows preview · " + Updates.DisplayVersion, 13, true));
        var note = Surfaces.Muted("Explore the offline Studio demo or connect a private MCP client. Live voice, Nearby Projects and model-powered teams are not available in this preview."); note.Margin = new Thickness(0, 12, 0, 0); panel.Children.Add(note);
        Surfaces.Actions(panel).Children.Add(Surfaces.Cancel(dialog, "Done")); dialog.ShowDialog();
    }
    void Settings() => ShowSettings(0);
    void OpenUpdates() => ShowSettings(2);
    void ShowSettings(int initial)
    {
        var dialog = Surfaces.Dialog(this, "Settings", "Personalize vsFluid and manage your Windows version.", 660, out var panel);
        dialog.Title = "vsFluid Settings";
        var navigation = new UniformGrid { Columns = 4, Margin = new Thickness(0,0,0,20) };
        panel.Children.Add(navigation);
        var stack = new StackPanel();
        var activity = new StackPanel();
        var updates = new UpdatePanel(dialog);
        var history = new StackPanel();
        var historyOptions = new StackPanel();
        var enableHistory = new CheckBox { Content = "Use personal history for address suggestions", IsChecked = App.Preferences.AddressHistory };
        enableHistory.SetResourceReference(Control.ForegroundProperty, "Ink");
        historyOptions.Children.Add(enableHistory);
        var privacy = Surfaces.Muted("Match frequently and recently visited pages as you type. Up to 500 addresses stay on this device. Agent tabs are excluded.");
        privacy.Margin = new Thickness(0,10,0,0);
        historyOptions.Children.Add(privacy);
        history.Children.Add(Surfaces.Card(historyOptions));
        var clearPanel = new StackPanel();
        clearPanel.Children.Add(Ui.Text("Clear suggestions",16,true));
        var detail = Surfaces.Muted("Remove saved suggestions and recently closed tabs from vsFluid. This keeps your WebView2 browsing data, bookmarks and cookies.");
        detail.Margin = new Thickness(0,6,0,14);
        clearPanel.Children.Add(detail);
        void ResetWindows()
        {
            foreach (var window in Application.Current.Windows.OfType<MainWindow>())
            {
                window.Completion.Close();
                window.closed.Clear();
            }
        }
        var clear = Ui.Button("Clear saved suggestions", async () =>
        {
            if (!Surfaces.Confirm(dialog, "Clear saved suggestions?", "This removes address suggestions and recently closed tabs in all windows.", "Clear")) return;
            ResetWindows();
            try { await App.History.Clear(); detail.Text = "Saved suggestions and recently closed tabs cleared."; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { detail.Text = "Could not clear suggestions from disk. Check folder access and retry."; }
        });
        clear.HorizontalAlignment = HorizontalAlignment.Left;
        clear.SetResourceReference(Control.BorderBrushProperty,"Line");
        clearPanel.Children.Add(clear);
        var clearCard = Surfaces.Card(clearPanel);
        clearCard.Margin = new Thickness(0,14,0,0);
        history.Children.Add(clearCard);
        StackPanel[] pages = [stack, activity, updates, history];
        var content = new Grid { MinHeight = 365 };
        foreach (var page in pages) content.Children.Add(page);
        panel.Children.Add(content);
        void SelectPage(int selected)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Visibility = i == selected ? Visibility.Visible : Visibility.Collapsed;
                var button = (Button)navigation.Children[i];
                button.FontWeight = i == selected ? FontWeights.SemiBold : FontWeights.Normal;
                if (i == selected) button.SetResourceReference(Control.BackgroundProperty, "Selected");
                else button.Background = Brushes.Transparent;
            }
        }
        foreach (string title in new[] { "General", "Notifications", "Updates", "History" })
        {
            int index = navigation.Children.Count;
            var button = Ui.Button(title, () => SelectPage(index));
            button.Height = 38;
            navigation.Children.Add(button);
        }
        SelectPage(initial);
        string selectedAppearance = App.Preferences.Appearance, selectedEngine = App.Preferences.Search;
        stack.Children.Add(Ui.Text("APPEARANCE", 11, true));
        var themes = new UniformGrid { Columns = 3, Margin = new Thickness(0, 10, 0, 22) };
        foreach (var theme in new[] { "System", "Light", "Dark" })
        {
            var choice = new RadioButton { Content = theme, GroupName = "Appearance", IsChecked = theme == selectedAppearance, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 8) };
            choice.Checked += (_, _) => selectedAppearance = theme;
            var tile = Surfaces.Card(choice, new Thickness(8)); tile.Margin = new Thickness(0, 0, 8, 0); themes.Children.Add(tile);
        }
        stack.Children.Add(themes);
        stack.Children.Add(Ui.Text("SEARCH ENGINE", 11, true));
        var engines = new StackPanel();
        foreach (var engine in AddressRouter.Engines.Keys)
        {
            var choice = new RadioButton { Content = engine, GroupName = "SearchEngine", IsChecked = engine == selectedEngine, Margin = new Thickness(0, 2, 0, 2) };
            choice.Checked += (_, _) => selectedEngine = engine; engines.Children.Add(choice);
        }
        var engineCard = Surfaces.Card(engines); engineCard.Margin = new Thickness(0, 10, 0, 0); stack.Children.Add(engineCard);
        var hint = Surfaces.Muted("Used by both the address bar and Start Page search.", 12); hint.Margin = new Thickness(0, 12, 0, 0); stack.Children.Add(hint);
        var attention = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        attention.Children.Add(Ui.Text("TAB ACTIVITY", 11, true));
        CheckBox Option(string label, bool value)
        {
            var option = new CheckBox { Content = label, IsChecked = value, Margin = new Thickness(0, 7, 0, 0) };
            option.SetResourceReference(Control.ForegroundProperty, "Ink");
            attention.Children.Add(option);
            return option;
        }
        var badges = Option("Show unread badges and the activity bell", App.Preferences.TabBadges);
        var overlay = Option("Show the total on the Windows taskbar", App.Preferences.TaskbarTotal);
        var alerts = Option("Silent alerts for background sites · once per site every 30s", App.Preferences.SmartAlerts);
        badges.Checked += (_, _) => overlay.IsEnabled = alerts.IsEnabled = true;
        badges.Unchecked += (_, _) => overlay.IsEnabled = alerts.IsEnabled = false;
        overlay.IsEnabled = alerts.IsEnabled = badges.IsChecked == true;
        activity.Children.Add(Surfaces.Card(attention));
        var site = new StackPanel();
        site.Children.Add(Ui.Text("Website permissions", 16, true));
        site.Children.Add(Surfaces.Muted("Review which websites can show Windows notifications."));
        var manage = Ui.Button("Manage sites  →", () => SiteNotifications.Manage(dialog));
        manage.HorizontalAlignment = HorizontalAlignment.Left;
        manage.Margin = new Thickness(0,12,0,0);
        site.Children.Add(manage);
        var permissionsCard = Surfaces.Card(site);
        permissionsCard.Margin = new Thickness(0,14,0,0);
        activity.Children.Add(permissionsCard);
        var actions = Surfaces.Actions(panel);
        actions.Children.Add(Surfaces.Cancel(dialog));
        var save = Surfaces.Primary("Save preferences", () =>
        {
            updates.Save();
            App.Preferences.AddressHistory = enableHistory.IsChecked == true;
            if (!App.Preferences.AddressHistory) ResetWindows();
            else _ = App.History.Load();
            App.Preferences.TabBadges = badges.IsChecked == true;
            App.Preferences.TaskbarTotal = overlay.IsChecked == true;
            App.Preferences.SmartAlerts = alerts.IsChecked == true;
            Attention.Refresh();
            App.Preferences.Appearance = selectedAppearance; App.Preferences.Search = selectedEngine; App.SavePreferences(); Ui.Theme(selectedAppearance == "Dark" || (selectedAppearance == "System" && Ui.SystemDark())); dialog.Close(); }); save.IsDefault = true; actions.Children.Add(save); dialog.ShowDialog();
    }
    void SearchTabs()
    {
        var dialog = Surfaces.Dialog(this, "Find a tab", "Search by page title or website address.", 460, out var stack); dialog.Title = "Search tabs";
        var filter = new TextBox { Margin = new Thickness(0, 0, 0, 12) }; System.Windows.Automation.AutomationProperties.SetName(filter, "Search open tabs"); stack.Children.Add(filter);
        var list = new ListBox { Height = 240, ItemsSource = Tabs.ToList(), SelectedIndex = 0 };
        var template = new DataTemplate(); var row = new FrameworkElementFactory(typeof(StackPanel));
        var title = new FrameworkElementFactory(typeof(TextBlock)); title.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Title")); title.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold); title.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis); row.AppendChild(title);
        var url = new FrameworkElementFactory(typeof(TextBlock)); url.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Url")); url.SetResourceReference(TextBlock.ForegroundProperty, "Muted"); url.SetValue(TextBlock.FontSizeProperty, 11.0); url.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis); row.AppendChild(url); var line = new FrameworkElementFactory(typeof(DockPanel));
        var icon = new FrameworkElementFactory(typeof(Image));
        icon.SetBinding(Image.SourceProperty, new System.Windows.Data.Binding(nameof(BrowserTab.Favicon)));
        icon.SetValue(WidthProperty, 16d);
        icon.SetValue(HeightProperty, 16d);
        icon.SetValue(MarginProperty, new Thickness(0, 0, 8, 0));
        line.AppendChild(icon);
        line.AppendChild(row);
        template.VisualTree = line; list.ItemTemplate = template;
        stack.Children.Add(list); var count = Surfaces.Muted("↑ ↓ to browse · Enter to switch", 12); count.Margin = new Thickness(0, 12, 0, 0); stack.Children.Add(count);
        filter.TextChanged += (_, _) => { var matches = Tabs.Where(t => (t.Title + " " + t.Url).Contains(filter.Text, StringComparison.OrdinalIgnoreCase)).ToList(); list.ItemsSource = matches; list.SelectedIndex = matches.Count > 0 ? 0 : -1; count.Text = matches.Count == 0 ? "No matching tabs. Try another title or address." : "↑ ↓ to browse · Enter to switch"; };
        void Pick() { if (list.SelectedItem is BrowserTab tab) { Select(tab); dialog.Close(); } }
        list.MouseDoubleClick += (_, _) => Pick();
        dialog.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter) { Pick(); e.Handled = true; } else if (e.Key == Key.Down && filter.IsKeyboardFocused) { list.Focus(); e.Handled = true; } };
        var actions = Surfaces.Actions(stack); actions.Children.Add(Surfaces.Cancel(dialog, "Close")); dialog.Loaded += (_, _) => filter.Focus(); dialog.ShowDialog();
    }
    void ShowFind() { findBar.Visibility = Visibility.Visible; find.Focus(); }
    async void Find(bool backwards)
    {
        if (Selected?.Web?.CoreWebView2 is not { } core || string.IsNullOrEmpty(find.Text)) return;
        try { var result = await core.ExecuteScriptAsync($"window.find({JsonSerializer.Serialize(find.Text)},false,{(backwards ? "true" : "false")},true)"); SetStatus(result == "true" ? "" : "No match"); }
        catch (Exception ex) { SetStatus(ex.Message); }
    }
    bool SwitchTab(Key key, ModifierKeys modifiers)
    {
        if (Selected == null || (modifiers != ModifierKeys.Control &&
            modifiers != (ModifierKeys.Control | ModifierKeys.Shift))) return false;
        int index = Tabs.IndexOf(Selected);
        if (key == Key.Tab)
            index = (index + (modifiers.HasFlag(ModifierKeys.Shift) ? Tabs.Count - 1 : 1)) % Tabs.Count;
        else if (modifiers == ModifierKeys.Control && key is Key.PageDown or Key.PageUp)
            index = (index + (key == Key.PageUp ? Tabs.Count - 1 : 1)) % Tabs.Count;
        else if (modifiers == ModifierKeys.Control && key >= Key.D1 && key <= Key.D9)
            index = key == Key.D9 ? Tabs.Count - 1 : key - Key.D1;
        else return false;
        if (index < Tabs.Count) Select(Tabs[index]);
        return true;
    }

    void Keys(object sender, KeyEventArgs e)
    {
        bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control), shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift), alt = Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);
        if (SwitchTab(e.Key, Keyboard.Modifiers)) { e.Handled = true; return; }
        if (ctrl && e.Key == Key.OemComma) Settings();
        else if (ctrl && e.Key == Key.L) { address.Focus(); address.SelectAll(); }
        else if (ctrl && e.Key == Key.T && shift) { if (closed.TryPop(out var url)) { NewTab(focusAddress: false); NavigateInput(url); } }
        else if (ctrl && e.Key == Key.T) NewTab();
        else if (ctrl && e.Key == Key.N) new MainWindow().Show();
        else if (ctrl && e.Key == Key.W && Selected is not null) { if (shift) Close(); else CloseTab(Selected); }
        else if (ctrl && e.Key == Key.R) Reload();
        else if (ctrl && e.Key == Key.F) ShowFind();
        else if (ctrl && e.Key == Key.D) ToggleBookmark();
        else if (ctrl && shift && e.Key == Key.A) ToggleAgents();
        else if (ctrl && shift && e.Key == Key.J) ShowTasks();

        else if (alt && e.SystemKey == Key.Left && back.IsEnabled) Selected?.Web?.GoBack();
        else if (alt && e.SystemKey == Key.Right && forward.IsEnabled) Selected?.Web?.GoForward();
        else if (alt && e.SystemKey == Key.Home) NewTab();
        else if (e.Key == Key.Escape) { findBar.Visibility = Visibility.Collapsed; if (Selected?.Loading == true) Selected.Web?.Stop(); }
        else return;
        e.Handled = true;
    }
}
























