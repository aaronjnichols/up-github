using Terminal.Gui;

namespace UnifiedPlatform.WorktreeManager;

public static class TerminalGuiKeyNormalizer
{
    public static string Normalize(Key key)
    {
        if (Matches(key, Key.Tab))
        {
            return "Tab";
        }

        if (Matches(key, Key.Tab.WithShift) || Matches(key, Key.Backspace.WithShift))
        {
            return "Shift+Tab";
        }

        if (Matches(key, Key.Enter))
        {
            return "Enter";
        }

        if (Matches(key, Key.D1))
        {
            return "1";
        }

        if (Matches(key, Key.D2))
        {
            return "2";
        }

        if (Matches(key, Key.D3))
        {
            return "3";
        }

        if (Matches(key, Key.D4))
        {
            return "4";
        }

        var rune = key.NoAlt.NoCtrl.AsRune;
        if (rune.Value != 0)
        {
            return char.ToLowerInvariant((char)rune.Value).ToString();
        }

        return string.Empty;
    }

    private static bool Matches(Key input, Key expected)
        => input.KeyCode == expected.KeyCode
            && input.IsAlt == expected.IsAlt
            && input.IsCtrl == expected.IsCtrl
            && input.IsShift == expected.IsShift;
}

internal static class TerminalGuiCommandMap
{
    private const int CustomCommandBase = 5000;

    private static readonly IReadOnlyDictionary<WorktreeCommand, Command> Map = new Dictionary<WorktreeCommand, Command>
    {
        [WorktreeCommand.FocusInstancesPanel] = (Command)(CustomCommandBase + 1),
        [WorktreeCommand.FocusDetailsPanel] = (Command)(CustomCommandBase + 2),
        [WorktreeCommand.FocusProcessesPanel] = (Command)(CustomCommandBase + 3),
        [WorktreeCommand.FocusLogsPanel] = (Command)(CustomCommandBase + 4),
        [WorktreeCommand.FocusNextPanel] = (Command)(CustomCommandBase + 5),
        [WorktreeCommand.FocusPreviousPanel] = (Command)(CustomCommandBase + 6),
        [WorktreeCommand.ShowCommandPalette] = (Command)(CustomCommandBase + 7),
        [WorktreeCommand.ShowHelp] = (Command)(CustomCommandBase + 8),
        [WorktreeCommand.Refresh] = Command.Refresh,
        [WorktreeCommand.Quit] = Command.Quit,
        [WorktreeCommand.Create] = (Command)(CustomCommandBase + 9),
        [WorktreeCommand.Adopt] = (Command)(CustomCommandBase + 10),
        [WorktreeCommand.Start] = (Command)(CustomCommandBase + 11),
        [WorktreeCommand.Stop] = (Command)(CustomCommandBase + 12),
        [WorktreeCommand.Remove] = (Command)(CustomCommandBase + 13),
        [WorktreeCommand.FetchPull] = (Command)(CustomCommandBase + 14),
        [WorktreeCommand.RebuildDatabase] = (Command)(CustomCommandBase + 15),
        [WorktreeCommand.CycleLogs] = (Command)(CustomCommandBase + 16),
        [WorktreeCommand.Open] = Command.Open,
        [WorktreeCommand.Doctor] = (Command)(CustomCommandBase + 17),
        [WorktreeCommand.Themes] = (Command)(CustomCommandBase + 18),
        [WorktreeCommand.InspectLog] = (Command)(CustomCommandBase + 19),
    };

    public static Command Get(WorktreeCommand command)
        => Map[command];
}
