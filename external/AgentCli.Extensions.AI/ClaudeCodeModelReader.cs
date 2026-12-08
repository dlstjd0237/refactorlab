using System.Text.Json.Nodes;

namespace AgentCli.Extensions.AI;

internal static class ClaudeCodeModelReader
{
    public const string ModelsRequest = """{"type":"control_request","request_id":"models","request":{"subtype":"initialize"}}""";
    public const string SettingsRequest = """{"type":"control_request","request_id":"settings","request":{"subtype":"get_settings"}}""";

    public static IReadOnlyList<AgentModel> Read(IEnumerable<string> outputLines)
    {
        JsonArray? modelNodes = null;
        var defaultModel = "";
        var defaultEffort = "";
        foreach (var outputLine in outputLines)
        {
            var response = JsonLines.TryParse(outputLine)?["response"]?["response"];
            if (response?["models"] is JsonArray models)
            {
                modelNodes = models;
            }
            if (response?["applied"] is JsonObject applied)
            {
                defaultModel = JsonLines.ReadString(applied, "model");
                defaultEffort = JsonLines.ReadString(applied, "effort");
            }
        }

        var result = new List<AgentModel>();
        foreach (var model in modelNodes ?? [])
        {
            // "default"는 다른 항목과 같은 모델을 가리키는 별칭이라 뺀다.
            if (JsonLines.ReadString(model, "value") == "default")
            {
                continue;
            }
            var id = JsonLines.ReadString(model, "resolvedModel");
            var efforts = new List<string>();
            foreach (var effort in model?["supportedEffortLevels"] as JsonArray ?? [])
            {
                efforts.Add(effort!.GetValue<string>());
            }
            var isDefault = id == defaultModel;
            result.Add(new AgentModel(id, JsonLines.ReadString(model, "displayName"), efforts, isDefault && defaultEffort != "" ? defaultEffort : null, isDefault));
        }
        return result;
    }
}
