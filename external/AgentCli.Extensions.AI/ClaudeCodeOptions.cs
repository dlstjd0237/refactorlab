namespace AgentCli.Extensions.AI;

public sealed class ClaudeCodeOptions
{
    /// <summary>Path to claude(.exe). When empty, the npm install folder and PATH are searched.</summary>
    public string? ExecutablePath { get; set; }

    public string? WorkingDirectory { get; set; }

    /// <summary>Lets Claude Code use its own read-only tools (file read, search). Edits and shell commands stay blocked because nothing can approve them. Off by default.</summary>
    public bool AllowBuiltInTools { get; set; }

    public IDictionary<string, string> EnvironmentVariables { get; set; } = new Dictionary<string, string>();
}
