namespace AgentCli.Extensions.AI;

public class AgentCliException : Exception
{
    public AgentCliException(string message, int? exitCode = null, string standardErrorTail = "", Exception? innerException = null)
        : base(standardErrorTail == "" ? message : message + Environment.NewLine + standardErrorTail, innerException)
    {
        ExitCode = exitCode;
        StandardErrorTail = standardErrorTail;
    }

    public int? ExitCode { get; }

    public string StandardErrorTail { get; }

    public bool IsUsageLimit { get; init; }
}

public sealed class AgentCliNotFoundException : AgentCliException
{
    public AgentCliNotFoundException(string executableName, IReadOnlyList<string> searchedLocations)
        : base($"Could not find the {executableName} CLI. Install it and sign in, or set ExecutablePath. Searched: {string.Join(", ", searchedLocations)}")
    {
        ExecutableName = executableName;
        SearchedLocations = searchedLocations;
    }

    public string ExecutableName { get; }

    public IReadOnlyList<string> SearchedLocations { get; }
}

public sealed class AgentCliLoginRequiredException : AgentCliException
{
    public AgentCliLoginRequiredException(string message)
        : base(message)
    {
    }
}
