using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

internal static class ClaudeCodeArguments
{
    public static List<string> Build(ClaudeCodeOptions options, ChatOptions? chatOptions, string? instructionsFilePath, string? mcpConfigPath)
    {
        List<string> arguments =
        [
            "-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--include-partial-messages",
            "--permission-mode", "dontAsk",
            "--strict-mcp-config",
            // 작업 폴더의 .claude/settings.json에 든 hook 명령이 실행되지 않게 설정 파일을 하나도 읽지 않는다.
            "--setting-sources", "",
        ];
        if (!options.AllowBuiltInTools)
        {
            arguments.AddRange(["--tools", ""]);
        }
        if (mcpConfigPath != null)
        {
            arguments.AddRange(["--mcp-config", mcpConfigPath, "--allowedTools", "mcp__" + ClaudeCodeOutputParser.ToolServerName]);
        }
        if (chatOptions?.ConversationId != null)
        {
            arguments.AddRange(["--resume", SessionIds.Check(chatOptions.ConversationId)]);
        }
        if (chatOptions?.ModelId != null)
        {
            arguments.AddRange(["--model", chatOptions.ModelId]);
        }
        var effort = EffortNames.From(chatOptions);
        if (effort != null)
        {
            arguments.AddRange(["--effort", effort]);
        }
        if (instructionsFilePath != null)
        {
            arguments.AddRange(["--append-system-prompt-file", instructionsFilePath]);
        }
        return arguments;
    }
}
