using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Text.Json.Nodes;
using VsFluid.Core;

// A thin stdio-to-current-user-pipe adapter. It never starts the browser, enables access or retries actions.
var name = "External MCP client";
var oneShot = "";
string? tool = null, arguments = null;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--agent" && i + 1 < args.Length) name = args[++i];
    else if (args[i] == "--list") oneShot = "tools/list";
    else if (args[i] == "--call" && i + 1 < args.Length) { oneShot = "tools/call"; tool = args[++i]; if (i + 1 < args.Length) arguments = args[++i]; }
    else { Console.Error.WriteLine("Usage: vsFluid.Mcp [--agent NAME] [--list | --call TOOL [JSON]]. Private clients only in this preview."); return 2; }
}
try
{
    using var pipe = new NamedPipeClientStream(".", "vsFluid-" + WindowsIdentity.GetCurrent().User!.Value, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
    using var connectionDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    await pipe.ConnectAsync(connectionDeadline.Token);
    using var reader = new StreamReader(pipe, new UTF8Encoding(false, true), false, 4096, true);
    using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, true) { AutoFlush = true };
    if (oneShot.Length > 0)
    {
        await writer.WriteLineAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 0, ["method"] = "initialize", ["params"] = new JsonObject { ["protocolVersion"] = Protocol.Versions[0], ["clientInfo"] = new JsonObject { ["name"] = name, ["version"] = "0.1.0" } } }.ToJsonString());
        var initialized = await reader.ReadLineAsync();
        if (initialized is null || JsonNode.Parse(initialized)?["error"] is not null) throw new IOException("MCP initialization failed.");
        var request = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = oneShot };
        if (oneShot == "tools/call") request["params"] = new JsonObject { ["name"] = tool, ["arguments"] = JsonNode.Parse(arguments ?? "{}") };
        await writer.WriteLineAsync(request.ToJsonString());
        var response = await reader.ReadLineAsync(); if (response is null) throw new IOException("Browser disconnected; action outcome is unknown. Do not replay automatically.");
        Console.WriteLine(response); return 0;
    }
    using var stop = new CancellationTokenSource();
    var inbound = Task.Run(async () =>
    {
        while (await reader.ReadLineAsync(stop.Token) is { } response) await Console.Out.WriteLineAsync(response);
    });
    var outbound = Task.Run(async () =>
    {
        while (await Protocol.ReadLineAsync(Console.In, stop.Token) is { } line)
        {
            // Preserve client identity supplied by the actual MCP client. --agent is a fallback label only.
            try
            {
                var request = JsonNode.Parse(line) as JsonObject;
                if (request?["method"]?.ToString() == "initialize" && request["params"] is JsonObject p && p["clientInfo"] is null)
                {
                    p["clientInfo"] = new JsonObject { ["name"] = name, ["version"] = "0.1.0" };
                    line = request.ToJsonString();
                }
            }
            catch (System.Text.Json.JsonException) { /* Forward invalid JSON for a protocol error response. */ }
            await writer.WriteLineAsync(line);
        }
    });
    await Task.WhenAny(inbound, outbound); stop.Cancel(); pipe.Dispose();
    try { await Task.WhenAll(inbound, outbound); } catch (OperationCanceledException) { }
    return 0;
}
catch (Exception ex) when (ex is IOException or OperationCanceledException or UnauthorizedAccessException or System.Text.Json.JsonException)
{
    Console.Error.WriteLine("vsFluid MCP: " + ex.Message + " Open vsFluid and enable External MCP access. No action was retried."); return 1;
}


