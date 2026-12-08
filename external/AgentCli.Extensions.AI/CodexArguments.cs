using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

internal static class CodexArguments
{
    public const string TokenVariableName = "AGENT_CLI_TOKEN";

    private static readonly JsonSerializerOptions TomlStringOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static List<string> Build(CodexOptions options, ChatOptions? chatOptions, Prompt prompt, Uri? toolServerUrl, IReadOnlyList<string>? imagePaths = null)
    {
        List<string> arguments = chatOptions?.ConversationId != null ? ["exec", "resume", SessionIds.Check(chatOptions.ConversationId)] : ["exec"];
        // approval_policy=never는 "묻지 않고 샌드박스 안에서 실행"이라, 사용자 설정과 상관없이 샌드박스를 읽기 전용으로 고정한다.
        arguments.AddRange(["--json", "--skip-git-repo-check", "-c", Setting("approval_policy", "never"), "-c", Setting("sandbox_mode", "read-only")]);
        if (!options.AllowBuiltInTools)
        {
            arguments.AddRange(["--ignore-user-config", "--disable", "shell_tool"]);
        }
        if (toolServerUrl != null)
        {
            arguments.AddRange(["-c", Setting("mcp_servers.app.url", toolServerUrl.ToString())]);
            arguments.AddRange(["-c", Setting("mcp_servers.app.bearer_token_env_var", TokenVariableName)]);
            // approval_policy=never 아래에서는 승인 모드를 따로 주지 않으면 Codex가 MCP 도구 호출을 거절한다.
            arguments.AddRange(["-c", Setting("mcp_servers.app.default_tools_approval_mode", "approve")]);
        }
        if (chatOptions?.ModelId != null)
        {
            arguments.AddRange(["-m", chatOptions.ModelId]);
        }
        var effort = EffortNames.From(chatOptions);
        if (effort != null)
        {
            arguments.AddRange(["-c", Setting("model_reasoning_effort", effort)]);
        }
        if (prompt.Instructions != null)
        {
            arguments.AddRange(["-c", Setting("developer_instructions", prompt.Instructions)]);
        }
        foreach (var imagePath in imagePaths ?? [])
        {
            arguments.AddRange(["-i", imagePath]);
        }
        arguments.Add("-");
        return arguments;
    }

    // -c 값은 TOML로 읽히는데, JSON 문자열 표기는 그대로 올바른 TOML 기본 문자열이다.
    private static string Setting(string name, string value) => name + "=" + JsonSerializer.Serialize(value, TomlStringOptions);
}
