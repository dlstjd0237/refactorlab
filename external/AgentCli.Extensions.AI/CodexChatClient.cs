using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace AgentCli.Extensions.AI;

/// <summary>Runs the Codex CLI the user is signed in to, as an <see cref="IChatClient"/>.</summary>
public sealed class CodexChatClient : IChatClient
{
    private const string ExecutableName = "codex";

    private readonly CodexOptions clientOptions;

    public CodexChatClient(CodexOptions? options = null)
    {
        clientOptions = options ?? new CodexOptions();
    }

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        => await GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var executablePath = FindExecutable();
        var prompt = PromptBuilder.Build(messages, options);
        var tools = ToolFunctions.From(options);
        ToolServer? toolServer = null;
        DirectoryInfo? imageFolder = null;
        try
        {
            var imagePaths = new List<string>();
            if (prompt.Images.Count > 0)
            {
                imageFolder = Directory.CreateTempSubdirectory("agent-cli-");
                foreach (var image in prompt.Images)
                {
                    var imagePath = Path.Combine(imageFolder.FullName, $"image{imagePaths.Count + 1}{Prompt.FileExtension(image.MediaType.ToLowerInvariant())}");
                    await File.WriteAllBytesAsync(imagePath, image.Data.ToArray(), cancellationToken);
                    imagePaths.Add(imagePath);
                }
            }
            var environmentVariables = ChildEnvironment();
            if (tools.Count > 0)
            {
                toolServer = await ToolServer.StartAsync(tools, cancellationToken);
                environmentVariables[CodexArguments.TokenVariableName] = toolServer.Token;
            }
            var arguments = CodexArguments.Build(clientOptions, options, prompt, toolServer?.Url, imagePaths);
            await using var process = CliProcess.Start(executablePath, arguments, clientOptions.WorkingDirectory, environmentVariables);
            await process.WriteInputAsync(prompt.Text);

            var parser = new CodexOutputParser();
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
            if (parser.ErrorMessage != null)
            {
                if (parser.ErrorMessage.Contains("401 Unauthorized", StringComparison.Ordinal))
                {
                    throw new AgentCliLoginRequiredException("Codex is not signed in. Run `codex login`. " + parser.ErrorMessage);
                }
                throw new AgentCliException(parser.ErrorMessage, null, process.StandardErrorTail)
                {
                    IsUsageLimit = parser.ErrorMessage.Contains("usage limit", StringComparison.OrdinalIgnoreCase),
                };
            }
            if (!parser.IsFinished)
            {
                throw new AgentCliException("Codex ended without an answer.", await process.WaitForExitAsync(), process.StandardErrorTail);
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
                imageFolder?.Delete(recursive: true);
            }
            catch (IOException)
            {
                // 백신 등이 잠깐 잡고 있으면 임시 그림이 남지만, 받은 답을 오류로 바꿀 이유는 아니다.
            }
        }
    }

    public Task<AgentCliStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        => AgentCliCommands.GetStatusAsync(FindExecutable, ["login", "status"], ChildEnvironment(), cancellationToken);

    public void OpenLoginWindow() => AgentCliCommands.OpenLoginWindow(FindExecutable(), ["login"]);

    /// <summary>Reads the model list with <c>codex debug models</c>, which needs no sign-in.</summary>
    public async Task<IReadOnlyList<AgentModel>> GetModelsAsync(CancellationToken cancellationToken = default)
    {
        var (_, outputLines) = await CliProcess.RunAsync(FindExecutable(), ["debug", "models"], null, ChildEnvironment(), cancellationToken);
        return CodexModelReader.Read(string.Join('\n', outputLines));
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        if (serviceKey != null)
        {
            return null;
        }
        if (serviceType == typeof(ChatClientMetadata))
        {
            return new ChatClientMetadata("codex");
        }
        return serviceType.IsInstanceOfType(this) ? this : null;
    }

    public void Dispose()
    {
    }

    internal string FindExecutable()
    {
        var npmPlatformPackages = Path.Combine("node_modules", "@openai", "codex", "node_modules", "@openai");
        var fileName = ExecutableLocator.FileName(ExecutableName);
        string[] npmPackageExecutables =
        [
            Path.Combine(npmPlatformPackages, "codex-win32-x64", "vendor", "x86_64-pc-windows-msvc", "bin", fileName),
            Path.Combine(npmPlatformPackages, "codex-win32-arm64", "vendor", "aarch64-pc-windows-msvc", "bin", fileName),
        ];
        return ExecutableLocator.Find(ExecutableName, clientOptions.ExecutablePath, npmPackageExecutables, ExecutableLocator.SearchPath());
    }

    private Dictionary<string, string?> ChildEnvironment()
    {
        // 상속된 API 키가 있으면 Codex가 ChatGPT 로그인 대신 API 키로 청구하므로, 옵션에 직접 넣었을 때만 넘긴다.
        var environment = new Dictionary<string, string?> { ["CODEX_API_KEY"] = null };
        foreach (var (name, value) in clientOptions.EnvironmentVariables)
        {
            environment[name] = value;
        }
        return environment;
    }
}
