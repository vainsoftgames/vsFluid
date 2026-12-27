using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace VsFluid;

public static class Ui
{
    public static Brush Brush(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;
    public static Button Button(string text, Action action, string? tip = null)
    {
        var button = new Button { Content = text, Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(2), MinHeight = 28, ToolTip = tip ?? text };
        System.Windows.Automation.AutomationProperties.SetName(button, tip ?? text);
        button.Click += (_, _) => action();
        return button;
    }
    public static TextBlock Text(string text, double size = 13, bool bold = false) => new()
    { Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    public static void Theme(bool dark)
    {
        App.Dark = dark;
        var r = Application.Current.Resources;
        r["Base"] = Brush(dark ? "#1D252E" : "#E8EEF4");
        r["Nav"] = Brush(dark ? "#262F38" : "#F9FBFD");
        r["Card"] = Brush(dark ? "#203649" : "#FFFFFF");
        r["TaskCard"] = Brush(dark ? "#122C43" : "#F7FCFF");
        r["Selected"] = Brush(dark ? "#38434E" : "#FFFFFF");
        r["Ink"] = Brush(dark ? "#F1F6FC" : "#122B48");
        r["Muted"] = Brush(dark ? "#AFBFCD" : "#536A80");
        r["Line"] = Brush(dark ? "#435160" : "#D7E2EB");
        r["Accent"] = Brush("#388FF5");
        r["MenuHighlight"] = Brush(dark ? "#304C65" : "#DBECFF");
        r["MenuShortcut"] = Brush(dark ? "#D0DFEC" : "#405971");
        r["Surface"] = Brush(dark ? "#1D2C39" : "#FFFFFF");
        r["Field"] = Brush(dark ? "#14222E" : "#F0F5F9");
        foreach (var window in Application.Current.Windows.OfType<MainWindow>()) window.RefreshTheme();
    }
    public static void Styles()
    {
        var r = Application.Current.Resources;
        var button = new Style(typeof(Button));
        button.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("Ink")));
        button.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        button.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        button.Setters.Add(new Setter(FrameworkElement.TagProperty, new CornerRadius(8)));
        button.Setters.Add(new Setter(Control.CursorProperty, System.Windows.Input.Cursors.Hand));
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(FrameworkElement.TagProperty));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(content); template.VisualTree = border;
        button.Setters.Add(new Setter(Control.TemplateProperty, template));
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("Line"))); button.Triggers.Add(hover);
        var focus = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focus.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("Line"))); button.Triggers.Add(focus);
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, .4)); button.Triggers.Add(disabled);
        r[typeof(Button)] = button;
        var text = new Style(typeof(TextBlock));
        r[typeof(TextBlock)] = text;
        var box = new Style(typeof(TextBox));
        box.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("Ink")));
        box.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("Card")));
        box.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("Line")));
        box.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 5, 8, 5))); r[typeof(TextBox)] = box; Surfaces.Install();
    }
    public static bool SystemDark()
    {
        try { return (int?)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) == 0; }
        catch { return false; }
    }
}

public sealed class FluidMark : FrameworkElement
{
    static readonly DrawingGroup mark = CreateMark();
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(ActualWidth / 100, ActualHeight / 100));
        dc.DrawDrawing(mark);
        dc.Pop();
    }
    static DrawingGroup CreateMark()
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open()) DrawMark(dc);
        drawing.Freeze();
        return drawing;
    }
    static void DrawMark(DrawingContext dc)
    {
        string[] paths = ["M 3 51 C 21 9 58 -6 89 22 C 51 12 43 74 3 51 Z", "M 1 58 C 47 78 54 0 99 38 C 64 25 48 107 1 58 Z", "M 13 78 C 57 94 62 35 98 45 C 90 86 45 111 13 78 Z"];
        string[][] colors = [["#06B5F7", "#23E0C4"], ["#1665F3", "#10C5EF"], ["#343BE1", "#098EFF"]];
        for (int i = 0; i < 3; i++)
        {
            var gradient = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(colors[i][0]), (Color)ColorConverter.ConvertFromString(colors[i][1]), new Point(32, 80), new Point(67, 14)) { MappingMode = BrushMappingMode.Absolute };
            dc.DrawGeometry(gradient, null, Geometry.Parse(paths[i]));
        }

    }
}

