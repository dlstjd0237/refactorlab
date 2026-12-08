using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

/// <summary>Runs the Claude Code CLI the user is signed in to, as an <see cref="IChatClient"/>.</summary>
public sealed class ClaudeCodeChatClient : IChatClient
{
    private const string ExecutableName = "claude";

    private readonly ClaudeCodeOptions clientOptions;

    public ClaudeCodeChatClient(ClaudeCodeOptions? options = null)
    {
        clientOptions = options ?? new ClaudeCodeOptions();
    }

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        => await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var executablePath = FindExecutable();
        var prompt = PromptBuilder.Build(messages, options);
        var tools = ToolFunctions.From(options);
        ToolServer? toolServer = null;
        DirectoryInfo? requestFolder = null;
        try
        {
            string? mcpConfigPath = null;
            string? instructionsPath = null;
            if (tools.Count > 0 || prompt.Instructions != null)
            {
                // 토큰이 든 설정 파일을 다른 사용자가 못 읽게 본인만 접근하는 임시 폴더에 둔다.
                requestFolder = Directory.CreateTempSubdirectory("agent-cli-");
            }
            if (tools.Count > 0)
            {
                toolServer = await ToolServer.StartAsync(tools, cancellationToken);
                mcpConfigPath = Path.Combine(requestFolder!.FullName, "mcp.json");
                File.WriteAllText(mcpConfigPath, McpConfiguration(toolServer));
            }
            if (prompt.Instructions != null)
            {
                // 명령줄 길이 제한(Windows 32,767자)을 피하려고 지시문은 파일로 넘긴다.
                instructionsPath = Path.Combine(requestFolder!.FullName, "instructions.txt");
                File.WriteAllText(instructionsPath, prompt.Instructions);
            }
            var arguments = ClaudeCodeArguments.Build(clientOptions, options, instructionsPath, mcpConfigPath);
            await using var process = CliProcess.Start(executablePath, arguments, clientOptions.WorkingDirectory, ChildEnvironment());
            await process.WriteInputAsync(UserMessageLine(prompt));

            var parser = new ClaudeCodeOutputParser();
            await foreach (var line in process.ReadOutputLinesAsync(cancellationToken))
            {
                foreach (var update in parser.ParseLine(line))
                {
                    yield return update;
                }
                if (parser.IsFinished)
                {
                    break;
                }
            }
            if (parser.IsFinished)
            {
                await process.WaitForExitAsync(CliProcess.SessionSaveGracePeriod);
            }
            if (parser.ErrorCode == "authentication_failed")
            {
                throw new AgentCliLoginRequiredException(parser.ErrorMessage ?? "Claude Code is not signed in. Run `claude auth login`.");
            }
            if (parser.ErrorMessage != null)
            {
                throw new AgentCliException(parser.ErrorMessage, null, process.StandardErrorTail)
                {
                    IsUsageLimit = parser.ErrorCode?.Contains("rate_limit", StringComparison.Ordinal) == true,
                };
            }
            if (!parser.IsFinished)
            {
                throw new AgentCliException("Claude Code ended without an answer.", await process.WaitForExitAsync(), process.StandardErrorTail);
            }
        }
        finally
        {
            if (toolServer != null)
            {
                await toolServer.DisposeAsync();
            }
            try
            {
                requestFolder?.Delete(recursive: true);
            }
            catch (IOException)
            {
                // 백신 등이 잠깐 잡고 있으면 임시 폴더가 남지만, 받은 답을 오류로 바꿀 이유는 아니다.
            }
        }
    }

    public Task<AgentCliStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        => AgentCliCommands.GetStatusAsync(FindExecutable, ["auth", "status"], ChildEnvironment(), cancellationToken);

    public void OpenLoginWindow() => AgentCliCommands.OpenLoginWindow(FindExecutable(), ["auth", "login"]);

    /// <summary>Asks the CLI for its model list without sending a question, so no usage is spent.</summary>
    public async Task<IReadOnlyList<AgentModel>> GetModelsAsync(CancellationToken cancellationToken = default)
    {
        string[] arguments = ["-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--tools", "", "--setting-sources", "", "--strict-mcp-config"];
        var input = ClaudeCodeModelReader.ModelsRequest + "\n" + ClaudeCodeModelReader.SettingsRequest + "\n";
        var (_, outputLines) = await CliProcess.RunAsync(FindExecutable(), arguments, input, ChildEnvironment(), cancellationToken);
        return ClaudeCodeModelReader.Read(outputLines);
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        if (serviceKey != null)
        {
            return null;
        }
        if (serviceType == typeof(ChatClientMetadata))
        {
            return new ChatClientMetadata("claude-code");
        }
        return serviceType.IsInstanceOfType(this) ? this : null;
    }

    public void Dispose()
    {
    }

    internal string FindExecutable()
    {
        var npmPackageExecutable = Path.Combine("node_modules", "@anthropic-ai", "claude-code", "bin", ExecutableLocator.FileName(ExecutableName));
        var nativeInstallFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin");
        return ExecutableLocator.Find(ExecutableName, clientOptions.ExecutablePath, [npmPackageExecutable], ExecutableLocator.SearchPath(nativeInstallFolder));
    }

    // 상속된 API 키가 있으면 Claude Code가 구독 대신 API 키로 청구하므로, 옵션에 직접 넣었을 때만 넘긴다.
    private Dictionary<string, string?> ChildEnvironment()
    {
        var environment = new Dictionary<string, string?> { ["ANTHROPIC_API_KEY"] = null, ["ANTHROPIC_AUTH_TOKEN"] = null };
        foreach (var (name, value) in clientOptions.EnvironmentVariables)
        {
            environment[name] = value;
        }
        return environment;
    }

    private static string UserMessageLine(Prompt prompt)
    {
        JsonNode content = prompt.Text;
        if (prompt.Images.Count > 0)
        {
            var blocks = new JsonArray();
            foreach (var image in prompt.Images)
            {
                blocks.Add(new JsonObject
                {
                    ["type"] = "image",
                    ["source"] = new JsonObject { ["type"] = "base64", ["media_type"] = image.MediaType.ToLowerInvariant(), ["data"] = Convert.ToBase64String(image.Data.Span) },
                });
            }
            blocks.Add(new JsonObject { ["type"] = "text", ["text"] = prompt.Text });
            content = blocks;
        }
        var message = new JsonObject
        {
            ["type"] = "user",
            ["message"] = new JsonObject { ["role"] = "user", ["content"] = content },
        };
        return message.ToJsonString() + "\n";
    }

    private static string McpConfiguration(ToolServer toolServer)
    {
        var configuration = new JsonObject
        {
            ["mcpServers"] = new JsonObject
            {
                [ClaudeCodeOutputParser.ToolServerName] = new JsonObject
                {
                    ["type"] = "http",
                    ["url"] = toolServer.Url.ToString(),
                    ["headers"] = new JsonObject { ["Authorization"] = "Bearer " + toolServer.Token },
                },
            },
        };
        return configuration.ToJsonString();
    }
}
