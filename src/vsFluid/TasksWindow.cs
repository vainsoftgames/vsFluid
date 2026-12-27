using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using VsFluid.Core;

namespace VsFluid;

public sealed class TasksWindow : Window
{
    ReviewSet reviews = new();
    readonly StackPanel people = new();
    readonly Grid preview = new();
    readonly TextBlock state = Ui.Text("Offline demo · no API calls", 12);
    readonly CheckBox auto = new() { Content = "Automatically accept demo proposals", IsChecked = true };
    bool started;
    readonly Button copy, save;
    public TasksWindow()
    {
        Icon = App.WindowIcon();
        Title = "Agent Tasks — vsFluid"; Width = 1180; Height = 744; MinWidth = 805; MinHeight = 535;
        SetResourceReference(BackgroundProperty, "Nav"); SetResourceReference(ForegroundProperty, "Ink");
        var root = new DockPanel { Margin = new Thickness(28) }; Content = root;
        var heading = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 24) };
        heading.Children.Add(new FluidMark { Width = 28, Height = 28, Margin = new Thickness(0, 0, 10, 0) }); heading.Children.Add(Ui.Text("Agent Tasks", 20, true)); DockPanel.SetDock(heading, Dock.Top); root.Children.Add(heading);
        var footer = new DockPanel { Margin = new Thickness(0, 18, 0, 0) }; DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var exports = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(exports, Dock.Right); footer.Children.Add(exports);
        copy = Ui.Button("Copy HTML", () => Export(false)); save = Surfaces.Primary("Save HTML…", () => Export(true)); exports.Children.Add(copy); exports.Children.Add(save);
        exports.Children.Add(Ui.Button("Clear", () => { if (!started || Surfaces.Confirm(this, "Clear this demo?", "Copy or save any accepted work you want to keep. This resets all five contributions.", "Clear demo")) { reviews = new(); started = false; Render(); } })); footer.Children.Add(state);
        var columns = new Grid(); columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(360) }); columns.ColumnDefinitions.Add(new ColumnDefinition()); root.Children.Add(columns);
        var left = new StackPanel { Margin = new Thickness(0, 0, 32, 0) }; columns.Children.Add(new ScrollViewer { Content = left, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        left.Children.Add(Ui.Text("New AI task", 35, true));
        var intro = Ui.Text("Try the Alpine light demo. Five local designers contribute a landscape, then you decide what stays.", 14); intro.Margin = new Thickness(0, 12, 0, 18); left.Children.Add(intro);
        auto.SetResourceReference(ForegroundProperty, "Ink"); auto.Margin = new Thickness(0, 0, 0, 12); left.Children.Add(auto);
        left.Children.Add(Surfaces.Primary("Try the Studio demo  →", () => { if (started && !Surfaces.Confirm(this, "Start a fresh demo?", "Your current contributions will be replaced. Save anything you want to keep first.", "Start fresh")) return; reviews = new(); started = true; if (auto.IsChecked == true) foreach (var name in ReviewSet.Names) reviews.Decide(name, true); Render(); }));
        left.Children.Add(people);
        var note = Ui.Text("This Windows preview uses deterministic local proposals. Connecting real model providers and the other workspace modes is planned.", 12); note.Margin = new Thickness(0, 14, 0, 0); left.Children.Add(note);
        var card = new Border { CornerRadius = new CornerRadius(24), ClipToBounds = true, Child = preview, Background = Ui.Brush("#F1D0B7") }; Grid.SetColumn(card, 1); columns.Children.Add(card);
        Render();
    }
    void Render()
    {
        copy.IsEnabled = save.IsEnabled = started && reviews.Complete;
        people.Children.Clear();
        if (started)
        {
            string[] roles = ["Sky, palette & sunlight", "Three mountain ranges", "Cable & gondola", "Pine foreground", "Typography & interaction"];
            for (int i = 0; i < ReviewSet.Names.Length; i++)
            {
                var name = ReviewSet.Names[i];
                var row = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
                row.Children.Add(Ui.Text(name + "  ·  " + roles[i], 13, true));
                if (reviews.States[name] == "Pending")
                {
                    var buttons = new StackPanel { Orientation = Orientation.Horizontal };
                    buttons.Children.Add(Surfaces.Primary("Accept", () => { reviews.Decide(name, true); Render(); })); buttons.Children.Add(Ui.Button("Deny", () => { reviews.Decide(name, false); Render(); })); row.Children.Add(buttons);
                }
                else { var decision = Ui.Text(reviews.States[name] == "Accepted" ? "✓ Accepted" : "— Not included", 12); decision.Foreground = reviews.Accepted(name) ? Ui.Brush(App.Dark ? "#62CFAE" : "#167253") : Ui.Brush(App.Dark ? "#AFBFCD" : "#536A80"); decision.Margin = new Thickness(0, 6, 0, 0); row.Children.Add(decision); }
                var contribution = Surfaces.Card(row, new Thickness(12)); contribution.Margin = new Thickness(0, 8, 0, 0); people.Children.Add(contribution);
            }
        }
        var display = started ? reviews : new ReviewSet();
        if (!started) foreach (var name in ReviewSet.Names) display.Decide(name, true);
        preview.Children.Clear(); preview.Children.Add(new AlpineArt(display));
        var overlay = new StackPanel { Margin = new Thickness(34), VerticalAlignment = VerticalAlignment.Center, MaxWidth = 380, HorizontalAlignment = HorizontalAlignment.Left };
        if (display.Accepted("Sol"))
        {
            var shade = new LinearGradientBrush(Color.FromArgb(110, 15, 39, 55), Color.FromArgb(0, 15, 39, 55), 0); preview.Children.Add(new Border { Background = shade, CornerRadius = new CornerRadius(24), IsHitTestVisible = false });
            var badge = Ui.Text(started ? "YOUR ACCEPTED DESIGN" : "OFFLINE DEMO", 11, true); badge.Foreground = Brushes.White; overlay.Children.Add(badge);
            var title = Ui.Text("Alpine\nlight.", 58, true); title.Foreground = Brushes.White; title.Margin = new Thickness(0, 20, 0, 10); overlay.Children.Add(title);
            var copy = Ui.Text("A little higher.\nA little closer to yourself.", 17); copy.Foreground = Brushes.White; overlay.Children.Add(copy);
            var adventure = Ui.Button("Find your next adventure  ↗", () => state.Text = "Sunrise ridge · 4.2 km · A fresh perspective awaits."); adventure.Background = Ui.Brush("#90F6DD"); adventure.Foreground = Ui.Brush("#092E36"); adventure.Margin = new Thickness(0, 24, 0, 0); overlay.Children.Add(adventure);
        }
        else { var text = Ui.Text("Your canvas is ready", 24, true); text.Foreground = Ui.Brush("#294C60"); overlay.Children.Add(text); var hint = Ui.Text("Accept a contribution to bring this landscape to life.", 14); hint.Foreground = Ui.Brush("#50616D"); hint.Margin = new Thickness(0, 12, 0, 0); overlay.Children.Add(hint); }
        preview.Children.Add(overlay);
        void FitPreview() { overlay.Margin = new Thickness(preview.ActualHeight < 400 ? 22 : 34); foreach (var heading in overlay.Children.OfType<TextBlock>().Where(t => t.Text == "Alpine\\nlight.".Replace("\\n", "\n"))) heading.FontSize = preview.ActualHeight < 400 ? 42 : 58; }
        overlay.Loaded += (_, _) => FitPreview(); overlay.SizeChanged += (_, _) => FitPreview();
        state.Text = !started ? "No key required · entirely offline" : reviews.Complete ? "Review finished · export contains accepted groups only" : $"{reviews.States.Values.Count(s => s == "Pending")} proposals waiting for review";
    }
    void Export(bool save)
    {
        if (!started || !reviews.Complete) { state.Text = "Start the demo and review every proposal before exporting."; return; }
        var html = DemoDocuments.Alpine(reviews);
        if (!save) { Clipboard.SetText(html); state.Text = "Accepted HTML copied."; return; }
        var dialog = new SaveFileDialog { FileName = "Alpine-light.html", Filter = "HTML document|*.html" };
        if (dialog.ShowDialog(this) == true)
        {
            try { File.WriteAllText(dialog.FileName, html); state.Text = "HTML saved."; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { state.Text = "Save failed: " + ex.Message; }
        }
    }
}

public sealed class AlpineArt(ReviewSet reviews) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize), 24, 24));
        dc.PushTransform(new ScaleTransform(ActualWidth / 1000, ActualHeight / 700));
        if (reviews.Accepted("Rae"))
        {
            dc.DrawRectangle(new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#E6B2A8"), (Color)ColorConverter.ConvertFromString("#F9D7B1"), 90), null, new Rect(0, 0, 1000, 700));
            dc.DrawEllipse(Ui.Brush("#FFF0C7"), null, new Point(740, 170), 76, 76);
        }
        if (reviews.Accepted("Ivo"))
        {
            dc.DrawGeometry(Ui.Brush("#B57C98"), null, Geometry.Parse("M0 440L170 180 350 390 580 160 820 390 1000 230V700H0Z"));
            dc.DrawGeometry(Ui.Brush("#655D86"), null, Geometry.Parse("M0 530L280 280 480 490 720 300 1000 510V700H0Z"));
            dc.DrawGeometry(Ui.Brush("#294C60"), null, Geometry.Parse("M0 600L180 460 470 600 700 470 1000 560V700H0Z"));
        }
        if (reviews.Accepted("Mira"))
        {
            dc.DrawGeometry(null, new Pen(Ui.Brush("#223B48"), 3), Geometry.Parse("M0 130L1000 360M0 138L1000 368M640 280V320"));
            dc.DrawRoundedRectangle(Ui.Brush("#DD574D"), null, new Rect(605, 320, 74, 65), 12, 12);
            dc.DrawRoundedRectangle(Ui.Brush("#FFF3DA"), null, new Rect(614, 328, 56, 25), 5, 5);
        }
        if (reviews.Accepted("Kit")) dc.DrawGeometry(Ui.Brush("#0B303B"), null, Geometry.Parse("M0 700V500L35 430 70 500H50L90 560H70L120 640H90V700M860 700V530L900 450 940 530H920L960 600H940L990 680H960V700Z"));
        dc.Pop(); dc.Pop();
    }
}





