using AgentCli.Extensions.AI;
using Microsoft.Extensions.AI;

namespace RefactorTrainer.Core.Services;

/// <summary>사용자가 로그인한 구독 CLI(Claude Code·Codex) 하나.</summary>
public sealed class AiAgent
{
    public const string Claude = "claude";
    public const string Codex = "codex";

    public static IReadOnlyDictionary<string, string> Names { get; } =
        new Dictionary<string, string> { [Claude] = "Claude Code (Claude 구독)", [Codex] = "Codex (ChatGPT 구독)" };

    private readonly Func<CancellationToken, Task<AgentCliStatus>> _getStatus;
    private readonly Func<CancellationToken, Task<IReadOnlyList<AgentModel>>> _getModels;
    private readonly Action _openLoginWindow;

    private AiAgent(IChatClient chat, Func<CancellationToken, Task<AgentCliStatus>> getStatus,
        Func<CancellationToken, Task<IReadOnlyList<AgentModel>>> getModels, Action openLoginWindow)
    {
        Chat = chat;
        _getStatus = getStatus;
        _getModels = getModels;
        _openLoginWindow = openLoginWindow;
    }

    public IChatClient Chat { get; }

    public static AiAgent Create(string agent)
    {
        // CLI 가 사용자 파일을 읽지 않도록 빈 작업 폴더에서 돌린다.
        var workFolder = Path.Combine(AppSettings.ConfigDirectory, "ai-work");
        Directory.CreateDirectory(workFolder);

        if (agent == Codex)
        {
            var codex = new CodexChatClient(new CodexOptions { WorkingDirectory = workFolder });
            return new AiAgent(codex, codex.GetStatusAsync, codex.GetModelsAsync, codex.OpenLoginWindow);
        }

        var claude = new ClaudeCodeChatClient(new ClaudeCodeOptions { WorkingDirectory = workFolder });
        return new AiAgent(claude, claude.GetStatusAsync, claude.GetModelsAsync, claude.OpenLoginWindow);
    }

    public Task<AgentCliStatus> GetStatusAsync(CancellationToken ct = default) => _getStatus(ct);

    public Task<IReadOnlyList<AgentModel>> GetModelsAsync(CancellationToken ct = default) => _getModels(ct);

    public void OpenLoginWindow() => _openLoginWindow();

    public static string DescribeError(Exception ex) => ex switch
    {
        AgentCliNotFoundException notFound => $"{notFound.ExecutableName} CLI 를 찾지 못했습니다. 설치하고 로그인한 뒤 다시 시도하세요.",
        AgentCliLoginRequiredException => "AI 로그인이 필요합니다. 설정에서 [로그인 창 열기]를 누르세요.",
        AgentCliException { IsUsageLimit: true } => "구독 사용 한도에 도달했습니다. 한도가 풀린 뒤 다시 시도하세요.",
        _ => ex.Message,
    };
}
