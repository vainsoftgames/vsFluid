using System.Buffers.Binary;
using System.IO;
using System.Windows.Media.Imaging;

namespace VsFluid;

internal static class SiteIcons
{
    // Only consume normalized PNGs from WebView2 or our own bookmark thumbnails.
    public static BitmapSource? Decode(byte[] png)
    {
        if (png.Length is < 33 or > 262144 ||
            !png.AsSpan(0, 8).SequenceEqual(new byte[] { 137,80,78,71,13,10,26,10 }) ||
            BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16)) is 0 or > 1024 ||
            BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20)) is 0 or > 1024) return null;
        using var input = new MemoryStream(png);
        var icon = new BitmapImage();
        icon.BeginInit();
        icon.CacheOption = BitmapCacheOption.OnLoad;
        icon.DecodePixelWidth = icon.DecodePixelHeight = 32;
        icon.StreamSource = input;
        icon.EndInit();
        icon.Freeze();
        return icon;
    }

    public static BitmapSource? Read(Stream stream)
    {
        using var data = new MemoryStream();
        byte[] block = new byte[4096];
        int n;
        while ((n = stream.Read(block, 0, block.Length)) > 0)
        {
            if (data.Length + n > 262144) return null;
            data.Write(block, 0, n);
        }
        return Decode(data.ToArray());
    }

    public static void SaveBookmark(string url, BitmapSource icon)
    {
        var bookmarks = App.Preferences.Bookmarks;
        var entry = bookmarks.FirstOrDefault(b => b.Url == url);
        if (entry == null) return;
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(icon));
        using var output = new MemoryStream();
        encoder.Save(output);
        if (output.Length > 16384) return;
        var encoded = Convert.ToBase64String(output.GetBuffer(), 0, (int)output.Length);
        if (entry.Thumbnail == encoded) return;
        if (entry.Thumbnail == null && bookmarks.Count(b => b.Thumbnail != null) >= 64)
            bookmarks.First(b => b.Thumbnail != null).Thumbnail = null;
        entry.Thumbnail = encoded;
        App.SavePreferences();
        foreach (var window in System.Windows.Application.Current.Windows.OfType<MainWindow>())
            foreach (var tab in window.Tabs) tab.Start?.UpdateIcon(url, icon);
    }
}
