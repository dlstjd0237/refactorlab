using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Channels;

namespace AgentCli.Extensions.AI;

internal sealed class CliProcess : IAsyncDisposable
{
    private const int StandardErrorTailLineCount = 20;

    // CLI가 띄운 자식 프로세스가 출력 파이프를 물려받아 계속 열어 두면 끝까지 읽기를 기다리지 않는다.
    private static readonly TimeSpan ReaderGracePeriod = TimeSpan.FromSeconds(2);

    public static readonly TimeSpan SessionSaveGracePeriod = TimeSpan.FromSeconds(2);

    private readonly Process process;
    private readonly Channel<string> outputLines = Channel.CreateUnbounded<string>();
    private readonly Queue<string> standardErrorLines = new();
    private readonly Task readingOutput;
    private readonly Task readingStandardError;

    private CliProcess(Process process)
    {
        this.process = process;
        readingOutput = ReadOutputAsync();
        readingStandardError = ReadStandardErrorAsync();
    }

    // environmentVariables 값이 null이면 상속된 환경에서 그 변수를 지운다.
    public static CliProcess Start(string executablePath, IReadOnlyList<string> arguments, string? workingDirectory, IReadOnlyDictionary<string, string?> environmentVariables)
    {
        var startInfo = new ProcessStartInfo(executablePath)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        if (workingDirectory != null)
        {
            startInfo.WorkingDirectory = workingDirectory;
        }
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }
        foreach (var (name, value) in environmentVariables)
        {
            if (value == null)
            {
                startInfo.Environment.Remove(name);
            }
            else
            {
                startInfo.Environment[name] = value;
            }
        }
        try
        {
            var process = Process.Start(startInfo) ?? throw new AgentCliException($"Could not start {executablePath}");
            return new CliProcess(process);
        }
        catch (Win32Exception exception)
        {
            throw new AgentCliException($"Could not start {executablePath}: {exception.Message}", innerException: exception);
        }
    }

    public static async Task<(int ExitCode, List<string> OutputLines)> RunAsync(string executablePath, IReadOnlyList<string> arguments, string? input, IReadOnlyDictionary<string, string?> environmentVariables, CancellationToken cancellationToken)
    {
        await using var process = Start(executablePath, arguments, null, environmentVariables);
        await process.WriteInputAsync(input ?? "");
        var outputLines = new List<string>();
        await foreach (var line in process.ReadOutputLinesAsync(cancellationToken))
        {
            outputLines.Add(line);
        }
        return (await process.WaitForExitAsync(), outputLines);
    }

    public string StandardErrorTail
    {
        get
        {
            lock (standardErrorLines)
            {
                return string.Join('\n', standardErrorLines);
            }
        }
    }

    public async Task WriteInputAsync(string text)
    {
        try
        {
            await process.StandardInput.WriteAsync(text);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // CLI가 입력을 읽기 전에 끝났다. 원인은 종료 코드와 오류 출력이 알려 준다.
        }
    }

    public async IAsyncEnumerable<string> ReadOutputLinesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var killOnCancel = cancellationToken.Register(Kill);
        await foreach (var line in outputLines.Reader.ReadAllAsync(cancellationToken))
        {
            yield return line;
        }
    }

    public async Task<int> WaitForExitAsync()
    {
        await process.WaitForExitAsync();
        await WaitForReadersAsync();
        return process.ExitCode;
    }

    /// <summary>Gives the CLI a moment to save its session after the final event, then returns either way.</summary>
    public Task WaitForExitAsync(TimeSpan timeout) => Task.WhenAny(process.WaitForExitAsync(), Task.Delay(timeout));

    public async ValueTask DisposeAsync()
    {
        Kill();
        await WaitForReadersAsync();
        process.Dispose();
    }

    private Task WaitForReadersAsync() => Task.WhenAny(Task.WhenAll(readingOutput, readingStandardError), Task.Delay(ReaderGracePeriod));

    private void Kill()
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or AggregateException)
        {
            // 이미 끝났거나 자식 프로세스 일부를 끝내지 못한 경우다. 종료는 최선을 다하는 것으로 충분하다.
        }
    }

    private async Task ReadOutputAsync()
    {
        while (await process.StandardOutput.ReadLineAsync() is { } line)
        {
            outputLines.Writer.TryWrite(line);
        }
        outputLines.Writer.TryComplete();
    }

    private async Task ReadStandardErrorAsync()
    {
        while (await process.StandardError.ReadLineAsync() is { } line)
        {
            lock (standardErrorLines)
            {
                standardErrorLines.Enqueue(line);
                if (standardErrorLines.Count > StandardErrorTailLineCount)
                {
                    standardErrorLines.Dequeue();
                }
            }
        }
    }
}
