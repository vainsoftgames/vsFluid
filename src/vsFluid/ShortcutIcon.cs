using System.Windows;
using System.Windows.Media;

namespace VsFluid;

// Resolution-independent shortcut artwork; no network favicon requests on the Start Page.
public sealed class ShortcutIcon(string kind) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(ActualWidth / 32, ActualHeight / 32));
        var cyan = Ui.Brush("#06B5E9"); var ink = Ui.Brush("#24292F");
        if (kind == "Playground")
        {
            var pen = new Pen(cyan, 2) { DashStyle = DashStyles.Dot };
            dc.DrawLine(pen, new Point(6, 7), new Point(26, 7));
            dc.DrawLine(pen, new Point(6, 7), new Point(16, 25));
            dc.DrawLine(pen, new Point(26, 7), new Point(16, 25));
            foreach (var p in new[] { new Point(6, 7), new Point(26, 7), new Point(16, 25) }) dc.DrawEllipse(Ui.Brush("#E9F2F6"), new Pen(cyan, 2.8), p, 3.5, 3.5);
        }
        else if (kind == "GitHub")
        {
            dc.DrawEllipse(ink, null, new Point(16, 16), 15, 15);
            var cat = Geometry.Parse("M8 11 C7 8 8 5 9 5 L13 8 Q16 7 19 8 L23 5 Q25 8 24 12 C28 21 23 24 19 24 L20 31 L12 31 L12 26 C6 28 5 22 3 22 Q4 19 8 24 L12 24 C7 22 5 18 8 11 Z");
            dc.DrawGeometry(Ui.Brush("#EEF3F6"), null, cat);
        }
        else if (kind == "People")
        {
            dc.DrawEllipse(Brushes.White, null, new Point(19, 10), 4.5, 4.5);
            dc.DrawEllipse(Brushes.White, null, new Point(8, 12), 3.5, 3.5);
            dc.DrawGeometry(Brushes.White, null, Geometry.Parse("M10 27 Q9 18 19 17 Q29 18 29 27 Z M2 25 Q1 18 9 18 L11 18 Q7 22 8 25 Z"));
        }
        else if (kind == "Add")
        {
            var pen = new Pen(Ui.Brush("#58758C"), 2.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawLine(pen, new Point(16, 7), new Point(16, 25)); dc.DrawLine(pen, new Point(7, 16), new Point(25, 16));
        }
        else if (kind == "Search")
        {
            var pen = new Pen(Ui.Brush(App.Dark ? "#AAB9C7" : "#748493"), 2.4);
            dc.DrawEllipse(null, pen, new Point(13, 13), 8, 8); dc.DrawLine(pen, new Point(19, 19), new Point(27, 27));
        }
        dc.Pop();
    }
}
