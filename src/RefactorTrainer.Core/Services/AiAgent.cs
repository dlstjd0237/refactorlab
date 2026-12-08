using AgentCli.Extensions.AI;
using Microsoft.Extensions.AI;
using RefactorTrainer.Core.Localization;

namespace RefactorTrainer.Core.Services;

/// <summary>사용자가 로그인한 구독 CLI(Claude Code·Codex) 하나.</summary>
public sealed class AiAgent
{
    public const string Claude = "claude";
    public const string Codex = "codex";

    /// <summary>화면에 보일 이름(지금 언어).</summary>
    public static IReadOnlyDictionary<string, string> Names =>
        new Dictionary<string, string> { [Claude] = Loc.T("agent.name.claude"), [Codex] = Loc.T("agent.name.codex") };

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
        AgentCliNotFoundException notFound => Loc.T("agent.error.notFound", notFound.ExecutableName),
        AgentCliLoginRequiredException => Loc.T("agent.error.loginRequired"),
        AgentCliException { IsUsageLimit: true } => Loc.T("agent.error.usageLimit"),
        _ => ex.Message,
    };
}
