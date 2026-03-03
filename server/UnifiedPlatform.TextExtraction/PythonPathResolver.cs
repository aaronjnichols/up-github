internal static class PythonPathResolver
{
    public static string? Resolve(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath) && File.Exists(explicitPath))
        {
            return explicitPath;
        }

        var fromPath = FindFromPathEnvironment();
        if (!string.IsNullOrWhiteSpace(fromPath))
        {
            return fromPath;
        }

        var fromVenv = FindFromNearbyVenv();
        if (!string.IsNullOrWhiteSpace(fromVenv))
        {
            return fromVenv;
        }

        return null;
    }

    private static string? FindFromPathEnvironment()
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathEnv))
        {
            return null;
        }

        foreach (var entry in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pythonExe = Path.Combine(entry, "python.exe");
            if (File.Exists(pythonExe))
            {
                return pythonExe;
            }
        }

        return null;
    }

    private static string? FindFromNearbyVenv()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());

        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, ".venv", "Scripts", "python.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        return null;
    }
}
