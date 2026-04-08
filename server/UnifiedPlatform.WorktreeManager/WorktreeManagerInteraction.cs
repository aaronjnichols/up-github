namespace UnifiedPlatform.WorktreeManager;

public enum PanelId
{
    Instances = 1,
    Details = 2,
    Processes = 3,
    Logs = 4,
}

public enum WorktreeCommand
{
    None = 0,
    FocusInstancesPanel,
    FocusDetailsPanel,
    FocusProcessesPanel,
    FocusLogsPanel,
    FocusNextPanel,
    FocusPreviousPanel,
    ShowCommandPalette,
    ShowHelp,
    Refresh,
    Quit,
    Create,
    Adopt,
    Start,
    Stop,
    Remove,
    StartProcess,
    RestartProcess,
    StopProcess,
    FetchPull,
    RebuildDatabase,
    CycleLogs,
    Open,
    Doctor,
    Themes,
    InspectLog,
}

public sealed record PanelContext(
    PanelId ActivePanel,
    bool HasManagedInstances,
    bool HasSelectedInstance,
    bool HasSelectedProcessSlot,
    bool HasRunningSelectedProcess,
    bool IsBusy,
    bool IsCompact)
{
    public IReadOnlyList<PanelId> VisiblePanels
        => IsCompact
            ? [PanelId.Instances, PanelId.Details, PanelId.Processes]
            : [PanelId.Instances, PanelId.Details, PanelId.Processes, PanelId.Logs];

    public static PanelContext FromState(WorktreeDashboardState state, PanelId activePanel, bool isCompact)
        => new(
            activePanel,
            state.Snapshot.ManagedInstances.Count > 0,
            state.SelectedInstance is not null,
            state.SelectedProcessKind is not null,
            state.SelectedProcess is not null,
            state.IsBusy,
            isCompact);
}

public sealed record FooterShortcut(string KeyText, string Label, WorktreeCommand Command, bool IsEnabled, bool IsGlobal);

public sealed record PanelShortcutSet(
    PanelId ActivePanel,
    IReadOnlyList<FooterShortcut> GlobalShortcuts,
    IReadOnlyList<FooterShortcut> LocalShortcuts);

public sealed record CommandPaletteEntry(
    WorktreeCommand Command,
    string Name,
    string Description,
    string KeyText,
    string Scope,
    bool IsEnabled);

public sealed record PanelTitleViewModel(PanelId PanelId, string Title, bool IsActive);

public static class WorktreePanelNavigator
{
    public static IReadOnlyList<PanelId> GetVisiblePanels(PanelContext context)
        => context.VisiblePanels;

    public static PanelId MoveNext(PanelContext context)
    {
        var panels = GetVisiblePanels(context);
        var index = panels.ToList().IndexOf(context.ActivePanel);
        if (index < 0)
        {
            return panels[0];
        }

        return panels[(index + 1) % panels.Count];
    }

    public static PanelId MovePrevious(PanelContext context)
    {
        var panels = GetVisiblePanels(context);
        var index = panels.ToList().IndexOf(context.ActivePanel);
        if (index < 0)
        {
            return panels[^1];
        }

        return panels[(index - 1 + panels.Count) % panels.Count];
    }

    public static bool TryGetPanel(string keyToken, PanelContext context, out PanelId panelId)
    {
        panelId = Normalize(keyToken) switch
        {
            "1" => PanelId.Instances,
            "2" => PanelId.Details,
            "3" => PanelId.Processes,
            "4" => PanelId.Logs,
            _ => 0,
        };

        return panelId != 0 && context.VisiblePanels.Contains(panelId);
    }

    public static string GetDisplayName(PanelId panelId)
        => panelId switch
        {
            PanelId.Instances => "Instances",
            PanelId.Details => "Details",
            PanelId.Processes => "Processes",
            PanelId.Logs => "Logs",
            _ => panelId.ToString(),
        };

    private static string Normalize(string keyToken)
        => keyToken.Trim().ToLowerInvariant();
}

