using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

internal sealed class ClaudeCodeOutputParser
{
    public const string ToolServerName = "app";
    private const string ToolNamePrefix = "mcp__" + ToolServerName + "__";

    public string? SessionId { get; private set; }

    public bool IsFinished { get; private set; }

    public string? ErrorMessage { get; private set; }

    public string? ErrorCode { get; private set; }

    private bool hasText;

    public IReadOnlyList<ChatResponseUpdate> ParseLine(string jsonLine)
    {
        var line = JsonLines.TryParse(jsonLine);
        var updates = new List<ChatResponseUpdate>();
        switch (JsonLines.ReadString(line, "type"))
        {
            case "system" when JsonLines.ReadString(line, "subtype") == "init":
                SessionId = JsonLines.ReadString(line, "session_id");
                updates.Add(new ChatResponseUpdate { Role = ChatRole.Assistant, ConversationId = SessionId });
                break;
            case "stream_event":
                var streamEvent = line!["event"];
                var delta = streamEvent?["delta"];
                if (JsonLines.ReadString(delta, "type") == "text_delta")
                {
                    updates.Add(Update(new TextContent(JsonLines.ReadString(delta, "text"))));
                    hasText = true;
                }
                else if (hasText && JsonLines.ReadString(streamEvent, "type") == "content_block_start"
                    && JsonLines.ReadString(streamEvent?["content_block"], "type") == "text")
                {
                    // 도구 호출 앞뒤의 글 블록이 한 답으로 이어 붙으므로 문단을 나눈다.
                    updates.Add(Update(new TextContent("\n\n")));
                }
                break;
            case "assistant":
                if (line!["error"] is JsonValue)
                {
                    ErrorCode = JsonLines.ReadString(line, "error");
                }
                foreach (var content in Contents(line["message"]?["content"]))
                {
                    if (JsonLines.ReadString(content, "type") == "tool_use")
                    {
                        var name = JsonLines.ReadString(content, "name");
                        if (name.StartsWith(ToolNamePrefix, StringComparison.Ordinal))
                        {
                            name = name[ToolNamePrefix.Length..];
                        }
                        var call = new FunctionCallContent(JsonLines.ReadString(content, "id"), name, JsonLines.ToArguments(content?["input"]))
                        {
                            InformationalOnly = true,
                        };
                        updates.Add(Update(call));
                    }
                }
                break;
            case "user":
                foreach (var content in Contents(line!["message"]?["content"]))
                {
                    if (JsonLines.ReadString(content, "type") == "tool_result")
                    {
                        updates.Add(Update(new FunctionResultContent(JsonLines.ReadString(content, "tool_use_id"), ToolResultText(content?["content"]))));
                    }
                }
                break;
            case "result":
                IsFinished = true;
                if (line!["is_error"] is JsonValue errorFlag && errorFlag.TryGetValue(out bool isError) && isError)
                {
                    ErrorMessage = JsonLines.ReadString(line, "result");
                }
                if (line["usage"] is JsonObject usage)
                {
                    var cachedInput = JsonLines.ReadNumber(usage, "cache_read_input_tokens");
                    var details = new UsageDetails
                    {
                        InputTokenCount = JsonLines.ReadNumber(usage, "input_tokens") + JsonLines.ReadNumber(usage, "cache_creation_input_tokens") + cachedInput,
                        CachedInputTokenCount = cachedInput,
                        OutputTokenCount = JsonLines.ReadNumber(usage, "output_tokens"),
                    };
                    updates.Add(Update(new UsageContent(details)));
                }
                break;
        }
        return updates;
    }

    private ChatResponseUpdate Update(AIContent content)
        => new(ChatRole.Assistant, [content]) { ConversationId = SessionId };

    private static JsonArray Contents(JsonNode? node) => node as JsonArray ?? [];

    private static string ToolResultText(JsonNode? content)
    {
        if (content is not JsonArray parts)
        {
            return content?.ToString() ?? "";
        }
        var text = new StringBuilder();
        foreach (var part in parts)
        {
            text.Append(JsonLines.ReadString(part, "text"));
        }
        return text.ToString();
    }
}
