using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentCli.Extensions.AI;

internal static class JsonLines
{
    public static JsonObject? TryParse(string jsonLine)
    {
        try
        {
            return JsonNode.Parse(jsonLine) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string ReadString(JsonNode? node, string propertyName)
        => node is JsonObject && node[propertyName] is JsonValue value && value.TryGetValue(out string? text) ? text : "";

    public static long ReadNumber(JsonNode? node, string propertyName)
        => node is JsonObject && node[propertyName] is JsonValue value && value.TryGetValue(out long number) ? number : 0;

    public static Dictionary<string, object?> ToArguments(JsonNode? node)
    {
        var arguments = new Dictionary<string, object?>();
        if (node is JsonObject properties)
        {
            foreach (var (name, value) in properties)
            {
                arguments[name] = value == null ? null : JsonSerializer.Deserialize<JsonElement>(value.ToJsonString());
            }
        }
        return arguments;
    }
}
