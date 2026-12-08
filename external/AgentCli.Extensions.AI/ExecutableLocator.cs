namespace AgentCli.Extensions.AI;

internal static class ExecutableLocator
{
    public static string FileName(string executableName) => OperatingSystem.IsWindows() ? executableName + ".exe" : executableName;

    // npm이 만드는 .cmd 래퍼는 cmd.exe가 인자를 다시 해석해서 JSON·빈 인자가 깨지고 명령 주입까지 가능하다.
    // 그래서 PATH 폴더마다 실제 실행 파일과, 그 폴더에 npm으로 설치된 패키지 안의 실행 파일만 찾는다.
    public static string Find(string executableName, string? configuredPath, IReadOnlyList<string> npmPackageExecutables, string pathVariable)
    {
        if (configuredPath != null)
        {
            var extension = Path.GetExtension(configuredPath);
            if (OperatingSystem.IsWindows() && (extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase) || extension.Equals(".bat", StringComparison.OrdinalIgnoreCase)))
            {
                var npmFolder = Path.GetDirectoryName(configuredPath) ?? "";
                throw new AgentCliException($"ExecutablePath must be the real executable, not the npm .cmd/.bat wrapper ({configuredPath}). Look under {Path.Combine(npmFolder, "node_modules")} for {FileName(executableName)}.");
            }
            if (File.Exists(configuredPath))
            {
                return configuredPath;
            }
            throw new AgentCliNotFoundException(executableName, [configuredPath]);
        }

        var searchedLocations = new List<string>();
        foreach (var folder in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmedFolder = folder.Trim('"');
            var candidate = Path.Combine(trimmedFolder, FileName(executableName));
            if (File.Exists(candidate))
            {
                return candidate;
            }
            foreach (var npmPackageExecutable in npmPackageExecutables)
            {
                candidate = Path.Combine(trimmedFolder, npmPackageExecutable);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            searchedLocations.Add(trimmedFolder);
        }
        throw new AgentCliNotFoundException(executableName, searchedLocations);
    }

    /// <summary>PATH plus the usual install folders that are often missing from PATH in GUI apps.</summary>
    public static string SearchPath(params string[] extraFolders)
    {
        var folders = new List<string> { Environment.GetEnvironmentVariable("PATH") ?? "" };
        folders.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm"));
        folders.AddRange(extraFolders);
        return string.Join(Path.PathSeparator, folders);
    }
}