public sealed class CommandCatalog
{
    private static readonly IReadOnlyList<CommandDefinition> Definitions =
    [
        new("1", WorktreeCommand.FocusInstancesPanel, "Instances Panel", "Focus the instances panel.", "Global", true, _ => true, _ => true),
        new("2", WorktreeCommand.FocusDetailsPanel, "Details Panel", "Focus the details panel.", "Global", true, _ => true, _ => true),
        new("3", WorktreeCommand.FocusProcessesPanel, "Processes Panel", "Focus the processes panel.", "Global", true, _ => true, _ => true),
        new("4", WorktreeCommand.FocusLogsPanel, "Logs Panel", "Focus the logs panel.", "Global", true, context => !context.IsCompact, context => !context.IsCompact),
        new("Tab", WorktreeCommand.FocusNextPanel, "Next Panel", "Move focus to the next visible panel.", "Global", true, _ => true, _ => true),
        new("Shift+Tab", WorktreeCommand.FocusPreviousPanel, "Previous Panel", "Move focus to the previous visible panel.", "Global", true, _ => true, _ => true),
        new(":", WorktreeCommand.ShowCommandPalette, "Command Palette", "Search and run commands.", "Global", true, _ => true, _ => true),
        new("?", WorktreeCommand.ShowHelp, "Help", "Show commands for the active context.", "Global", true, _ => true, _ => true),
        new("r", WorktreeCommand.Refresh, "Refresh", "Refresh the dashboard and metadata.", "Global", true, _ => true, context => !context.IsBusy),
        new("q", WorktreeCommand.Quit, "Quit", "Close the control center.", "Global", true, _ => true, _ => true),
        new("c", WorktreeCommand.Create, "Create Worktree", "Create and register a new worktree.", "Instances", false, _ => true, context => !context.IsBusy),
        new("a", WorktreeCommand.Adopt, "Adopt Worktree", "Register an unmanaged worktree.", "Instances", false, _ => true, context => !context.IsBusy),
        new("s", WorktreeCommand.Start, "Start Instance", "Start the selected worktree runtime.", "Instances", false, _ => true, context => !context.IsBusy && context.HasSelectedInstance),
        new("x", WorktreeCommand.Stop, "Stop Instance", "Stop the selected worktree runtime.", "Instances", false, _ => true, context => !context.IsBusy && context.HasSelectedInstance),
        new("m", WorktreeCommand.Remove, "Remove Instance", "Remove the selected managed worktree.", "Instances", false, _ => true, context => !context.IsBusy && context.HasSelectedInstance),
        new("s", WorktreeCommand.StartProcess, "Start Process", "Start the selected managed process.", "Processes", false, _ => true, context => !context.IsBusy && context.HasSelectedProcessSlot && !context.HasRunningSelectedProcess),
        new("x", WorktreeCommand.StopProcess, "Stop Process", "Stop the selected managed process.", "Processes", false, _ => true, context => !context.IsBusy && context.HasRunningSelectedProcess),
        new("p", WorktreeCommand.RestartProcess, "Restart Process", "Restart the selected managed process.", "Processes", false, _ => true, context => !context.IsBusy && context.HasRunningSelectedProcess),
        new("f", WorktreeCommand.FetchPull, "Fetch and Pull", "Fetch and pull the selected branch.", "Instances", false, _ => true, context => !context.IsBusy && context.HasSelectedInstance),
        new("o", WorktreeCommand.Open, "Open Target", "Open the selected instance in a chosen tool.", "Details", false, _ => true, context => !context.IsBusy && context.HasSelectedInstance),
        new("b", WorktreeCommand.RebuildDatabase, "Rebuild Database", "Rebuild the selected instance database.", "Details", false, _ => true, context => !context.IsBusy && context.HasSelectedInstance),
        new("d", WorktreeCommand.Doctor, "Doctor", "Run dependency and environment checks.", "Details", false, _ => true, context => !context.IsBusy),
        new("t", WorktreeCommand.Themes, "Themes", "Preview and apply available themes.", "Global", true, _ => true, _ => true),
        new("l", WorktreeCommand.CycleLogs, "Cycle Logs", "Switch between managed process logs.", "Processes", false, _ => true, context => context.HasSelectedProcessSlot),
        new("Enter", WorktreeCommand.InspectLog, "Inspect Log", "Open a larger log inspector for the selected process.", "Logs", false, _ => true, context => context.HasRunningSelectedProcess),
    ];

