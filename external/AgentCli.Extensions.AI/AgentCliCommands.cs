using System.Diagnostics;

namespace AgentCli.Extensions.AI;

internal static class AgentCliCommands
{
    public static async Task<AgentCliStatus> GetStatusAsync(Func<string> findExecutable, string[] loginStatusArguments, IReadOnlyDictionary<string, string?> environmentVariables, CancellationToken cancellationToken)
    {
        string executablePath;
        try
        {
            executablePath = findExecutable();
        }
        catch (AgentCliNotFoundException)
        {
            return new AgentCliStatus(false, null, false);
        }
        var (_, versionLines) = await CliProcess.RunAsync(executablePath, ["--version"], null, environmentVariables, cancellationToken);
        var (loginExitCode, _) = await CliProcess.RunAsync(executablePath, loginStatusArguments, null, environmentVariables, cancellationToken);
        return new AgentCliStatus(true, versionLines.Count > 0 ? versionLines[0].Trim() : null, loginExitCode == 0);
    }

    public static void OpenLoginWindow(string executablePath, string[] loginArguments)
    {
        if (!OperatingSystem.IsWindows())
        {
            var directStart = new ProcessStartInfo(executablePath) { UseShellExecute = false };
            foreach (var argument in loginArguments)
            {
                directStart.ArgumentList.Add(argument);
            }
            Process.Start(directStart)?.Dispose();
            return;
        }
        // 로그인은 브라우저·키 입력이 필요해서 사용자가 볼 수 있는 콘솔 창에서 실행한다.
        var consoleStart = new ProcessStartInfo("cmd.exe") { UseShellExecute = true };
        consoleStart.ArgumentList.Add("/k");
        consoleStart.ArgumentList.Add(executablePath);
        foreach (var argument in loginArguments)
        {
            consoleStart.ArgumentList.Add(argument);
        }
        Process.Start(consoleStart)?.Dispose();
    }
}
