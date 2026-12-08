using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

internal sealed class CodexOutputParser
{
    public string? SessionId { get; private set; }

    public bool IsFinished { get; private set; }

    public string? ErrorMessage { get; private set; }

    private bool hasText;

    public IReadOnlyList<ChatResponseUpdate> ParseLine(string jsonLine)
    {
        var line = JsonLines.TryParse(jsonLine);
        var item = line?["item"];
        var itemType = JsonLines.ReadString(item, "type");
        var updates = new List<ChatResponseUpdate>();
        switch (JsonLines.ReadString(line, "type"))
        {
            case "thread.started":
                SessionId = JsonLines.ReadString(line, "thread_id");
                updates.Add(new ChatResponseUpdate { Role = ChatRole.Assistant, ConversationId = SessionId });
                break;
            case "item.started" when itemType == "mcp_tool_call":
                var call = new FunctionCallContent(JsonLines.ReadString(item, "id"), JsonLines.ReadString(item, "tool"), JsonLines.ToArguments(item!["arguments"]))
                {
                    InformationalOnly = true,
                };
                updates.Add(Update(call));
                break;
            case "item.completed" when itemType == "mcp_tool_call":
                updates.Add(Update(new FunctionResultContent(JsonLines.ReadString(item, "id"), ToolResultText(item!))));
                break;
            case "item.completed" when itemType == "agent_message":
                // 도구 호출 앞뒤의 메시지가 한 답으로 이어 붙으므로 문단을 나눈다.
                updates.Add(Update(new TextContent((hasText ? "\n\n" : "") + JsonLines.ReadString(item, "text"))));
                hasText = true;
                break;
            case "turn.completed":
                IsFinished = true;
                if (line!["usage"] is JsonObject usage)
                {
                    var details = new UsageDetails
                    {
                        InputTokenCount = JsonLines.ReadNumber(usage, "input_tokens"),
                        CachedInputTokenCount = JsonLines.ReadNumber(usage, "cached_input_tokens"),
                        OutputTokenCount = JsonLines.ReadNumber(usage, "output_tokens"),
                    };
                    updates.Add(Update(new UsageContent(details)));
                }
                break;
            case "turn.failed":
                IsFinished = true;
                ErrorMessage = JsonLines.ReadString(line!["error"], "message");
                break;
        }
        return updates;
    }

    private ChatResponseUpdate Update(AIContent content)
        => new(ChatRole.Assistant, [content]) { ConversationId = SessionId };

    private static string ToolResultText(JsonNode item)
    {
        if (item["error"] is JsonObject error)
        {
            return JsonLines.ReadString(error, "message");
        }
        var text = new StringBuilder();
        if (item["result"]?["content"] is JsonArray parts)
        {
            foreach (var part in parts)
            {
                text.Append(JsonLines.ReadString(part, "text"));
            }
        }
        return text.ToString();
    }
}