    public bool TryResolve(string keyToken, PanelContext context, out WorktreeCommand command)
    {
        command = default;
        var normalized = NormalizeKeyToken(keyToken);

        if (normalized == "tab")
        {
            command = WorktreeCommand.FocusNextPanel;
            return true;
        }

        if (normalized == "shift+tab")
        {
            command = WorktreeCommand.FocusPreviousPanel;
            return true;
        }

        if (WorktreePanelNavigator.TryGetPanel(normalized, context, out var panelId))
        {
            command = panelId switch
            {
                PanelId.Instances => WorktreeCommand.FocusInstancesPanel,
                PanelId.Details => WorktreeCommand.FocusDetailsPanel,
                PanelId.Processes => WorktreeCommand.FocusProcessesPanel,
                PanelId.Logs => WorktreeCommand.FocusLogsPanel,
                _ => WorktreeCommand.None,
            };
            return true;
        }

        var match = GetVisibleDefinitions(context)
            .FirstOrDefault(definition => NormalizeKeyToken(definition.KeyText) == normalized);

        if (match is null)
        {
            return false;
        }

        command = match.Command;
        return true;
    }

    public IReadOnlyList<CommandPaletteEntry> GetPaletteEntries(PanelContext context, string? filter = null)
    {
        var entries = GetVisibleDefinitions(context)
            .Select(definition => new CommandPaletteEntry(
                definition.Command,
                definition.Name,
                definition.Description,
                definition.KeyText,
                definition.Scope,
                definition.IsEnabledFor(context)))
            .ToList();

        if (string.IsNullOrWhiteSpace(filter))
        {
            return entries;
        }

        var normalizedFilter = filter.Trim();
        return entries
            .Where(entry =>
                entry.Name.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)
                || entry.Description.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)
                || entry.Scope.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)
                || entry.KeyText.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    internal IReadOnlyList<CommandDefinition> GetVisibleDefinitions(PanelContext context)
        => Definitions
            .Where(definition =>
                definition.Scope.Equals("Global", StringComparison.OrdinalIgnoreCase)
                || definition.Scope.Equals(context.ActivePanel.ToString(), StringComparison.OrdinalIgnoreCase))
            .Where(definition => definition.IsVisible(context))
            .ToList();

    internal IReadOnlyList<CommandDefinition> GetDefinitions()
        => Definitions;

    public bool IsEnabled(WorktreeCommand command, PanelContext context)
        => Definitions
            .FirstOrDefault(definition => definition.Command == command)
            ?.IsEnabledFor(context) ?? false;

    public static string NormalizeKeyToken(string keyToken)
        => keyToken.Trim().ToLowerInvariant();

    internal sealed record CommandDefinition(
        string KeyText,
        WorktreeCommand Command,
        string Name,
        string Description,
        string Scope,
        bool IsGlobal,
        Func<PanelContext, bool> IsVisible,
        Func<PanelContext, bool> IsEnabled)
    {
        public bool IsEnabledFor(PanelContext context) => IsEnabled(context);
    }
}

public sealed class FooterPresenter
{
    private static readonly IReadOnlyList<WorktreeCommand> EssentialGlobalCommands =
    [
        WorktreeCommand.FocusNextPanel,
        WorktreeCommand.ShowCommandPalette,
        WorktreeCommand.Refresh,
        WorktreeCommand.Quit,
    ];

    private static readonly IReadOnlyDictionary<PanelId, IReadOnlyList<WorktreeCommand>> EssentialLocalCommands =
        new Dictionary<PanelId, IReadOnlyList<WorktreeCommand>>
        {
            [PanelId.Instances] = [WorktreeCommand.Create, WorktreeCommand.Start, WorktreeCommand.Stop],
            [PanelId.Details] = [WorktreeCommand.Open],
            [PanelId.Processes] = [WorktreeCommand.StartProcess, WorktreeCommand.StopProcess, WorktreeCommand.RestartProcess, WorktreeCommand.CycleLogs],
            [PanelId.Logs] = [WorktreeCommand.InspectLog],
        };

    private readonly CommandCatalog commandCatalog;

    public FooterPresenter(CommandCatalog commandCatalog)
    {
        this.commandCatalog = commandCatalog;
    }

    public PanelShortcutSet Build(PanelContext context)
    {
        var visibleDefinitions = commandCatalog.GetVisibleDefinitions(context);

        var globalShortcuts = visibleDefinitions
            .Where(definition => EssentialGlobalCommands.Contains(definition.Command))
            .Select(definition => new FooterShortcut(
                definition.KeyText,
                GetCompactLabel(definition.Command, definition.Name),
                definition.Command,
                definition.IsEnabledFor(context),
                definition.IsGlobal))
            .ToList();

        var localShortcuts = visibleDefinitions
            .Where(definition =>
                EssentialLocalCommands.TryGetValue(context.ActivePanel, out var commands)
                && commands.Contains(definition.Command))
            .Select(definition => new FooterShortcut(
                definition.KeyText,
                GetCompactLabel(definition.Command, definition.Name),
                definition.Command,
                definition.IsEnabledFor(context),
                definition.IsGlobal))
            .ToList();

        return new PanelShortcutSet(context.ActivePanel, globalShortcuts, localShortcuts);
    }

