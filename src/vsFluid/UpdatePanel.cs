using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace VsFluid;

internal sealed class UpdatePanel : StackPanel
{
    readonly string address = Updates.Feed.Trim();
    readonly CheckBox automatic = new() { Content = "Check at startup", IsChecked = App.Preferences.CheckUpdates };
    readonly TextBlock heading = Ui.Text("Software updates", 17, true);
    readonly TextBlock message = Surfaces.Muted("Check for a newer version of vsFluid.");
    readonly Button check, download;
    readonly CancellationTokenSource lifetime = new();
    WindowsRelease? release;
    string? package;

    internal UpdatePanel(Window owner)
    {
        owner.Closed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        var version = new DockPanel();
        version.Children.Add(new FluidMark { Width = 52, Height = 52, Margin = new Thickness(0,0,16,0) });
        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(Ui.Text("vsFluid " + Updates.DisplayVersion, 21, true));
        labels.Children.Add(Surfaces.Muted("Windows preview"));
        version.Children.Add(labels);
        Children.Add(version);
        var info = new StackPanel();
        info.Children.Add(heading);
        message.Margin = new Thickness(0,6,0,12);
        info.Children.Add(message);
        var actions = new WrapPanel();
        check = Surfaces.Primary("Check for updates", () => _ = Run(false));
        download = Ui.Button("Download update", () => _ = Run(true));
        download.Visibility = Visibility.Collapsed;
        actions.Children.Add(check);
        actions.Children.Add(download);
        info.Children.Add(actions);
        var card = Surfaces.Card(info);
        card.Margin = new Thickness(0,18,0,16);
        Children.Add(card);
        automatic.SetResourceReference(Control.ForegroundProperty, "Ink");
        Children.Add(automatic);
        var note = Surfaces.Muted("Downloads and installation always need your confirmation.",12);
        note.Margin = new Thickness(0,5,0,16);
        Children.Add(note);
        try
        {
            Updates.Address(address);
            if (Updates.Source(address) == "VSAS") heading.Text = "VSAS updates";
        }
        catch (InvalidDataException)
        {
            check.IsEnabled = automatic.IsEnabled = false;
            message.Text = "Update checks are unavailable for this build.";
        }
    }

    internal void Save()
    {
        if (automatic.IsEnabled) App.Preferences.CheckUpdates = automatic.IsChecked == true;
    }

    async Task Run(bool fetch)
    {
        var token = lifetime.Token;
        check.IsEnabled = download.IsEnabled = false;
        try
        {
            if (fetch && release != null)
            {
                if (package != null)
                {
                    if (!File.Exists(package)) { package = null; download.Content = "Download update"; throw new IOException(); }
                    using var input = File.OpenRead(package);
                    var digest = await System.Security.Cryptography.SHA256.HashDataAsync(input, token);
                    if (!Convert.ToHexString(digest).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        package = null;
                        download.Content = "Download update";
                        throw new InvalidDataException("The package changed. Download a fresh copy before installing.");
                    }
                    token.ThrowIfCancellationRequested();
                    Process.Start(new ProcessStartInfo(package) { UseShellExecute = true });
                    heading.Text = "Windows App Installer opened";
                    message.Text = "Review the publisher and follow the Windows prompts to finish.";
                    return;
                }
                heading.Text = "Downloading " + release.Version + "…";
                message.Text = "Closing Settings cancels the download.";
                package = await Updates.Download(release, token);
                heading.Text = "Ready to install";
                message.Text = "The checksum matches. Windows App Installer will verify the package signature.";
                download.Content = "Open installer";
                return;
            }
            release = null;
            package = null;
            download.Visibility = Visibility.Collapsed;
            heading.Text = "Checking " + Updates.Source(address) + " for updates…";
            message.Text = "";
            release = await Updates.Check(address, token);
            heading.Text = release == null ? "You’re up to date" : "Version " + release.Version + " available";
            message.Text = release?.Notes is { Length: > 0 } notes ? notes[..Math.Min(notes.Length, 500)] :
                release == null ? "Checked " + DateTime.Now.ToString("g") : "Download the Windows package to continue.";
            download.Content = "Download update";
            download.Visibility = release == null ? Visibility.Collapsed : Visibility.Visible;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or HttpRequestException or
            OperationCanceledException or JsonException or System.Xml.XmlException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            heading.Text = !fetch ? "Couldn’t check for updates" : package == null ? "Download failed" : "Couldn’t open the installer";
            message.Text = ex switch {
                InvalidDataException when fetch => ex.Message,
                InvalidDataException or JsonException => "Update information is unavailable. Try again later.",
                OperationCanceledException => "The request timed out. Try again.",
                System.ComponentModel.Win32Exception => "Check that Windows App Installer is available and try again.",
                _ => "Check your connection and available disk space, then try again."
            };
        }
        finally { check.IsEnabled = download.IsEnabled = true; }
    }
}

