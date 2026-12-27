using System.Text.Json;
using System.Text.Json.Nodes;
using VsFluid.Core;
using VsFluid;

int passed = 0;
void Check(string name, Action test) { test(); passed++; Console.WriteLine("PASS " + name); }
void Equal<T>(T expected, T actual) { if (!Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}"); }
void Reject(Action action) { try { action(); } catch (Exception e) when (e is ArgumentException or InvalidOperationException or InvalidDataException) { return; } throw new Exception("Expected rejection"); }
Check("dotted host defaults to HTTPS", () => Equal("https://example.com/", AddressRouter.Resolve(" example.com ")));
Check("localhost uses HTTP", () => Equal("http://localhost:8080/path", AddressRouter.Resolve("localhost:8080/path")));
Check("IPv4 loopback uses HTTP", () => Equal("http://127.0.0.1:3000/", AddressRouter.Resolve("127.0.0.1:3000")));
Check("IPv6 loopback uses HTTP", () => Equal("http://[::1]:8080/", AddressRouter.Resolve("[::1]:8080")));
Check("literal plus is encoded", () => Equal("https://duckduckgo.com/?q=C%2B%2B%20browser", AddressRouter.Resolve("C++ browser")));
Check("all five engines", () => { foreach (var engine in AddressRouter.Engines.Keys) Equal(AddressRouter.Engines[engine] + "hello%20world", AddressRouter.Resolve("hello world", engine)); });
Check("offline mission routing", () => Equal("vsfluid://playground", AddressRouter.Resolve("vsfluid://playground")));
var privateAddress = new UriBuilder("https://example.com/") { UserName = "fixture", Password = Guid.NewGuid().ToString("N") };
foreach (var bad in new[] { privateAddress.Uri.AbsoluteUri, "https://example.com:99999", "https://example.com:0", "javascript:alert(1)", "file:///C:/secret", "data:text/html,hi", "about:blank", "https://example.com\\@evil.com", "https://example.com/\nsecret", "" })
    Check("reject unsafe address " + bad.Replace('\n',' '), () => Reject(() => AddressRouter.Resolve(bad)));
Check("explicit URL validation never searches", () => Reject(() => AddressRouter.ValidateUrl("some words")));
var catalogPath = args.Length > 0 ? args[0] : "Reference/mcp-tools.json";
var catalog = JsonNode.Parse(File.ReadAllText(catalogPath))!["tools"]!.AsArray();
JsonObject Schema(string name) => catalog.First(x => x!["name"]!.GetValue<string>() == name)!["inputSchema"]!.AsObject();
Check("valid navigate schema", () => Protocol.Validate(Schema("browser_navigate"), new JsonObject { ["tab"] = "abc", ["url"] = "https://example.com/" }));
Check("required tab", () => Reject(() => Protocol.Validate(Schema("browser_snapshot"), new JsonObject())));
Check("reject unexpected field", () => Reject(() => Protocol.Validate(Schema("browser_tabs"), new JsonObject { ["personal"] = true })));
Check("reject typed integer string", () => Reject(() => Protocol.Validate(Schema("browser_snapshot"), new JsonObject { ["tab"] = "a", ["offset"] = "0" })));
Check("reject negative pagination", () => Reject(() => Protocol.Validate(Schema("browser_snapshot"), new JsonObject { ["tab"] = "a", ["start"] = -1 })));
Check("reject float pagination", () => Reject(() => Protocol.Validate(Schema("browser_snapshot"), JsonNode.Parse("{\"tab\":\"a\",\"offset\":1.5}")!.AsObject())));
Check("reject oversized delay", () => Reject(() => Protocol.Validate(Schema("browser_screenshot"), new JsonObject { ["tab"] = "a", ["delayMs"] = 30001 })));
Check("reject null boolean", () => Reject(() => Protocol.Validate(Schema("browser_screenshot"), new JsonObject { ["tab"] = "a", ["fullPage"] = null })));
Check("tool result includes text and structured data", () => { var result = Protocol.ToolResult(new { ok = true }); Equal(true, result["structuredContent"]!["ok"]!.GetValue<bool>()); Equal("text", result["content"]![0]!["type"]!.GetValue<string>()); });
Check("screenshot JSON round-trips PNG slice without unused capacity", () => {
    byte[] bytes = [42, 251, 255, 192, 5, 99, 100];
    var png = bytes.AsMemory(1,4);
    var line = Protocol.Success(JsonValue.Create(42), Protocol.ImageResult(png)).ToJsonString();
    using var message = JsonDocument.Parse(line);
    var image = message.RootElement.GetProperty("result").GetProperty("content")[0];
    Equal("image",image.GetProperty("type").GetString());
    Equal("image/png",image.GetProperty("mimeType").GetString());
    Equal(true, image.GetProperty("data").GetBytesFromBase64().AsSpan().SequenceEqual(png.Span));
    Equal(false,line.Contains('\n'));
});
Check("JSON RPC preserves ID type", () => Equal(JsonValueKind.Number, Protocol.Success(JsonValue.Create(42), new JsonObject())["id"]!.GetValueKind()));
Check("review decisions are immutable", () => { var reviews = new ReviewSet(); reviews.Decide("Rae", true); Reject(() => reviews.Decide("Rae", false)); });
Check("unknown designer rejected", () => Reject(() => new ReviewSet().Decide("Other", true)));
Check("review completion and mixed outcomes", () => { var r = new ReviewSet(); Equal(false, r.Complete); foreach (var n in ReviewSet.Names) r.Decide(n, n == "Sol"); Equal(true, r.Complete); Equal(false, r.Accepted("Rae")); Equal(true, r.Accepted("Sol")); });
Check("export excludes rejected sky and includes approved content", () => { var r = new ReviewSet(); foreach (var n in ReviewSet.Names) r.Decide(n, n == "Sol"); var html = DemoDocuments.Alpine(r); Equal(false, html.Contains("<circle")); Equal(true, html.Contains("id='explore'")); });
Check("export excludes pending proposals", () => { var html = DemoDocuments.Alpine(new ReviewSet()); Equal(false, html.Contains("<circle")); Equal(false, html.Contains("<main>")); });
Check("offline fixture blocks network and submission", () => { Equal(true, DemoDocuments.Mission.Contains("default-src 'none'")); Equal(true, DemoDocuments.Mission.Contains("form-action 'none'")); });
Check("bounded transport reads CRLF", () => Equal("hello", Protocol.ReadLineAsync(new StringReader("hello\r\n"), default).GetAwaiter().GetResult()));
Check("bounded transport rejects oversized request", () => Reject(() => Protocol.ReadLineAsync(new StringReader(new string('a', Protocol.MaxFrame + 1)), default).GetAwaiter().GetResult()));
Check("bounded transport handles EOF", () => Equal<string?>(null, Protocol.ReadLineAsync(new StringReader(""), default).GetAwaiter().GetResult()));
Check("buffer preserves lines, split CRLF and EOF", () => {
    var a = new string('a',4095);
    var reader = new StringReader(a + "\r\n\nnext\nend");
    foreach (var value in new string?[]{a,"","next","end",null})
        Equal(value, Protocol.ReadLineAsync(reader,default).GetAwaiter().GetResult());
});
Check("UTF8 byte limit spans a split supplementary character", () => {
    var exact = new string('x',4095) + "\U0001F30A" + new string('y', Protocol.MaxFrame-4099);
    Equal(exact,Protocol.ReadLineAsync(new StringReader(exact+"\n"),default).GetAwaiter().GetResult());
    Reject(()=>Protocol.ReadLineAsync(new StringReader(exact+"a\n"),default).GetAwaiter().GetResult());
});
Check("cancellation applies to buffered frames", () => {
    var reader = new StringReader("one\ntwo\n");
    Protocol.ReadLineAsync(reader,default).GetAwaiter().GetResult();
    try { Protocol.ReadLineAsync(reader,new CancellationToken(true)).GetAwaiter().GetResult(); }
    catch (OperationCanceledException) { return; }
    throw new Exception("Cancellation ignored");
});
Console.WriteLine($"{passed} checks passed.");