public sealed class Ocean : FrameworkElement
{
    static readonly double[][] A = [[.61,.68,.94,.84,.74,.49,.58], [.70,.53,.79,.85,.91,.77,.68], [.75,.98,.98,.85,.72,.64,.69], [.83,.70,.93,.96,.99,.88,.78]];
    static readonly double[][] B = [[.89,.73,.97,.91,.85,.72,.93], [.92,.78,.78,.91,1.04,1.22,.78], [1.17,1.01,.94,.95,.96,1.06,.83], [1.26,.88,.95,.99,1.03,1.25,1.02]];
    static readonly string[][] Colors = [["#77C2FF","#8DCFFF","#5DEDDE"], ["#2275EF","#60D4FF","#43CFEC"], ["#105FD4","#0D9EFA","#1ED6DD"], ["#2555CF","#188DFB","#53DEFF"]];
    static LinearGradientBrush Gradient(string[] colors, Point start, Point end)
    {
        var g = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        for (int i = 0; i < colors.Length; i++) g.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(colors[i]), i / (double)(colors.Length - 1)));
        return g;
    }
    // All start pages with the same viewport share the last immutable vector drawing.
    static (Size Size, bool Dark, DrawingGroup? Art) last;
    protected override void OnRender(DrawingContext dc)
    {
        if (RenderSize.Width <= 0 || RenderSize.Height <= 0) return;
        if (last.Art == null || last.Size != RenderSize || last.Dark != App.Dark)
        {
            var art = new DrawingGroup();
            using (var context = art.Open()) DrawOcean(context, ActualWidth, ActualHeight);
            art.Freeze();
            last = (RenderSize, App.Dark, art);
        }
        dc.DrawDrawing(last.Art);
    }
    static void DrawOcean(DrawingContext dc, double w, double h)
    {
        var bounds = new Rect(0, 0, w, h); dc.PushClip(new RectangleGeometry(bounds));
        dc.DrawRectangle(Gradient(App.Dark ? ["#0D192A", "#10283A", "#104C65"] : ["#F7FBFF", "#EEFAFF", "#C4EFFF"], new Point(0, 0), new Point(.16, 1)), null, bounds);
        var glow = new RadialGradientBrush((Color)ColorConverter.ConvertFromString(App.Dark ? "#80096072" : "#80AFFBEF"), (Color)ColorConverter.ConvertFromString(App.Dark ? "#00096072" : "#00AFFBEF")) { Center = new Point(.92, .72), GradientOrigin = new Point(.92, .72), RadiusX = .55, RadiusY = .55 * w / h };
        dc.DrawRectangle(glow, null, bounds);
        int[] counts = [26, 22, 35, 18]; double[] alpha = [.42, .48, .64, .65];
        for (int layer = 0; layer < 4; layer++)
        {
            var fill = Gradient(Colors[layer], new Point(.02, 1), new Point(.96, .68)); fill.Opacity = alpha[layer] * (App.Dark ? .55 : 1);
            dc.DrawGeometry(fill, null, Curve(layer, 0, w, h, true));
            for (int i = 0; i <= counts[layer]; i++)
            {
                double t = i / (double)counts[layer];
                var stroke = new SolidColorBrush(System.Windows.Media.Colors.White) { Opacity = (i == 0 ? .79 : .42 * (1 - t) + .06) * (App.Dark ? .45 : 1) };
                dc.DrawGeometry(null, new Pen(stroke, i == 0 ? 1.35 : .67), Curve(layer, t, w, h, false));
            }
        }
        dc.Pop();
    }
    static readonly Color ColorsTransparent = System.Windows.Media.Colors.Transparent;
    static Geometry Curve(int layer, double t, double w, double h, bool closed)
    {
        Span<double> y = stackalloc double[7];
        for (int i = 0; i < y.Length; i++)
            y[i] = (A[layer][i] + (B[layer][i] - A[layer][i]) * t) * h;
        var path = new StreamGeometry();
        using (var c = path.Open())
        {
            c.BeginFigure(new Point(0, y[0]), closed, closed);
            c.BezierTo(new Point(.19*w,y[1]), new Point(.33*w,y[2]), new Point(.52*w,y[3]), true, false);
            c.BezierTo(new Point(.71*w,y[4]), new Point(.84*w,y[5]), new Point(w,y[6]), true, false);
            if (closed) { c.LineTo(new Point(w, h), true, false); c.LineTo(new Point(0, h), true, false); }
        }
        path.Freeze(); return path;
    }
}





