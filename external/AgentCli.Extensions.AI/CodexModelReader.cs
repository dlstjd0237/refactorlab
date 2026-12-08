using System.Text.Json.Nodes;

namespace AgentCli.Extensions.AI;

internal static class CodexModelReader
{
    public static IReadOnlyList<AgentModel> Read(string json)
    {
        var listed = new List<JsonNode>();
        foreach (var model in JsonLines.TryParse(json)?["models"] as JsonArray ?? [])
        {
            if (JsonLines.ReadString(model, "visibility") == "list")
            {
                listed.Add(model!);
            }
        }
        listed.Sort((left, right) => JsonLines.ReadNumber(left, "priority").CompareTo(JsonLines.ReadNumber(right, "priority")));

        var result = new List<AgentModel>();
        foreach (var model in listed)
        {
            var efforts = new List<string>();
            foreach (var level in model["supported_reasoning_levels"] as JsonArray ?? [])
            {
                efforts.Add(JsonLines.ReadString(level, "effort"));
            }
            var defaultEffort = JsonLines.ReadString(model, "default_reasoning_level");
            result.Add(new AgentModel(JsonLines.ReadString(model, "slug"), JsonLines.ReadString(model, "display_name"), efforts, defaultEffort == "" ? null : defaultEffort, false));
        }
        return result;
    }
}
