using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Reflection;
using VsFluid;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class FrameChecks
{
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

    public static async Task Run(MainWindow w, Action<string> report)
    {
        var handle = new WindowInteropHelper(w).Handle;
        int Hit(double x, double y)
        {
            Point p = w.PointToScreen(new Point(x, y));
            int packed = ((int)Math.Round(p.X) & 0xffff) | ((int)Math.Round(p.Y) << 16);
            return (int)SendMessage(handle, 0x84, IntPtr.Zero, (IntPtr)packed);
        }
        int failures = 0;
        void Verify(bool ok, string description)
        {
            report((ok ? "PASS " : "FAIL ") + description);
            if (!ok) failures++;
        }
        foreach (var width in new[] { 1180, 780 })
        {
            w.Width = width;
            await Task.Delay(100);
            double r = w.ActualWidth - 2, b = w.ActualHeight - 2;
            foreach (var (x,y,expected) in new[] {
                (2d,2d,13), (r,2d,14), (2d,b,16), (r,b,17),
                (2d,b/2,10), (r,b/2,11), (r/2,2d,12), (r/2,b,15),
                (60d,2d,12), (r-25,2d,12), (r,20d,11), (r-20,20d,1), (60d,20d,1) })
            {
                int actual = Hit(x,y);
                Verify(actual == expected, $"{width} at {x},{y} expected {expected} got {actual}");
            }
        }
        var strip = (StackPanel)typeof(MainWindow).GetField("strip", BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(w)!;
        var first = strip.Children[0];
        for (int i=0;i<10;i++) w.NewTab();
        int blankFrames = 0;
        var bitmap = new RenderTargetBitmap(1180, 780, 96, 96, PixelFormats.Pbgra32);
        var sample = new byte[4];
        for (int i=0;i<40;i++)
        {
            w.Width = 780 + i*8;
            w.Select(w.Tabs[i%w.Tabs.Count]);
            w.UpdateChrome();
            w.UpdateLayout();
            await Task.Delay(16);
            bitmap.Clear();
            bitmap.Render((Visual)w.Content);
            bitmap.CopyPixels(new Int32Rect(50, 150, 1, 1), sample, 4, 0);
            if (sample[3] < 255 || sample[2] > 100 || sample[0] <= sample[2]) blankFrames++;
        }
        Verify(blankFrames == 0, $"Dark start page background present in {40-blankFrames}/40 sampled layouts");
        Verify(strip.Children.Count == w.Tabs.Count && strip.Children[0] == first, "Tab visuals retained during switches and resize");
        w.Select(w.Tabs[0]);
        await Task.Delay(100);
        Verify(first.IsVisible && w.Tabs.Count(t=>t.Surface.IsVisible)==1, "Exactly one visible page and original tab remains attached");
        if(failures>0) throw new Exception($"{failures} frame checks failed");
    }
}

