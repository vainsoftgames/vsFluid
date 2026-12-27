using System.IO;
using System.Net.Http;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace VsFluid;

internal sealed record WindowsRelease(string Version, string Package, string Sha256, string? Notes = null);

internal static class Updates
{
    static readonly HttpClient client = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 65536
    };

    // Direct SDK builds have an unversioned assembly. Match the Windows project version.
    static readonly Version assembly = typeof(App).Assembly.GetName().Version!;
    internal static readonly Version Installed = assembly == new Version(0,0,0,0) ? new Version(0,1,0,0) : assembly;
    internal static string DisplayVersion => Installed.ToString(Installed.Revision > 0 ? 4 : 3);
    // The publisher may bundle the public Windows manifest URL with the signed application.
    static readonly string? bundledFeed = ReadBundledFeed();
    static string? ReadBundledFeed()
    {
        try
        {
            var file = new FileInfo(Path.Combine(AppContext.BaseDirectory, "vsas-feed.txt"));
            if (!file.Exists || file.Length > 4096) return null;
            var url = File.ReadAllText(file.FullName).Trim();
            return url.Length == 0 ? null : url;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    internal static string? ManagedFeed => Environment.GetEnvironmentVariable("VSFLUID_UPDATE_FEED")
        ?? Environment.GetEnvironmentVariable("VSFLUID_VSAS_FEED");
    internal static string? VsasFeed => Environment.GetEnvironmentVariable("VSFLUID_VSAS_FEED") ?? bundledFeed;
    internal static string Feed => ManagedFeed ?? (string.IsNullOrWhiteSpace(App.Preferences.UpdateFeed)
        ? bundledFeed ?? "" : App.Preferences.UpdateFeed);

    internal static string Source(string text) =>
        !string.IsNullOrWhiteSpace(VsasFeed) && text.Trim() == VsasFeed ? "VSAS" : "Windows";

    internal static Uri Address(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme != "https" ||
            uri.UserInfo.Length != 0 || uri.Fragment.Length != 0)
            throw new InvalidDataException("Enter an HTTPS update feed address.");
        return uri;
    }

    internal static WindowsRelease? Parse(Uri feed, string json)
    {
        var release = JsonSerializer.Deserialize<WindowsRelease>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (release == null || !Version.TryParse(release.Version, out var version) || version.Build < 0)
            throw new InvalidDataException("The feed did not provide a valid Windows version.");
        if (version <= Installed) return null;
        if (string.IsNullOrWhiteSpace(release.Package))
            throw new InvalidDataException("The release is missing its Windows package URL.");
        var package = Address(release.Package);
        if (package.Authority != feed.Authority || !package.AbsolutePath.EndsWith(".msix", StringComparison.OrdinalIgnoreCase)
            || release.Sha256 is not { Length: 64 } || !release.Sha256.All(Uri.IsHexDigit))
            throw new InvalidDataException("This release needs a same-site Windows package and a valid SHA-256 checksum.");
        return release with { Version = version.ToString(), Package = package.AbsoluteUri };
    }

    internal static async Task<WindowsRelease?> Check(string address, CancellationToken token)
    {
        var feed = Address(address);
        using var request = new HttpRequestMessage(HttpMethod.Get, feed);
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.CacheControl = new() { NoCache = true };
        using var response = await client.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
        return Parse(feed, await response.Content.ReadAsStringAsync(token));
    }

    internal static async Task VerifyAndSave(Stream input, string target, string hash, CancellationToken token, string? version)
    {
        string partial = target + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var file = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
            {
                byte[] buffer = new byte[65536];
                int n;
                while ((n = await input.ReadAsync(buffer, token)) != 0)
                {
                    if (file.Position + n > 512L * 1024 * 1024) throw new InvalidDataException("The package exceeds 512 MB.");
                    digest.AppendData(buffer, 0, n);
                    await file.WriteAsync(buffer.AsMemory(0,n), token);
                }
                if (file.Position == 0 || !Convert.ToHexString(digest.GetHashAndReset()).Equals(hash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("The download failed its integrity check. Try downloading it again.");
            }
            if (version != null)
            {
                using var saved = File.OpenRead(partial);
                CheckPackage(saved, version);
            }
            token.ThrowIfCancellationRequested();
            File.Move(partial, target, true);
        }
        finally { File.Delete(partial); }
    }

    internal static void CheckPackage(Stream input, string version)
    {
        using var archive = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
        var entry = archive.GetEntry("AppxManifest.xml");
        if (entry == null || entry.Length > 1024 * 1024 || archive.GetEntry("AppxSignature.p7x") == null)
            throw new InvalidDataException("Expected a signed Windows app package.");
        using var manifest = entry.Open();
        using var reader = XmlReader.Create(manifest, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1024 * 1024
        });
        var root = XElement.Load(reader);
        var identity = root.Element(root.Name.Namespace + "Identity");
        var expected = Version.Parse(version);
        if (expected.Revision < 0) expected = new Version(expected.Major, expected.Minor, expected.Build, 0);
        if (identity == null || (string?)identity.Attribute("Name") != "Vainsoft.vsFluid" ||
            (string?)identity.Attribute("Publisher") != "CN=Vainsoft" ||
            (string?)identity.Attribute("ProcessorArchitecture") != "x64" ||
            !Version.TryParse((string?)identity.Attribute("Version"), out var actual) || actual != expected)
            throw new InvalidDataException("The package does not match this vsFluid Windows x64 release.");
    }

    internal static async Task<string> Download(WindowsRelease release, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        using var response = await client.GetAsync(Address(release.Package), HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        var dir = Directory.CreateDirectory(Path.Combine(App.DataPath, "Updates"));
        var target = Path.Combine(dir.FullName, $"vsFluid-{release.Version}.msix");
        await using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
        await VerifyAndSave(input, target, release.Sha256, timeout.Token, release.Version).ConfigureAwait(false);
        return target;
    }

    internal static async Task CheckAtLaunch(MainWindow owner)
    {
        var feed = Feed;
        if (!App.Preferences.CheckUpdates || string.IsNullOrWhiteSpace(feed)) return;
        try
        {
            var release = await Check(feed, default);
            if (release != null && owner.IsVisible && App.Preferences.CheckUpdates && Feed == feed)
                owner.ShowUpdate(release.Version);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or HttpRequestException or JsonException or OperationCanceledException)
        { /* An optional check must never interrupt startup. Manual checks show the error. */ }
    }
}
