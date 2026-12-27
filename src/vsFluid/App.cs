using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using VsFluid.Core;

namespace VsFluid;

public sealed record Bookmark(string Name, string Url)
{
    string? thumbnail;
    System.Windows.Media.Imaging.BitmapSource? decoded;
    public string? Thumbnail
    {
        get => thumbnail;
        set { thumbnail = value is { Length: <= 21848 } ? value : null; decoded = null; }
    }
    [System.Text.Json.Serialization.JsonIgnore]
    public System.Windows.Media.Imaging.BitmapSource? Icon
    {
        get
        {
            if (thumbnail == null) return null;
            try { decoded ??= SiteIcons.Decode(Convert.FromBase64String(thumbnail)); }
            catch (Exception e) when (e is FormatException or IOException or NotSupportedException or ArgumentException or System.Runtime.InteropServices.COMException) { thumbnail = null; }
            return decoded;
        }
    }
}
public sealed class Preferences
{
    public bool AddressHistory { get; set; } = true;
    public bool CheckUpdates { get; set; }
    public string UpdateFeed { get; set; } = "";
    public bool TabBadges { get; set; } = true;
    public bool TaskbarTotal { get; set; } = true;
    public bool SmartAlerts { get; set; }
    public string Appearance { get; set; } = "Dark";
    public string Search { get; set; } = "DuckDuckGo";
    public List<Bookmark> Bookmarks { get; set; } = [new("GitHub", "https://github.com/"), new("Wikipedia", "https://wikipedia.org/"), new("Hacker News", "https://news.ycombinator.com/")];
}
public sealed class App : Application
{
    public static bool Dark { get; set; }
    public static readonly string DataPath = Environment.GetEnvironmentVariable("VSFLUID_DATA_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "vsFluid");
    internal static AddressHistory History { get; } = new(DataPath);
    public static Preferences Preferences { get; private set; } = new();
    public static AgentServer Server { get; private set; } = null!;
    [STAThread]
    public static void Main()
    {
        var app = new App { ShutdownMode = ShutdownMode.OnLastWindowClose };
        try { Initialize(); }
        catch (Exception error)
        {
            MessageBox.Show("vsFluid could not start.\n\n" + error.Message + "\n\nKeep the executable and its companion files together in the same folder.", "vsFluid startup error", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        app.Exit += (_, _) => { Server.Dispose(); History.Flush(); };
        try
        {
            var window = new MainWindow();
            window.ContentRendered += (_, _) => _ = Updates.CheckAtLaunch(window);
            app.Run(window);
        }
        catch (Exception error)
        {
            try { Directory.CreateDirectory(DataPath); File.WriteAllText(Path.Combine(DataPath, "startup-error.log"), error.ToString()); } catch (Exception) { }
            MessageBox.Show("vsFluid could not open its window.\n\n" + error.Message, "vsFluid startup error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
    public static void Initialize()
    {
        try
        {
            Directory.CreateDirectory(DataPath);
            var file = Path.Combine(DataPath, "preferences.json");
            if (File.Exists(file)) Preferences = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(file)) ?? new();
            if (string.IsNullOrEmpty(Preferences.Search) || !AddressRouter.Engines.ContainsKey(Preferences.Search)) Preferences.Search = "DuckDuckGo";
            Preferences.Bookmarks ??= [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { Preferences = new(); }
        Ui.Styles(); Ui.Theme(Preferences.Appearance == "Dark" || (Preferences.Appearance == "System" && Ui.SystemDark()));
        Server = new AgentServer();
        if (Preferences.AddressHistory) _ = History.Load();
    }
    static System.Windows.Media.Imaging.BitmapFrame? cachedIcon;
    public static System.Windows.Media.Imaging.BitmapFrame WindowIcon() => cachedIcon ??= LoadIcon();
    static System.Windows.Media.Imaging.BitmapFrame LoadIcon()
    {
        using var stream = typeof(App).Assembly.GetManifestResourceStream("vsFluid.ico") ?? throw new InvalidOperationException("The embedded application icon is missing.");
        var decoder = System.Windows.Media.Imaging.BitmapDecoder.Create(stream, System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        return decoder.Frames.OrderByDescending(frame => frame.PixelWidth).First();
    }
    public static void SavePreferences()
    {
        try
        {
            Directory.CreateDirectory(DataPath);
            var path = Path.Combine(DataPath, "preferences.json");
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(Preferences));
            File.Move(path + ".tmp", path, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { MessageBox.Show("Could not save preferences: " + e.Message, "vsFluid"); }
    }
}

public sealed class StartPage : Grid
{
    readonly Ocean ocean = new();
    readonly StackPanel center = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly WrapPanel shortcuts = new() { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 33, 0, 0) };
    readonly MainWindow owner;
    bool compact;
    bool dark = App.Dark;
    readonly List<Bookmark> displayed = new(4);
    readonly TranslateTransform shift = new();
    readonly ScaleTransform scale = new();
    public TextBox Search { get; } = new() { FontSize = 16, BorderThickness = new Thickness(0), Background = Brushes.Transparent, VerticalContentAlignment = VerticalAlignment.Center };
    public StartPage(MainWindow owner)
    {
        this.owner = owner;
        Children.Add(ocean); Children.Add(center);
        var brand = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 29) };
        brand.Children.Add(new FluidMark { Width = 61, Height = 61, Margin = new Thickness(0, 0, 10, 0) });
        brand.Children.Add(Ui.Text("vsFluid", 52, true)); center.Children.Add(brand);
        var field = new Border { Height = 58, CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), Padding = new Thickness(20, 0, 14, 0) };
        field.SetResourceReference(Border.BackgroundProperty, "Card"); field.SetResourceReference(Border.BorderBrushProperty, "Line");
        field.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Color.FromRgb(0, 85, 158), Opacity = .10, BlurRadius = 19, ShadowDepth = 8, Direction = 270 };
        var row = new DockPanel(); row.Children.Add(new ShortcutIcon("Search") { Width = 21, Height = 21, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) });
        var go = Ui.Button("↵", () => owner.Completion.Submit(Search), "Search or navigate"); go.Focusable = false; go.Width = 31; go.Height = 29; go.Padding = new Thickness(3); go.FontSize = 20; go.IsEnabled = false;
        DockPanel.SetDock(go, Dock.Right); row.Children.Add(go);
        var input = new Grid(); var hint = Ui.Text("Search or enter a website", 16); hint.Margin = new Thickness(12, 0, 0, 0); hint.Opacity = .6; hint.IsHitTestVisible = false;
        input.Children.Add(Search); input.Children.Add(hint); row.Children.Add(input); field.Child = row; center.Children.Add(field);
        Search.TextChanged += (_, _) => { hint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; go.IsEnabled = Search.Text.Trim().Length > 0; go.Content = go.IsEnabled ? "→" : "↵"; go.Background = go.IsEnabled ? Ui.Brush("#1673E8") : Brushes.Transparent; };
        owner.Completion.Attach(Search,field);
        center.Children.Add(shortcuts); Refresh();
        var tasks = Ui.Button("", owner.ShowTasks, "Agent Tasks (Ctrl+Shift+J)");
        tasks.Tag = new CornerRadius(30); tasks.Padding = new Thickness(12, 10, 17, 10);
        tasks.HorizontalAlignment = HorizontalAlignment.Center; tasks.VerticalAlignment = VerticalAlignment.Bottom; tasks.Margin = new Thickness(0, 0, 0, 25);
        tasks.SetResourceReference(Control.BackgroundProperty, "TaskCard");
        var taskRow = new StackPanel { Orientation = Orientation.Horizontal };
        taskRow.Children.Add(new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Background = new LinearGradientBrush(Color.FromRgb(10,189,201), Color.FromRgb(41,85,231), 45), Child = new ShortcutIcon("People") { Width = 27, Height = 27 } });
        var taskText = new StackPanel { Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        taskText.Children.Add(Ui.Text("Agent Tasks", 14, true));
        var subtitle = Ui.Text("Start a team or try a demo", 12); subtitle.SetResourceReference(TextBlock.ForegroundProperty, "Muted"); taskText.Children.Add(subtitle); taskRow.Children.Add(taskText);
        var key = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(7, 4, 7, 4), VerticalAlignment = VerticalAlignment.Center, Background = new SolidColorBrush(Color.FromArgb(18,128,150,170)), Child = Ui.Text("Ctrl+Shift+J", 10) };
        taskRow.Children.Add(key); var chevron = Ui.Text("›", 22); chevron.Margin = new Thickness(12,0,0,0); chevron.SetResourceReference(TextBlock.ForegroundProperty, "Muted"); taskRow.Children.Add(chevron);
        tasks.Content = taskRow; Children.Add(tasks);
        center.RenderTransform = shift;
        center.LayoutTransform = scale;
        SizeChanged += (_, e) =>
        {
            if (e.WidthChanged)
            {
                center.Width = Math.Clamp(ActualWidth - 40, 260, 576);
                if (compact != (ActualWidth < 560)) { compact = ActualWidth < 560; Refresh(); }
            }
            if (e.HeightChanged)
            {
                shift.Y = -Math.Min(ActualHeight * .081, 78);
                double factor = ActualHeight < 420 ? .82 : 1;
                if (scale.ScaleX != factor) scale.ScaleX = scale.ScaleY = factor;
            }
        };
    }
    public void Refresh()
    {
        if (dark != App.Dark) { dark = App.Dark; ocean.InvalidateVisual(); }
        var bookmarks = App.Preferences.Bookmarks;
        int count = Math.Min(bookmarks.Count, compact ? 2 : 4);
        bool same = displayed.Count == count && shortcuts.Children.Count != 0;
        for (int i = 0; same && i < count; i++) same = ReferenceEquals(displayed[i], bookmarks[i]);
        if (same) return;
        displayed.Clear();
        for (int i = 0; i < count; i++) displayed.Add(bookmarks[i]);
        shortcuts.Children.Clear();
        Tile("⌘", "Playground", owner.ShowTasks);
        foreach (var bookmark in displayed) Tile(bookmark.Name switch { "GitHub" => ">_", "Wikipedia" => "W", "Hacker News" => "Y", _ => "↗" }, bookmark.Name, () => owner.NavigateInput(bookmark.Url), bookmark);
        Tile("+", "Add", owner.AddBookmark);
    }
    public void UpdateIcon(string url, ImageSource icon)
    {
        foreach (var column in shortcuts.Children.OfType<StackPanel>())
            if (column.Tag as string == url && column.Children[0] is Button button)
                button.Content = new Image { Source = icon, Width = 32, Height = 32 };
    }
    void Tile(string symbol, string title, Action action, Bookmark? bookmark = null)
    {
        var column = new StackPanel { Width = 85, Margin = new Thickness(8, 0, 8, 0) };
        var button = Ui.Button(symbol, action, title); button.Tag = new CornerRadius(16); button.FontSize = 25; button.Width = 54; button.Height = 54; button.Background = Ui.Brush("#E9F0F4"); button.Foreground = Ui.Brush("#101010"); button.Padding = new Thickness(0);
        column.Tag = bookmark?.Url;
        if (bookmark?.Icon is { } icon) button.Content = new Image { Source = icon, Width = 32, Height = 32 };
        else if (title is "Playground" or "GitHub" or "Add") button.Content = new ShortcutIcon(title) { Width = 32, Height = 32 };
        else if (title == "Wikipedia") button.Content = new TextBlock { Text = "W", FontFamily = new FontFamily("Georgia"), FontSize = 34, Foreground = Brushes.Black };
        else if (title == "Hacker News") button.Content = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(6), Background = Ui.Brush("#FF6600"), Child = new TextBlock { Text = "Y", FontSize = 25, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        column.Children.Add(button); var label = Ui.Text(title, 12, true); label.HorizontalAlignment = HorizontalAlignment.Center; label.Margin = new Thickness(0, 9, 0, 0); column.Children.Add(label); shortcuts.Children.Add(column);
    }
}