    private static string GetCompactLabel(WorktreeCommand command, string defaultLabel)
        => command switch
        {
            WorktreeCommand.FocusNextPanel => "Next Panel",
            WorktreeCommand.ShowCommandPalette => "Commands",
            WorktreeCommand.Refresh => "Refresh",
            WorktreeCommand.Quit => "Quit",
            WorktreeCommand.Create => "Create",
            WorktreeCommand.Adopt => "Adopt",
            WorktreeCommand.Start => "Start",
            WorktreeCommand.Stop => "Stop",
            WorktreeCommand.Remove => "Remove",
            WorktreeCommand.StartProcess => "Start",
            WorktreeCommand.RestartProcess => "Restart",
            WorktreeCommand.StopProcess => "Stop",
            WorktreeCommand.FetchPull => "Pull",
            WorktreeCommand.RebuildDatabase => "Rebuild DB",
            WorktreeCommand.CycleLogs => "Cycle Logs",
            WorktreeCommand.Open => "Open",
            WorktreeCommand.Doctor => "Doctor",
            WorktreeCommand.Themes => "Themes",
            WorktreeCommand.InspectLog => "Inspect Log",
            _ => defaultLabel,
        };
}

public sealed class WorktreeKeyboardRouter
{
    private readonly CommandCatalog commandCatalog;

    public WorktreeKeyboardRouter(CommandCatalog commandCatalog)
    {
        this.commandCatalog = commandCatalog;
    }

    public bool TryRoute(string keyToken, PanelContext context, out WorktreeCommand command)
        => commandCatalog.TryResolve(keyToken, context, out command);
}

public sealed record HelpShortcutViewModel(string KeyText, string Label, WorktreeCommand Command, bool IsEnabled);

public sealed record HelpSectionViewModel(string Title, IReadOnlyList<HelpShortcutViewModel> Shortcuts);

public sealed record HelpViewModel(IReadOnlyList<HelpSectionViewModel> Sections)
{
    public string Text
        => string.Join(
            Environment.NewLine,
            Sections.SelectMany((section, index) =>
            {
                var lines = new List<string> { section.Title };
                lines.AddRange(section.Shortcuts.Select(shortcut =>
                    $"{shortcut.KeyText,-10} {shortcut.Label}{(shortcut.IsEnabled ? string.Empty : " (Unavailable)")}"));
                if (index < Sections.Count - 1)
                {
                    lines.Add(string.Empty);
                }

                return lines;
            }));
}

public sealed class HelpPresenter
{
    private readonly FooterPresenter footerPresenter;

    public HelpPresenter(FooterPresenter footerPresenter)
    {
        this.footerPresenter = footerPresenter;
    }

    public HelpViewModel Build(PanelContext context)
    {
        var footer = footerPresenter.Build(context);
        return new HelpViewModel(
        [
            new HelpSectionViewModel(
                "GLOBAL",
                footer.GlobalShortcuts.Select(shortcut => new HelpShortcutViewModel(shortcut.KeyText, shortcut.Label, shortcut.Command, shortcut.IsEnabled)).ToList()),
            new HelpSectionViewModel(
                $"{context.ActivePanel.ToString().ToUpperInvariant()} PANEL",
                footer.LocalShortcuts.Select(shortcut => new HelpShortcutViewModel(shortcut.KeyText, shortcut.Label, shortcut.Command, shortcut.IsEnabled)).ToList()),
        ]);
    }
}

public sealed record CommandPaletteViewModel(
    IReadOnlyList<CommandPaletteEntry> Entries,
    int SelectedIndex,
    string DescriptionText);

public sealed class CommandPalettePresenter
{
    private readonly CommandCatalog commandCatalog;

    public CommandPalettePresenter(CommandCatalog commandCatalog)
    {
        this.commandCatalog = commandCatalog;
    }

