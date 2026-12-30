using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Security.Principal;

Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);
var pipeName = "CaptureMado.v1." + WindowsIdentity.GetCurrent().User!.Value;
var none = new { type = "object", properties = new { }, additionalProperties = false };
object[] tools = [
 new {name="get_status",description="Check CaptureMado access, live/hold, video format and audio format. No recording.",inputSchema=none},
 new {name="capture_frame",description="Read one current or held HDMI frame as PNG, without the UI.",inputSchema=none},
 new {name="capture_audio",description="Record the next 1 to 5 seconds of HDMI input, before speaker gain. Returns WAV plus per-channel levels.",inputSchema=new {type="object",properties=new {seconds=new {type="integer",minimum=1,maximum=5,@default=2}},additionalProperties=false}},
 new {name="get_audio_level",description="Measure input for one second. Returns per-channel RMS and peak dBFS only.",inputSchema=none}
];
object Error(string s) => new { isError = true, content = new[] { new { type = "text", text = s } } };
async Task<object> Call(JsonElement args)
{
    var name = args.GetProperty("name").GetString();
    if (name is not ("get_status" or "capture_frame" or "get_audio_level" or "capture_audio")) return Error("Unknown tool");
    int seconds = name == "capture_audio" ? 2 : 1;
    if (args.TryGetProperty("arguments", out var a))
    {
        foreach (var v in a.EnumerateObject())
        {
            if (v.Name != "seconds" || name != "capture_audio" || !v.Value.TryGetInt32(out seconds) || seconds < 1 || seconds > 5) return Error("Invalid arguments");
        }
    }
    using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
    using var timeout = new CancellationTokenSource(12000);
    try
    {
        await pipe.ConnectAsync(1500, timeout.Token);
        await pipe.WriteAsync(new byte[] { (byte)(name switch { "get_status" => 0, "capture_frame" => 1, "capture_audio" => 2, _ => 3 }), (byte)seconds }, timeout.Token);
        using var input = new StreamReader(pipe, Encoding.UTF8);
        var line = await input.ReadLineAsync(timeout.Token);
        if (line != null) await pipe.WriteAsync(new byte[] { 1 }, timeout.Token); return line == null ? Error("Capture cancelled") : JsonSerializer.Deserialize<JsonElement>(line);
    }
    catch (Exception) { return Error("CaptureMado unavailable or request cancelled. Open the monitor and check AI access."); }
}
while (await Console.In.ReadLineAsync() is string line)
{
    object? id = null;
    try
    {
        using var doc = JsonDocument.Parse(line);
        var req = doc.RootElement;
        if (!req.TryGetProperty("id", out var key)) continue;
        id = key.Clone();
        var method = req.GetProperty("method").GetString();
        object? result = method switch
        {
            "initialize" => new { protocolVersion = req.GetProperty("params").GetProperty("protocolVersion").GetString() switch { "2025-11-25" => "2025-11-25", "2025-06-18" => "2025-06-18", "2024-11-05" => "2024-11-05", _ => "2025-03-26" }, capabilities = new { tools = new { listChanged = false } }, serverInfo = new { name = "capturemado", version = typeof(Program).Assembly.GetName().Version!.ToString(3) } },
            "ping" => new { },
            "tools/list" => new { tools },
            "tools/call" => await Call(req.GetProperty("params")),
            _ => null
        };
        Console.WriteLine(result == null ? JsonSerializer.Serialize(new { jsonrpc = "2.0", id, error = new { code = -32601, message = "Unknown method" } }) : JsonSerializer.Serialize(new { jsonrpc = "2.0", id, result }));
    }
    catch (Exception) { Console.WriteLine(JsonSerializer.Serialize(new { jsonrpc = "2.0", id, error = new { code = -32602, message = "Invalid request" } })); }
}
