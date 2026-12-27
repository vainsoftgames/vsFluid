using System.Net;

namespace VsFluid.Core;

public static class AddressRouter
{
    public static readonly IReadOnlyDictionary<string, string> Engines = new Dictionary<string, string>
    {
        ["DuckDuckGo"] = "https://duckduckgo.com/?q=", ["Google"] = "https://www.google.com/search?q=",
        ["Bing"] = "https://www.bing.com/search?q=", ["Brave"] = "https://search.brave.com/search?q=",
        ["Ecosia"] = "https://www.ecosia.org/search?q="
    };

    public static string Resolve(string input, string engine = "DuckDuckGo")
    {
        var text = input.Trim();
        if (text.Length == 0 || text.Length > 8192) throw new ArgumentException("Enter an address or search (up to 8,192 characters).");
        if (text == "vsfluid://playground") return text;
        if (text.Any(char.IsControl)) throw new ArgumentException("Control characters are not allowed in addresses.");
        if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return ValidateUrl(text);
        var first = text.Split('/')[0];
        var looksLikeHost = !text.Any(char.IsWhiteSpace) &&
            (first.Contains('.') || first.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) || first.StartsWith('['));
        if (looksLikeHost)
        {
            var candidate = ValidateUrl("https://" + text);
            var uri = new Uri(candidate);
            if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                (IPAddress.TryParse(uri.Host.Trim('[', ']'), out var ip) && IPAddress.IsLoopback(ip)))
                return ValidateUrl("http://" + text);
            return candidate;
        }
        // A colon before any whitespace is a scheme, not a search query.
        var colon = text.IndexOf(':');
        if (colon >= 0 && !text[..colon].Any(char.IsWhiteSpace)) throw new ArgumentException("Only HTTP and HTTPS addresses are supported.");
        if (!Engines.TryGetValue(engine, out var prefix)) throw new ArgumentException("Unknown search engine.");
        return prefix + Uri.EscapeDataString(text);
    }

    public static string ValidateUrl(string text)
    {
        if (text.Length > 8192 || text.Contains('\\') || text.Any(char.IsWhiteSpace) || text.Any(char.IsControl) ||
            !Uri.TryCreate(text, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "https" && uri.Scheme != "http") || string.IsNullOrEmpty(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo) || uri.Port is < 1 or > 65535)
            throw new ArgumentException("Use a valid HTTP(S) URL without embedded credentials.");
        return uri.AbsoluteUri;
    }
}

public sealed class ReviewSet
{
    public static readonly string[] Names = ["Rae", "Ivo", "Mira", "Kit", "Sol"];
    public Dictionary<string, string> States { get; } = Names.ToDictionary(n => n, _ => "Pending");
    public void Decide(string name, bool accept)
    {
        if (!States.ContainsKey(name)) throw new ArgumentException("Unknown designer.");
        if (States[name] != "Pending") throw new InvalidOperationException("This proposal has already been reviewed.");
        States[name] = accept ? "Accepted" : "Denied";
    }
    public bool Accepted(string name) => States[name] == "Accepted";
    public bool Complete => States.Values.All(s => s != "Pending");
}