    public CommandPaletteViewModel Build(PanelContext context, string? filter, int selectedIndex)
    {
        var entries = commandCatalog.GetPaletteEntries(context, filter);
        var normalizedIndex = entries.Count == 0
            ? -1
            : Math.Clamp(selectedIndex, 0, entries.Count - 1);

        var description = normalizedIndex < 0
            ? "No commands match the current filter."
            : $"{entries[normalizedIndex].Name}{Environment.NewLine}{Environment.NewLine}{entries[normalizedIndex].Description}";

        return new CommandPaletteViewModel(entries, normalizedIndex, description);
    }
}

public sealed record PanelTitlesViewModel(
    string InstancesTitle,
    string DetailsTitle,
    string ProcessesTitle,
    string LogsTitle);

public sealed class PanelTitlePresenter
{
    public PanelTitlesViewModel Build(PanelContext context)
    {
        var titles = context.VisiblePanels
            .Select(panelId =>
            {
                var prefix = context.ActivePanel == panelId ? "▸" : " ";
                return new PanelTitleViewModel(
                    panelId,
                    $"{prefix} [{(int)panelId}] {WorktreePanelNavigator.GetDisplayName(panelId)}",
                    context.ActivePanel == panelId);
            })
            .ToDictionary(title => title.PanelId, title => title.Title);

        return new PanelTitlesViewModel(
            titles.GetValueOrDefault(PanelId.Instances, "  [1] Instances"),
            titles.GetValueOrDefault(PanelId.Details, "  [2] Details"),
            titles.GetValueOrDefault(PanelId.Processes, "  [3] Processes"),
            titles.GetValueOrDefault(PanelId.Logs, "  [4] Logs"));
    }
}

public sealed record SummaryViewModel(
    string BrandedTitle,
    string RepoLabel,
    string RepoPath,
    string StateLabel,
    string StatePath,
    string RunningCount,
    string StoppedCount,
    string MissingCount,
    string RefreshTime);

public sealed class SummaryPresenter
{
    public SummaryViewModel Build(WorktreeDashboardState state, string currentRepoRoot, string currentStateRoot)
    {
        var snapshot = state.Snapshot;
        var instances = snapshot.ManagedInstances;

        var running = instances.Count(i => i.RuntimeStatus == RuntimeStatus.Running);
        var stopped = instances.Count(i => i.RuntimeStatus == RuntimeStatus.Stopped);
        var missing = instances.Count(i => i.RuntimeStatus == RuntimeStatus.MissingWorktree);

        var refreshTime = state.LastRefreshAtUtc.HasValue
            ? $"refreshed {FormatTimeAgo(state.LastRefreshAtUtc.Value)}"
            : "never refreshed";

        return new SummaryViewModel(
            BrandedTitle: "▓▓▓ WORKTREE MANAGER",
            RepoLabel: "📁",
            RepoPath: currentRepoRoot,
            StateLabel: "💾",
            StatePath: currentStateRoot,
            RunningCount: $"●{running}",
            StoppedCount: $"○{stopped}",
            MissingCount: missing > 0 ? $"✗{missing}" : string.Empty,
            RefreshTime: refreshTime);
    }

    private static string TruncatePath(string path, int maxLength)
    {
        if (path.Length <= maxLength)
        {
            return path;
        }

        var start = path.Length - maxLength + 3;
        if (start < 0)
        {
            start = 0;
        }

        return "..." + path[start..];
    }

    private static string FormatTimeAgo(DateTimeOffset timestamp)
    {
        var elapsed = DateTimeOffset.UtcNow - timestamp;

        return elapsed.TotalSeconds switch
        {
            < 60 => "just now",
            < 120 => "1 min ago",
            < 3600 => $"{(int)elapsed.TotalMinutes} mins ago",
            < 7200 => "1 hour ago",
            < 86400 => $"{(int)elapsed.TotalHours} hours ago",
            _ => $"{(int)elapsed.TotalDays} days ago"
        };
    }
}

public enum CommandExecutionKind
{
    None = 0,
    FocusPanel,
    ShowCommandPalette,
    ShowHelp,
    Refresh,
    Quit,
    ShowCreateDialog,
    ShowAdoptDialog,
    ShowStartDialog,
    ShowStopDialog,
    ShowRemoveDialog,
    StartProcess,
    RestartProcess,
    StopProcess,
    ExecuteFetchPull,
    ShowRebuildDialog,
    CycleLogs,
    ShowOpenDialog,
    ShowDoctorDialog,
    ShowThemesDialog,
    ShowLogInspector,
}

