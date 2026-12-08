namespace AgentCli.Extensions.AI;

public sealed class CodexOptions
{
    /// <summary>Path to codex(.exe). When empty, the npm install folder and PATH are searched.</summary>
    public string? ExecutablePath { get; set; }

    public string? WorkingDirectory { get; set; }

    /// <summary>Lets Codex use its own read-only tools and the user's config. Codex always runs in a read-only sandbox, so edits and shell commands stay blocked. Off by default.</summary>
    public bool AllowBuiltInTools { get; set; }

    public IDictionary<string, string> EnvironmentVariables { get; set; } = new Dictionary<string, string>();
}
