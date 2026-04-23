using Plugin.Photon.Datas;
using System.Collections;
using System.Text;

namespace Plugin.Photon.Diagnostics;

internal static class PhotonTrace
{
    private static readonly object Sync = new();
    private static string? _logPath;

    public static void Configure(string? logPath)
    {
        if (string.IsNullOrWhiteSpace(logPath))
            logPath = Path.Combine(AppContext.BaseDirectory, "logs", "photon-trace.log");

        string fullPath = Path.GetFullPath(logPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        _logPath = fullPath;
        WriteLine("TRACE", $"Photon trace initialized at '{_logPath}'");
    }

    public static void WriteLine(string category, string message)
    {
        try
        {
            string path = _logPath ?? Path.Combine(AppContext.BaseDirectory, "logs", "photon-trace.log");
            lock (Sync)
            {
                File.AppendAllText(path, $"{DateTime.UtcNow:O} [{category}] {message}{Environment.NewLine}", Encoding.UTF8);
            }
        }
        catch
        {
        }
    }

    public static void TraceOperation(string phase, ClientData client, OperationRequest? request = null, OperationResponse? response = null, string? extra = null)
    {
        var sb = new StringBuilder();
        sb.Append($"phase={phase}; peer={client.PeerId}; challenge={client.Challenge}; conn={client.ServerConnection}; proto={client.ConnectionProtocol}; appId='{client.ClientAppId}'; userId='{client.UserId}'; room='{client.RoomName}'; actor={client.RoomActorId}");
        if (request != null)
            sb.Append($"; request.op={request.OperationCode}; request.params={DumpParameters(request.Parameters)}");
        if (response != null)
            sb.Append($"; response.op={response.OperationCode}; response.code={response.ReturnCode}; response.msg='{response.DebugMessage}'; response.params={DumpParameters(response.Parameters)}");
        if (!string.IsNullOrWhiteSpace(extra))
            sb.Append($"; {extra}");
        WriteLine("OP", sb.ToString());
    }

    public static void TraceEvent(string phase, ClientData client, EventData eventData, string? extra = null)
    {
        string msg = $"phase={phase}; peer={client.PeerId}; challenge={client.Challenge}; conn={client.ServerConnection}; room='{client.RoomName}'; actor={client.RoomActorId}; event.code={eventData.Code}; sender={eventData.Sender}; params={DumpParameters(eventData.Parameters)}";
        if (!string.IsNullOrWhiteSpace(extra))
            msg += $"; {extra}";
        WriteLine("EVT", msg);
    }

    public static void TracePacket(string phase, ClientData client, string message)
    {
        WriteLine("NET", $"phase={phase}; peer={client.PeerId}; challenge={client.Challenge}; conn={client.ServerConnection}; proto={client.ConnectionProtocol}; {message}");
    }

    public static void TraceRoom(string phase, string message)
    {
        WriteLine("ROOM", $"phase={phase}; {message}");
    }

    public static string DumpParameters(ParameterDictionary parameters) => DumpObject(parameters.paramDict);

    public static string DumpObject(object? obj, int depth = 0)
    {
        if (obj == null)
            return "null";
        if (depth > 4)
            return "<max-depth>";

        switch (obj)
        {
            case string s:
                return $"\"{s}\"";
            case byte[] bytes:
                return $"byte[{bytes.Length}]({Convert.ToHexString(bytes.AsSpan(0, Math.Min(bytes.Length, 64)))}{(bytes.Length > 64 ? "..." : string.Empty)})";
            case Array arr when obj is not byte[]:
                return $"[{string.Join(", ", arr.Cast<object?>().Select(x => DumpObject(x, depth + 1)))}]";
            case IDictionary dict:
                {
                    var parts = new List<string>();
                    foreach (DictionaryEntry entry in dict)
                        parts.Add($"{DumpObject(entry.Key, depth + 1)}:{DumpObject(entry.Value, depth + 1)}");
                    return "{" + string.Join(", ", parts) + "}";
                }
            case IEnumerable enumerable when obj is not string:
                {
                    var parts = new List<string>();
                    foreach (var item in enumerable)
                        parts.Add(DumpObject(item, depth + 1));
                    return "[" + string.Join(", ", parts) + "]";
                }
            default:
                return obj.ToString() ?? obj.GetType().Name;
        }
    }
}
