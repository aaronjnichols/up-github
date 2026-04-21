using System.Diagnostics;

namespace UnifiedPlatform.WorktreeManager;

internal sealed record ExternalToolLaunchSpec(
    string FileName,
    IReadOnlyList<string> Arguments,
    string? WorkingDirectory = null,
    bool UseShellExecute = true)
{
    public ProcessStartInfo ToProcessStartInfo()
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = FileName,
            UseShellExecute = UseShellExecute,
        };

        if (!string.IsNullOrWhiteSpace(WorkingDirectory))
        {
            startInfo.WorkingDirectory = WorkingDirectory;
        }

        foreach (var argument in Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }
}

internal static class ExternalToolLaunchBuilder
{
    public static ExternalToolLaunchSpec Build(ManagedInstanceRecord instance, OpenTarget target, bool windowsTerminalAvailable)
        => target switch
        {
            OpenTarget.Browser => new ExternalToolLaunchSpec(
                $"http://localhost:{instance.Ports.ClientPort}",
                []),
            OpenTarget.Shell => new ExternalToolLaunchSpec(
                ToolExecutables.PowerShell,
                [],
                instance.WorktreePath),
            OpenTarget.Explorer => new ExternalToolLaunchSpec(
                "explorer.exe",
                [instance.WorktreePath]),
            OpenTarget.VsCode => new ExternalToolLaunchSpec(
                "code",
                [GetVsCodeOpenPath(instance)]),
            OpenTarget.VisualStudio => new ExternalToolLaunchSpec(
                "devenv.exe",
                [Path.Combine(instance.WorktreePath, "server", "UnifiedPlatform.sln")]),
            _ => throw new InvalidOperationException($"Unknown open target: {target}"),
        };

    private static string GetVsCodeOpenPath(ManagedInstanceRecord instance)
    {
        var workspacePath = Path.Combine(instance.WorktreePath, "Atwell.UnifiedPlatform.code-workspace");
        return File.Exists(workspacePath) ? workspacePath : instance.WorktreePath;
    }

    private static string EscapeForSingleQuotedPowerShell(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value
            .Replace("'", "''", StringComparison.Ordinal)
            .Replace("\0", string.Empty, StringComparison.Ordinal);
    }
}

internal static class ExecutableLocator
{
    public static bool IsAvailable(string executable)
    {
        if (string.IsNullOrWhiteSpace(executable))
        {
            return false;
        }

        if (Path.IsPathRooted(executable))
        {
            return File.Exists(executable);
        }

        var pathValue = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathValue))
        {
            return false;
        }

        foreach (var directory in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                continue;
            }

            if (Path.HasExtension(executable))
            {
                if (File.Exists(Path.Combine(directory, executable)))
                {
                    return true;
                }

                continue;
            }

            foreach (var candidate in GetExecutableCandidates(executable))
            {
                if (File.Exists(Path.Combine(directory, candidate)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static IEnumerable<string> GetExecutableCandidates(string executable)
    {
        yield return executable;

        if (!OperatingSystem.IsWindows())
        {
            yield break;
        }

        var pathExt = Environment.GetEnvironmentVariable("PATHEXT");
        var extensions = string.IsNullOrWhiteSpace(pathExt)
            ? [".COM", ".EXE", ".BAT", ".CMD"]
            : pathExt.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var extension in extensions)
        {
            yield return executable + extension;
        }
    }
}
