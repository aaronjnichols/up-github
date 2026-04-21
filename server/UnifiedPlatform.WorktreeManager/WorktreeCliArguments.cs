namespace UnifiedPlatform.WorktreeManager;

public static class WorktreeCliArguments
{
    public static string[] Normalize(string[] args)
        => Normalize(args, WindowsConsoleBootstrap.RequiresInteractiveTerminal());

    internal static string[] Normalize(string[] args, bool requiresInteractiveTerminal)
    {
        if (args.Length != 0)
        {
            return args;
        }

        return requiresInteractiveTerminal
            ? ["snapshot"]
            : ["tui"];
    }
}
