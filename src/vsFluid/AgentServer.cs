using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using VsFluid.Core;

namespace VsFluid;

public sealed class AgentSession
{
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "External client";
    public bool Initialized { get; set; }
    public bool Approved { get; set; }
    public bool Revoked { get; set; }
}

public sealed class AgentServer : IDisposable
{
    public static string PipeName => "vsFluid-" + WindowsIdentity.GetCurrent().User!.Value;
    public bool Enabled { get; private set; }
    public List<string> Activity { get; } = [];
    static readonly Lazy<Dictionary<string, JsonObject>> tools = new(LoadCatalog);
    static Dictionary<string, JsonObject> catalog => tools.Value;
    readonly HashSet<AgentSession> sessions = [];
    readonly SemaphoreSlim consentQueue = new(1, 1);
    readonly SemaphoreSlim connectionSlots = new(8, 8);
    CancellationTokenSource? lifetime;
    static Dictionary<string, JsonObject> LoadCatalog()
    {
        string[] supported = ["browser_tabs", "browser_open", "browser_navigate", "browser_snapshot", "browser_back", "browser_forward", "browser_reload", "browser_focus", "browser_close", "browser_screenshot"];
        using var catalogStream = typeof(App).Assembly.GetManifestResourceStream("vsFluid.mcp-tools.json") ?? throw new InvalidOperationException("The embedded MCP catalog is missing.");
        var source = JsonNode.Parse(catalogStream)!;
        var catalog = source["tools"]!.AsArray().Select(x => x!.AsObject()).Where(x => supported.Contains(x["name"]!.GetValue<string>())).ToDictionary(x => x["name"]!.GetValue<string>());
        // Keep field schemas intact; advertise implementation limits explicitly.
        catalog["browser_screenshot"]["description"] += " Windows preview supports viewport capture only; fullPage=true and node are unavailable.";
        catalog["browser_snapshot"]["description"] += " Windows preview returns informational refs; action tools are not implemented.";
        return catalog;
    }
    public void SetEnabled(bool enabled)
    {
        if (Enabled == enabled) return;
        Enabled = enabled;
        if (enabled) { lifetime = new(); _ = Listen(lifetime.Token); Log("External MCP access enabled"); }
        else
        {
            lifetime?.Cancel();
            foreach (var session in sessions.ToArray()) Revoke(session);
            Log("External MCP access disabled; workspaces closed");
        }
    }
    void Log(string message) { Activity.Add(DateTime.Now.ToString("HH:mm") + "  " + message); if (Activity.Count > 30) Activity.RemoveAt(0); }
    async Task Listen(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await connectionSlots.WaitAsync(token);
                NamedPipeServerStream? pipe = null;
                try
                {
                    pipe = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 8, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await pipe.WaitForConnectionAsync(token);
                    var connected = pipe; pipe = null; _ = Serve(connected, token);
                }
                catch { pipe?.Dispose(); connectionSlots.Release(); throw; }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await Application.Current.Dispatcher.InvokeAsync(() => { SetEnabled(false); Log("MCP listener failed: " + ex.Message); });
        }
    }
    async Task Serve(NamedPipeServerStream pipe, CancellationToken token)
    {
        var session = new AgentSession(); sessions.Add(session);
        using var disconnected = CancellationTokenSource.CreateLinkedTokenSource(token);
        var active = disconnected.Token;
        using (pipe)
        using (var reader = new StreamReader(pipe, new UTF8Encoding(false, true), false, 4096, true))
        using (var writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, true) { AutoFlush = true })
        {
            var incoming = Channel.CreateBounded<JsonObject?>(4);
            async Task Receive()
            {
                try
                {
                    while (await Protocol.ReadLineAsync(reader, active).ConfigureAwait(false) is { } line)
                    {
                        JsonObject? message = null;
                        // Cancellation conservatively ends this private session. It never grants access.
                        try
                        {
                            message = JsonNode.Parse(line) as JsonObject;
                            if (message?["method"]?.ToString() == "notifications/cancelled") break;
                        }
                        catch (JsonException) { }
                        await incoming.Writer.WriteAsync(message, active).ConfigureAwait(false);
                    }
                }
                catch (Exception ex) when (ex is IOException or OperationCanceledException or InvalidDataException or DecoderFallbackException) { }
                finally { disconnected.Cancel(); incoming.Writer.TryComplete(); }
            }
            var receiving = Task.Run(Receive);
            try
            {
                await foreach (var request in incoming.Reader.ReadAllAsync(active))
                {
                    JsonNode? response;
                    try
                    {
                        if (request == null) throw new JsonException();
                        response = await Handle(session, request, active);
                    }
                    catch (JsonException) { response = Protocol.Error(null, -32700, "Invalid JSON request."); }
                    if (response is not null) await writer.WriteLineAsync(response.ToJsonString().AsMemory(), active);
                }
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or InvalidDataException or DecoderFallbackException) { }
            finally
            {
                disconnected.Cancel(); pipe.Dispose(); await receiving;
                Revoke(session); sessions.Remove(session); connectionSlots.Release();
            }
        }
    }
    async Task<JsonNode?> Handle(AgentSession session, JsonObject request, CancellationToken token)
    {
        var id = request["id"];
        if (request["jsonrpc"]?.ToString() != "2.0" || request["method"] is not JsonValue methodValue || !methodValue.TryGetValue<string>(out var method) ||
            (id is not null && id.GetValueKind() is not JsonValueKind.String and not JsonValueKind.Number))
            return Protocol.Error(null, -32600, "Invalid JSON-RPC request.");
        if (!request.ContainsKey("id")) return null;
        try
        {
            if (!Enabled || session.Revoked) throw new InvalidOperationException("External access is off or this session has ended.");
            var args = request["params"] as JsonObject ?? new JsonObject();
            switch (method)
            {
                case "initialize":
                    if (session.Initialized) return Protocol.Error(id, -32600, "Already initialized.");
                    var version = args["protocolVersion"]?.GetValue<string>() ?? Protocol.Versions[0];
                    session.Name = args["clientInfo"]?["name"]?.GetValue<string>() ?? "External client";
                    session.Name = new string(session.Name.Where(c => !char.IsControl(c)).Take(64).ToArray());
                    session.Initialized = true;
                    return Protocol.Success(id, new JsonObject { ["protocolVersion"] = Protocol.Versions.Contains(version) ? version : Protocol.Versions[0], ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() }, ["serverInfo"] = new JsonObject { ["name"] = "vsFluid Windows", ["version"] = "0.1.0" } });
                case "ping": return Protocol.Success(id, new JsonObject());
                case "tools/list":
                    if (!session.Initialized) return Protocol.Error(id, -32000, "Initialize first.");
                    return Protocol.Success(id, new JsonObject { ["tools"] = new JsonArray(catalog.Values.Select(x => (JsonNode)x.DeepClone()).ToArray()) });
                case "tools/call":
                    if (!session.Initialized) return Protocol.Error(id, -32000, "Initialize first.");
                    var name = args["name"]?.GetValue<string>() ?? "";
                    if (!catalog.TryGetValue(name, out var tool)) return Protocol.Success(id, Protocol.ToolError("Unknown or unsupported tool."));
                    var input = args["arguments"] as JsonObject;
                    if (args["arguments"] is not null && input is null) throw new ArgumentException("arguments must be an object.");
                    input ??= new(); Protocol.Validate(tool["inputSchema"]!.AsObject(), input);
                    if (!session.Approved)
                    {
                        if (!await Consent(session, token)) { session.Revoked = true; return Protocol.Success(id, Protocol.ToolError("Workspace access denied, cancelled or expired. Reconnect to request new access.")); }
                        session.Approved = true;
                    }
                    Check(session); token.ThrowIfCancellationRequested();
                    var result = await Execute(session, name, input, token);
                    Check(session); Log(name);
                    return Protocol.Success(id, result);
                default: return Protocol.Error(id, -32601, "Method not found.");
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or JsonException or OperationCanceledException or IOException or System.Runtime.InteropServices.COMException)
        { return method == "tools/call" ? Protocol.Success(id, Protocol.ToolError(ex.Message)) : Protocol.Error(id, -32602, ex.Message); }
    }
    void Check(AgentSession session)
    {
        if (!Enabled || session.Revoked || !session.Approved) throw new InvalidOperationException("Workspace access is unavailable.");
    }
    IEnumerable<BrowserTab> Accessible(AgentSession session) => Application.Current.Windows.OfType<MainWindow>().SelectMany(w => w.Tabs).Where(t => t.Agent == session && !t.Disposed);
    BrowserTab Tab(AgentSession session, JsonObject input) => Accessible(session).FirstOrDefault(t => t.Id == input["tab"]!.GetValue<string>()) ?? throw new ArgumentException("Unknown or inaccessible agent tab.");
    async Task<JsonObject> Execute(AgentSession session, string name, JsonObject input, CancellationToken token)
    {
        if (name == "browser_tabs") return Protocol.ToolResult(new { tabs = Accessible(session).Select(t => t.Info()).ToArray() });
        if (name == "browser_open")
        {
            var url = input["url"]!.GetValue<string>(); if (url != "vsfluid://playground") AddressRouter.ValidateUrl(url);
            string? windowId = input["window"]?.GetValue<string>();
            var windows = Application.Current.Windows.OfType<MainWindow>().ToArray();
            var owner = windowId == "new" ? new MainWindow() : windowId is null ? windows.FirstOrDefault(w => w.IsActive) ?? windows.FirstOrDefault() : windows.FirstOrDefault(w => w.Id == windowId);
            if (owner is null) throw new ArgumentException("Window not found.");
            if (!owner.IsVisible) owner.Show();
            var tab = owner.NewTab(session);
            try { await tab.Navigate(url); Check(session); return Protocol.ToolResult(tab.Info()); }
            catch { owner.CloseTab(tab); throw; }
        }
        var target = Tab(session, input);
        if (target.Failed && name is not "browser_close" and not "browser_focus" and not "browser_navigate") throw new InvalidOperationException("Browser process stopped. Navigate again to create a fresh view.");
        switch (name)
        {
            case "browser_navigate": await target.Navigate(input["url"]!.GetValue<string>()); break;
            case "browser_focus": target.Owner.Select(target); target.Owner.Activate(); break;
            case "browser_close": target.Owner.CloseTab(target); return Protocol.ToolResult(new { closed = true });
            case "browser_back": if (target.Web?.CanGoBack != true) throw new InvalidOperationException("No previous page."); target.Web.GoBack(); break;
            case "browser_forward": if (target.Web?.CanGoForward != true) throw new InvalidOperationException("No next page."); target.Web.GoForward(); break;
            case "browser_reload": target.Web?.Reload(); break;
            case "browser_snapshot": return Protocol.ToolResult(new { page = await target.Snapshot(input["offset"]?.GetValue<int>() ?? 0, input["start"]?.GetValue<int>() ?? 0) });
            case "browser_screenshot":
                if (input["fullPage"]?.GetValue<bool>() == true || input["node"] is not null) throw new ArgumentException("This build supports viewport images only.");
                var generation = target.Generation;
                void Ready() { Check(session); if (target.Disposed || target.Failed || target.Owner.Selected != target || target.Generation != generation || target.Web?.CoreWebView2 is null) throw new InvalidOperationException("Select the agent tab and keep its document unchanged during capture."); }
                Ready();
                var until = DateTime.UtcNow.AddSeconds(10);
                while (target.Loading) { if (DateTime.UtcNow >= until) throw new InvalidOperationException("Navigation timeout."); await Task.Delay(100, token); Ready(); }
                if (input["waitForText"] is JsonNode condition)
                {
                    while (true)
                    {
                        var text = await target.PageText(); Ready();
                        if (text?.GetValue<string>().Contains(condition.GetValue<string>(), StringComparison.Ordinal) == true) break;
                        if (DateTime.UtcNow >= until) throw new InvalidOperationException("Text wait timeout (first 12,000 characters).");
                        await Task.Delay(150, token);
                    }
                }
                await Task.Delay(input["delayMs"]?.GetValue<int>() ?? 0, token); Ready();
                using (var image = new MemoryStream())
                {
                    await target.Web!.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, image); Ready();
                    return Protocol.ImageResult(image.GetBuffer().AsMemory(0, checked((int)image.Length)));
                }
        }
        return Protocol.ToolResult(target.Info());
    }
    async Task<bool> Consent(AgentSession session, CancellationToken parent)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(parent); timeout.CancelAfter(TimeSpan.FromSeconds(45));
        await consentQueue.WaitAsync(timeout.Token);
        try
        {
            if (!Enabled || session.Revoked) return false;
            var owner = Application.Current.Windows.OfType<MainWindow>().FirstOrDefault(w => w.IsActive) ?? Application.Current.Windows.OfType<MainWindow>().FirstOrDefault();
            if (owner is null) return false;
            var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var dialog = Surfaces.Dialog(owner, "Allow agent workspace access?", "Review this connection before sharing a private workspace.", 530, out var panel);
            panel.Children.Add(Ui.Text(session.Name, 20, true));
            var permissions = Surfaces.Muted("Self-reported client name · private temporary workspace\n\nThis client can open HTTP(S) sites, read page text and capture agent-page viewports. Your personal tabs and sign-ins are excluded.\n\nExpires after 45 seconds. Turn off External MCP access to end the session."); permissions.Margin = new Thickness(0, 12, 0, 0); panel.Children.Add(Surfaces.Card(permissions));
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) }; panel.Children.Add(buttons);
            var deny = Ui.Button("Deny", () => dialog.Close()); deny.IsCancel = true; buttons.Children.Add(deny);
            buttons.Children.Add(Surfaces.Primary("Allow Access and Capture", () => { if (!timeout.IsCancellationRequested && Enabled && !session.Revoked) answer.TrySetResult(true); dialog.Close(); }));
            dialog.Closed += (_, _) => answer.TrySetResult(false);
            using var registration = timeout.Token.Register(() => Application.Current.Dispatcher.BeginInvoke(new Action(() => { answer.TrySetResult(false); dialog.Close(); })));
            dialog.Show(); return await answer.Task && !timeout.IsCancellationRequested && Enabled && !session.Revoked;
        }
        finally { consentQueue.Release(); }
    }
    void Revoke(AgentSession session)
    {
        session.Revoked = true; session.Approved = false;
        foreach (var tab in Accessible(session).ToArray()) tab.Owner.CloseTab(tab);
    }
    public void Dispose() { SetEnabled(false); lifetime?.Dispose(); }
}