public sealed record CommandExecutionPlan(
    WorktreeCommand Command,
    CommandExecutionKind Kind,
    bool IsEnabled,
    PanelId? TargetPanel = null,
    string? DisabledReason = null);

public sealed class CommandPlanner
{
    private readonly CommandCatalog commandCatalog;

    public CommandPlanner(CommandCatalog commandCatalog)
    {
        this.commandCatalog = commandCatalog;
    }

    public CommandExecutionPlan Plan(WorktreeCommand command, PanelContext context)
    {
        if (!commandCatalog.IsEnabled(command, context))
        {
            return new CommandExecutionPlan(command, CommandExecutionKind.None, false, DisabledReason: "Command is unavailable in the current context.");
        }

        return command switch
        {
            WorktreeCommand.FocusInstancesPanel => new(command, CommandExecutionKind.FocusPanel, true, PanelId.Instances),
            WorktreeCommand.FocusDetailsPanel => new(command, CommandExecutionKind.FocusPanel, true, PanelId.Details),
            WorktreeCommand.FocusProcessesPanel => new(command, CommandExecutionKind.FocusPanel, true, PanelId.Processes),
            WorktreeCommand.FocusLogsPanel => new(command, CommandExecutionKind.FocusPanel, true, PanelId.Logs),
            WorktreeCommand.FocusNextPanel => new(command, CommandExecutionKind.FocusPanel, true, WorktreePanelNavigator.MoveNext(context)),
            WorktreeCommand.FocusPreviousPanel => new(command, CommandExecutionKind.FocusPanel, true, WorktreePanelNavigator.MovePrevious(context)),
            WorktreeCommand.ShowCommandPalette => new(command, CommandExecutionKind.ShowCommandPalette, true),
            WorktreeCommand.ShowHelp => new(command, CommandExecutionKind.ShowHelp, true),
            WorktreeCommand.Refresh => new(command, CommandExecutionKind.Refresh, true),
            WorktreeCommand.Quit => new(command, CommandExecutionKind.Quit, true),
            WorktreeCommand.Create => new(command, CommandExecutionKind.ShowCreateDialog, true),
            WorktreeCommand.Adopt => new(command, CommandExecutionKind.ShowAdoptDialog, true),
            WorktreeCommand.Start => new(command, CommandExecutionKind.ShowStartDialog, true),
            WorktreeCommand.Stop => new(command, CommandExecutionKind.ShowStopDialog, true),
            WorktreeCommand.Remove => new(command, CommandExecutionKind.ShowRemoveDialog, true),
            WorktreeCommand.StartProcess => new(command, CommandExecutionKind.StartProcess, true),
            WorktreeCommand.RestartProcess => new(command, CommandExecutionKind.RestartProcess, true),
            WorktreeCommand.StopProcess => new(command, CommandExecutionKind.StopProcess, true),
            WorktreeCommand.FetchPull => new(command, CommandExecutionKind.ExecuteFetchPull, true),
            WorktreeCommand.RebuildDatabase => new(command, CommandExecutionKind.ShowRebuildDialog, true),
            WorktreeCommand.CycleLogs => new(command, CommandExecutionKind.CycleLogs, true),
            WorktreeCommand.Open => new(command, CommandExecutionKind.ShowOpenDialog, true),
            WorktreeCommand.Doctor => new(command, CommandExecutionKind.ShowDoctorDialog, true),
            WorktreeCommand.Themes => new(command, CommandExecutionKind.ShowThemesDialog, true),
            WorktreeCommand.InspectLog => new(command, CommandExecutionKind.ShowLogInspector, true),
            _ => new(command, CommandExecutionKind.None, false, DisabledReason: "Unsupported command."),
        };
    }
}

public sealed record ShellLayoutState(
    bool IsCompact,
    PanelId ActivePanel,
    bool ShowLogsPanel,
    int LogHeight,
    int InstancesWidth);

public static class ShellLayoutPlanner
{
    public const int CompactWidthThreshold = 145;

    public static ShellLayoutState Build(int topWidth, PanelId activePanel)
    {
        var isCompact = topWidth < CompactWidthThreshold;
        var normalizedPanel = isCompact && activePanel == PanelId.Logs
            ? PanelId.Details
            : activePanel;

        return new ShellLayoutState(
            isCompact,
            normalizedPanel,
            !isCompact,
            isCompact ? 0 : 10,
            isCompact ? 32 : 36);
    }
}
