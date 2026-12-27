using System.Text.Json;
using System.Text.Json.Nodes;

namespace VsFluid.Core;

public static class Protocol
{
    public const int MaxFrame = 1_048_576;
    public static readonly string[] Versions = ["2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05"];
    public static JsonObject Success(JsonNode? id, JsonNode? result) => new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["result"] = result };
    public static JsonObject Error(JsonNode? id, int code, string message) => new()
    { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };
    // The PNG buffer remains owned by this response. JSON writes Base64 directly from
    // the populated slice, avoiding a large intermediate string and escaping pass.
    public static JsonObject ImageResult(ReadOnlyMemory<byte> png) => new()
    {
        ["content"] = new JsonArray(new JsonObject
        {
            ["type"] = "image", ["mimeType"] = "image/png", ["data"] = JsonValue.Create(png)
        })
    };
    public static JsonObject ToolResult(object value) => new()
    {
        ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = JsonSerializer.Serialize(value) }),
        ["structuredContent"] = JsonSerializer.SerializeToNode(value)
    };
    public static JsonObject ToolError(string message) => new()
    { ["isError"] = true, ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = message }) };

    public static void Validate(JsonObject schema, JsonObject args)
    {
        var props = schema["properties"]!.AsObject();
        foreach (var key in schema["required"]!.AsArray())
            if (!args.ContainsKey(key!.GetValue<string>())) throw new ArgumentException($"Missing {key}.");
        foreach (var (key, value) in args)
        {
            if (!props.TryGetPropertyValue(key, out var spec) || value is null) throw new ArgumentException($"Invalid field {key}.");
            var type = spec!["type"]!.GetValue<string>();
            if (type == "string")
            {
                if (value is not JsonValue v || !v.TryGetValue<string>(out var s)) throw new ArgumentException($"{key} must be a string.");
                var count = s.EnumerateRunes().Count();
                if (count < (spec["minLength"]?.GetValue<int>() ?? 0) || count > (spec["maxLength"]?.GetValue<int>() ?? int.MaxValue))
                    throw new ArgumentException($"{key} has an invalid length.");
            }
            else if (type == "integer")
            {
                if (value is not JsonValue v || !v.TryGetValue<int>(out var n) || n < (spec["minimum"]?.GetValue<int>() ?? int.MinValue) || n > (spec["maximum"]?.GetValue<int>() ?? int.MaxValue))
                    throw new ArgumentException($"{key} must be an integer within the allowed range.");
            }
            else if (type == "boolean")
            {
                if (value is not JsonValue v || !v.TryGetValue<bool>(out _)) throw new ArgumentException($"{key} must be boolean.");
            }
            else throw new ArgumentException($"Unsupported schema type {type}.");
        }
    }

    // Each connection has a single reader. Keep bytes after a newline for its next request.
    sealed class FrameBuffer
    {
        internal readonly char[] Data = new char[4096];
        internal int Offset, End;
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TextReader, FrameBuffer> buffers = new();

    public static async Task<string?> ReadLineAsync(TextReader reader, CancellationToken token)
    {
        var buffer = buffers.GetValue(reader, static _ => new FrameBuffer());
        System.Text.StringBuilder? parts = null;
        int bytes = 0;
        bool highSurrogate = false;
        while (true)
        {
            token.ThrowIfCancellationRequested();
            if (buffer.Offset == buffer.End)
            {
                int n = await reader.ReadAsync(buffer.Data.AsMemory(), token).ConfigureAwait(false);
                if (n == 0) return parts?.ToString();
                buffer.Offset = 0;
                buffer.End = n;
            }
            var remaining = buffer.Data.AsSpan(buffer.Offset, buffer.End - buffer.Offset);
            int newline = remaining.IndexOf('\n');
            var piece = newline < 0 ? remaining : remaining[..newline];
            bytes += System.Text.Encoding.UTF8.GetByteCount(piece);
            // Two separately counted replacement characters (6 bytes) form one scalar (4 bytes).
            if (highSurrogate && !piece.IsEmpty && char.IsLowSurrogate(piece[0])) bytes -= 2;
            if (bytes > MaxFrame) throw new InvalidDataException("MCP request exceeds 1 MiB.");
            if (newline >= 0)
            {
                buffer.Offset += newline + 1;
                if (parts == null) return piece.TrimEnd('\r').ToString();
                return parts.Append(piece).ToString().TrimEnd('\r');
            }
            highSurrogate = char.IsHighSurrogate(piece[^1]);
            (parts ??= new System.Text.StringBuilder(piece.Length)).Append(piece);
            buffer.Offset = buffer.End;
        }
    }
}
