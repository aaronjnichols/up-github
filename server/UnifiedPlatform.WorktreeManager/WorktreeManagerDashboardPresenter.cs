namespace UnifiedPlatform.WorktreeManager;

using System.Text.RegularExpressions;

public enum DashboardTone
{
    Neutral = 0,
    Good = 1,
    Info = 2,
    Warning = 3,
    Danger = 4,
}

public sealed record DashboardBanner(string Text, DashboardTone Tone);

public sealed record DashboardMetric(string Title, string Value, DashboardTone Tone);

public sealed record MetricCard(
    string Icon,
    string Title,
    string Status,
    string Details,
    DashboardTone Tone);

public sealed record DashboardListItem(string Text, DashboardTone Tone);

public sealed record DashboardPresentation(
    string SummaryText,
    DashboardBanner StatusBanner,
    string DetailsHeaderText,
    IReadOnlyList<DashboardListItem> InstanceItems,
    int SelectedInstanceIndex,
    DashboardBanner HealthBanner,
    DashboardBanner AwarenessBanner,
    IReadOnlyList<DashboardMetric> Metrics,
    IReadOnlyList<MetricCard> MetricCards,
    string DetailsText,
    IReadOnlyList<StyledLine> StyledDetailsLines,
    IReadOnlyList<DashboardListItem> ProcessItems,
    int SelectedProcessIndex,
    string LogText,
    bool ShowLogsPanel);

public sealed class DashboardPresenter
{
    private const int AwarenessLineLimit = 4;

    public DashboardPresentation Build(WorktreeDashboardState state, PanelId activePanel, bool isCompact)
    {
        var snapshot = state.Snapshot;
        var instanceItems = snapshot.ManagedInstances
            .Select(item => new DashboardListItem(BuildInstanceRow(item), GetHighestAttentionTone(item)))
            .ToList();

        var selectedInstance = state.SelectedInstance;
        var processRows = BuildProcessRows(selectedInstance, state.SelectedProcessKind);

        return new DashboardPresentation(
            BuildSummaryText(snapshot),
            BuildStatusBanner(state),
            BuildDetailsHeaderText(selectedInstance),
            instanceItems,
            state.GetSelectedInstanceIndex(),
            BuildHealthBanner(selectedInstance),
            BuildAwarenessBanner(selectedInstance),
            BuildMetrics(selectedInstance),
            BuildMetricCards(selectedInstance),
            BuildDetailsText(selectedInstance, state.SelectedProcessKind, state.SelectedProcess, isCompact),
            BuildStyledDetailsLines(selectedInstance, state.SelectedProcessKind, state.SelectedProcess, isCompact),
            processRows.Items,
            processRows.SelectedIndex,
            WorktreeLogReader.LoadSelectedLogText(state.SelectedProcessKind, state.SelectedProcess),
            !isCompact);
    }

    private static DashboardBanner BuildStatusBanner(WorktreeDashboardState state)
        => state.IsBusy
            ? new DashboardBanner(state.BusyMessage ?? "Working...", DashboardTone.Warning)
            : new DashboardBanner(state.StatusMessage, DashboardTone.Info);

    private static string BuildSummaryText(DashboardSnapshot snapshot)
    {
        var refreshed = snapshot.GeneratedAtUtc == DateTimeOffset.MinValue
            ? "never"
            : snapshot.GeneratedAtUtc.LocalDateTime.ToString("HH:mm:ss");

        return $"  {snapshot.ManagedInstances.Count} managed  ·  {snapshot.UnmanagedWorktrees.Count} unmanaged  ·  refreshed {refreshed}";
    }

    private static string BuildInstanceRow(InstanceSnapshot snapshot)
    {
        var icon = snapshot.RuntimeStatus switch
        {
            RuntimeStatus.Running => "▶",
            RuntimeStatus.Stopped => "■",
            RuntimeStatus.MissingWorktree => "✗",
            _ => "?",
        };
        return $"{icon} {snapshot.Record.LocalBranch}";
    }

    private static (IReadOnlyList<DashboardListItem> Items, int SelectedIndex) BuildProcessRows(InstanceSnapshot? selectedInstance, ProcessKind? selectedKind)
    {
        if (selectedInstance is null)
        {
            return ([], -1);
        }

        var processesByKind = selectedInstance.Record.Processes
            .DistinctBy(process => (process.Kind, process.ProcessId))
            .GroupBy(process => process.Kind)
            .ToDictionary(group => group.Key, group => group.First());
        var selectedIndex = selectedKind is null
            ? -1
            : WorktreeProcessCatalog.GetIndex(selectedKind.Value);

        var items = WorktreeProcessCatalog.DisplayOrder
            .Select((kind, index) => new DashboardListItem(
                BuildProcessRow(kind, processesByKind.GetValueOrDefault(kind), isSelected: index == selectedIndex),
                DashboardTone.Info))
            .ToList();

        return (items, selectedIndex);
    }

    private static string BuildProcessRow(ProcessKind kind, ManagedProcessRecord? process, bool isSelected)
        => isSelected
            ? $"▶ {kind}  [{FormatProcessState(process)}]"
            : $"{kind}  [{FormatProcessState(process)}]";

    private static DashboardBanner BuildHealthBanner(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new DashboardBanner(
                "· Create or adopt a worktree to see runtime and git details here.",
                DashboardTone.Info);
        }

        var watchItems = CountWatchItems(selected);
        var record = selected.Record;
        var git = selected.GitStatus;
        var parts = new List<string>
        {
            $"Status: {FormatRuntimeStatus(selected.RuntimeStatus)}",
            watchItems == 0 ? "All clear" : $"Watch: {watchItems} item{(watchItems == 1 ? string.Empty : "s")}",
            record.PullRequest is null ? "No PR" : $"PR #{record.PullRequest.PullRequestId}",
        };

        if (!string.IsNullOrWhiteSpace(git.TrackingBranch))
        {
            parts.Add($"Tracking {git.TrackingBranch}");
        }

        return new DashboardBanner(string.Join("  ·  ", parts), GetHighestAttentionTone(selected));
    }

    private static DashboardBanner BuildAwarenessBanner(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new DashboardBanner(
                "· Looking for a starting point?\n  Use Create to spin up a new worktree or Adopt to bring an existing one under management.",
                DashboardTone.Neutral);
        }

        var record = selected.Record;
        var git = selected.GitStatus;
        var tone = DashboardTone.Good;
        var items = new List<string>();

        if (selected.RuntimeStatus == RuntimeStatus.MissingWorktree)
        {
            tone = DashboardTone.Danger;
            items.Add("✗ Worktree folder is missing from disk. Remove or re-adopt it before starting anything.");
        }
        else if (selected.RuntimeStatus == RuntimeStatus.Stopped)
        {
            tone = MaxTone(tone, DashboardTone.Warning);
            items.Add("! Runtime is stopped. Start the instance before opening live targets or checking live logs.");
        }

        if (string.IsNullOrWhiteSpace(git.TrackingBranch))
        {
            tone = MaxTone(tone, DashboardTone.Warning);
            items.Add("! This branch is not tracking a remote branch yet.");
        }

        if (git.BehindCount > 0)
        {
            tone = MaxTone(tone, DashboardTone.Warning);
            items.Add($"! Branch is {git.BehindCount} commit{(git.BehindCount == 1 ? string.Empty : "s")} behind {git.TrackingBranch ?? "its remote"}.");
        }

        var changeSummary = BuildChangeSummary(git);
        if (changeSummary is not null)
        {
            tone = MaxTone(tone, DashboardTone.Warning);
            items.Add($"! Working tree has {changeSummary}.");
        }

        if (record.PullRequest is null)
        {
            tone = MaxTone(tone, DashboardTone.Info);
            items.Add("· No pull request is linked to this branch.");
        }
        else if (!record.PullRequest.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
        {
            tone = MaxTone(tone, DashboardTone.Info);
            items.Add($"· Linked PR #{record.PullRequest.PullRequestId} is {record.PullRequest.Status.ToLowerInvariant()}.");
        }

        if (items.Count == 0)
        {
            return new DashboardBanner(
                "✓ Everything looks healthy.\n  Runtime is up, git is in sync, and the branch is ready for more work.",
                DashboardTone.Good);
        }

        return new DashboardBanner(string.Join(Environment.NewLine, items.Take(AwarenessLineLimit)), tone);
    }

    private static IReadOnlyList<DashboardMetric> BuildMetrics(InstanceSnapshot? selected)
    {
        return
        [
            BuildRuntimeMetric(selected),
            BuildGitMetric(selected),
            BuildPullRequestMetric(selected),
            BuildPortsMetric(selected),
        ];
    }

    private static DashboardMetric BuildRuntimeMetric(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new DashboardMetric("RUNTIME", "No selection", DashboardTone.Info);
        }

        var tone = GetHighestAttentionTone(selected) == DashboardTone.Danger
            ? DashboardTone.Danger
            : selected.RuntimeStatus == RuntimeStatus.Running
                ? DashboardTone.Good
                : DashboardTone.Warning;

        return new DashboardMetric("RUNTIME", FormatRuntimeStatus(selected.RuntimeStatus), tone);
    }

    private static DashboardMetric BuildGitMetric(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new DashboardMetric("GIT", "No selection", DashboardTone.Info);
        }

        var git = selected.GitStatus;
        var tone = DashboardTone.Good;
        var value = "Clean";

        if (git.BehindCount > 0)
        {
            tone = DashboardTone.Warning;
            value = $"{git.BehindCount} behind";
        }
        else if (git.StagedCount > 0 || git.ModifiedCount > 0 || git.UntrackedCount > 0)
        {
            tone = DashboardTone.Warning;
            value = BuildChangeSummary(git) ?? "Dirty";
        }
        else if (git.AheadCount > 0)
        {
            tone = DashboardTone.Info;
            value = $"{git.AheadCount} ahead";
        }

        return new DashboardMetric("GIT", value, tone);
    }

    private static DashboardMetric BuildPullRequestMetric(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new DashboardMetric("PR", "No selection", DashboardTone.Info);
        }

        if (selected.Record.PullRequest is null)
        {
            return new DashboardMetric("PR", "None linked", DashboardTone.Info);
        }

        var summary = selected.Record.PullRequest;
        var tone = summary.Status.Equals("active", StringComparison.OrdinalIgnoreCase)
            ? DashboardTone.Good
            : DashboardTone.Info;

        return new DashboardMetric("PR", $"#{summary.PullRequestId} {summary.Status}", tone);
    }

    private static DashboardMetric BuildPortsMetric(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new DashboardMetric("PORTS", "No selection", DashboardTone.Info);
        }

        return new DashboardMetric(
            "PORTS",
            $"web {selected.Record.Ports.WebApiHttpsPort}  client {selected.Record.Ports.ClientPort}",
            DashboardTone.Info);
    }

    private static IReadOnlyList<MetricCard> BuildMetricCards(InstanceSnapshot? selected)
    {
        return
        [
            BuildRuntimeCard(selected),
            BuildGitCard(selected),
            BuildPRCard(selected),
        ];
    }

    private static MetricCard BuildRuntimeCard(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new MetricCard("🔧", "RUNTIME", "—", "No instance selected", DashboardTone.Info);
        }

        var tone = GetHighestAttentionTone(selected) == DashboardTone.Danger
            ? DashboardTone.Danger
            : selected.RuntimeStatus == RuntimeStatus.Running
                ? DashboardTone.Good
                : DashboardTone.Warning;

        var icon = selected.RuntimeStatus == RuntimeStatus.Running ? "🟢" :
                   selected.RuntimeStatus == RuntimeStatus.MissingWorktree ? "🔴" : "🟡";

        var status = FormatRuntimeStatus(selected.RuntimeStatus);
        var watchItems = CountWatchItems(selected);
        var details = watchItems == 0 ? "All clear" : $"{watchItems} item{(watchItems == 1 ? "" : "s")} watching";

        return new MetricCard(icon, "RUNTIME", status, details, tone);
    }

    private static MetricCard BuildGitCard(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new MetricCard("📦", "GIT", "—", "No instance selected", DashboardTone.Info);
        }

        var git = selected.GitStatus;
        var icon = "🟢";
        var status = "Clean";
        var details = "Up to date";
        var tone = DashboardTone.Good;

        if (git.BehindCount > 0)
        {
            icon = "🟡";
            tone = DashboardTone.Warning;
            status = "Behind";
            details = $"{git.BehindCount} commit{(git.BehindCount == 1 ? "" : "s")} behind";
        }
        else if (git.AheadCount > 0)
        {
            icon = "🔵";
            tone = DashboardTone.Info;
            status = "Ahead";
            details = $"{git.AheadCount} commit{(git.AheadCount == 1 ? "" : "s")} ahead";
        }
        else if (git.StagedCount > 0 || git.ModifiedCount > 0 || git.UntrackedCount > 0)
        {
            icon = "🟡";
            tone = DashboardTone.Warning;
            status = "Dirty";
            details = BuildChangeSummary(git) ?? "Uncommitted changes";
        }

        return new MetricCard(icon, "GIT", status, details, tone);
    }

    private static MetricCard BuildPRCard(InstanceSnapshot? selected)
    {
        if (selected is null)
        {
            return new MetricCard("🔀", "PR", "—", "No instance selected", DashboardTone.Info);
        }

        if (selected.Record.PullRequest is null)
        {
            return new MetricCard("⚪", "PR", "None", "Press 'p' to create", DashboardTone.Info);
        }

        var pr = selected.Record.PullRequest;
        var isActive = pr.Status.Equals("active", StringComparison.OrdinalIgnoreCase);
        var icon = isActive ? "🟢" : "🔵";
        var tone = isActive ? DashboardTone.Good : DashboardTone.Info;
        var status = $"#{pr.PullRequestId}";
        var details = $"{pr.Status}"; // Future: add comment count when available

        return new MetricCard(icon, "PR", status, details, tone);
    }

    private static string BuildDetailsText(InstanceSnapshot? selected, ProcessKind? selectedProcessKind, ManagedProcessRecord? selectedProcess, bool isCompact)
    {
        if (selected is null)
        {
            return "No managed worktrees.";
        }

        var record = selected.Record;
        var git = selected.GitStatus;
        var pr = record.PullRequest is null
            ? "None"
            : $"#{record.PullRequest.PullRequestId}  ·  {record.PullRequest.Status}";

        var lines = new List<string>
        {
            "OVERVIEW",
            $"  {"Id",-10}{record.Id}",
            $"  {"Created",-10}{record.CreatedAtUtc.LocalDateTime:g}",
            $"  {"Updated",-10}{record.UpdatedAtUtc.LocalDateTime:g}",
            string.Empty,
            "WORKSPACE",
            $"  {"Branch",-10}{record.LocalBranch}",
            $"  {"Tracking",-10}{git.TrackingBranch ?? "(none)"}",
            "  Path",
            $"    {record.WorktreePath}",
            string.Empty,
            "RESOURCES",
            $"  {"Database",-10}{record.DatabaseName}",
            $"  {"Client",-10}{record.Ports.ClientPort}",
            $"  {"API",-10}{record.Ports.WebApiHttpsPort}",
            $"  {"Blob",-10}{record.Ports.AzuriteBlobPort}",
            string.Empty,
            "GIT",
            $"  {"Ahead",-10}{git.AheadCount}",
            $"  {"Behind",-10}{git.BehindCount}",
            $"  {"Staged",-10}{git.StagedCount}",
            $"  {"Modified",-10}{git.ModifiedCount}",
            $"  {"Untracked",-10}{git.UntrackedCount}",
            string.Empty,
            "PULL REQUEST",
            $"  {"Status",-10}{pr}",
        };

        if (record.PullRequest is not null)
        {
            lines.Add("  Title");
            lines.Add($"    {record.PullRequest.Title}");
            if (!string.IsNullOrWhiteSpace(record.PullRequest.ReviewersSummary))
            {
                lines.Add("  Reviewers");
                lines.Add($"    {record.PullRequest.ReviewersSummary}");
            }
        }

        if (isCompact)
        {
            lines.Add(string.Empty);
            lines.Add("LOG");
            lines.Add(WorktreeLogReader.LoadSelectedLogText(selectedProcessKind, selectedProcess));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static IReadOnlyList<StyledLine> BuildStyledDetailsLines(InstanceSnapshot? selected, ProcessKind? selectedProcessKind, ManagedProcessRecord? selectedProcess, bool isCompact)
    {
        if (selected is null)
        {
            return [new StyledLine([new StyledSegment("No managed worktrees.", DashboardTone.Neutral)])];
        }

        var record = selected.Record;
        var git = selected.GitStatus;
        var lines = new List<StyledLine>();

        // Section headers use accent color (Info)
        var labelTone = DashboardTone.Info;
        var valueTone = DashboardTone.Neutral;

        lines.Add(new StyledLine([new StyledSegment("OVERVIEW", labelTone)]));
        lines.Add(BuildDetailLine("Id", record.Id, labelTone, valueTone));
        lines.Add(BuildDetailLine("Created", record.CreatedAtUtc.LocalDateTime.ToString("g"), labelTone, valueTone));
        lines.Add(BuildDetailLine("Updated", record.UpdatedAtUtc.LocalDateTime.ToString("g"), labelTone, valueTone));
        lines.Add(new StyledLine([new StyledSegment(string.Empty, DashboardTone.Neutral)]));

        lines.Add(new StyledLine([new StyledSegment("WORKSPACE", labelTone)]));
        lines.Add(BuildDetailLine("Branch", record.LocalBranch, labelTone, valueTone));
        lines.Add(BuildDetailLine("Tracking", git.TrackingBranch ?? "(none)", labelTone, valueTone));
        lines.Add(new StyledLine([new StyledSegment("  Path", labelTone)]));
        lines.Add(new StyledLine([new StyledSegment($"    {record.WorktreePath}", valueTone)]));
        lines.Add(new StyledLine([new StyledSegment(string.Empty, DashboardTone.Neutral)]));

        lines.Add(new StyledLine([new StyledSegment("RESOURCES", labelTone)]));
        lines.Add(BuildDetailLine("Database", record.DatabaseName, labelTone, valueTone));
        lines.Add(BuildDetailLine("Client", record.Ports.ClientPort.ToString(), labelTone, valueTone));
        lines.Add(BuildDetailLine("API", record.Ports.WebApiHttpsPort.ToString(), labelTone, valueTone));
        lines.Add(BuildDetailLine("Blob", record.Ports.AzuriteBlobPort.ToString(), labelTone, valueTone));
        lines.Add(new StyledLine([new StyledSegment(string.Empty, DashboardTone.Neutral)]));

        lines.Add(new StyledLine([new StyledSegment("GIT", labelTone)]));
        lines.Add(BuildDetailLine("Ahead", git.AheadCount.ToString(), labelTone, valueTone));
        lines.Add(BuildDetailLine("Behind", git.BehindCount.ToString(), labelTone, valueTone));
        lines.Add(BuildDetailLine("Staged", git.StagedCount.ToString(), labelTone, valueTone));
        lines.Add(BuildDetailLine("Modified", git.ModifiedCount.ToString(), labelTone, valueTone));
        lines.Add(BuildDetailLine("Untracked", git.UntrackedCount.ToString(), labelTone, valueTone));
        lines.Add(new StyledLine([new StyledSegment(string.Empty, DashboardTone.Neutral)]));

        var pr = record.PullRequest is null
            ? "None"
            : $"#{record.PullRequest.PullRequestId}  ·  {record.PullRequest.Status}";
        lines.Add(new StyledLine([new StyledSegment("PULL REQUEST", labelTone)]));
        lines.Add(BuildDetailLine("Status", pr, labelTone, valueTone));

        if (record.PullRequest is not null)
        {
            lines.Add(new StyledLine([new StyledSegment("  Title", labelTone)]));
            lines.Add(new StyledLine([new StyledSegment($"    {record.PullRequest.Title}", valueTone)]));
            if (!string.IsNullOrWhiteSpace(record.PullRequest.ReviewersSummary))
            {
                lines.Add(new StyledLine([new StyledSegment("  Reviewers", labelTone)]));
                lines.Add(new StyledLine([new StyledSegment($"    {record.PullRequest.ReviewersSummary}", valueTone)]));
            }
        }

        if (isCompact)
        {
            lines.Add(new StyledLine([new StyledSegment(string.Empty, DashboardTone.Neutral)]));
            lines.Add(new StyledLine([new StyledSegment("LOG", labelTone)]));
            var logLines = WorktreeLogReader.LoadSelectedLogText(selectedProcessKind, selectedProcess)
                .Split(Environment.NewLine)
                .Select(line => new StyledLine([new StyledSegment(line, DashboardTone.Neutral)]));
            lines.AddRange(logLines);
        }

        return lines;
    }

    private static StyledLine BuildDetailLine(string label, string value, DashboardTone labelTone, DashboardTone valueTone)
        => new([
            new StyledSegment($"  {label,-10}", labelTone),
            new StyledSegment(value, valueTone)
        ]);

    private static string FormatProcessState(ManagedProcessRecord? process)
        => process is null ? "stopped" : process.ProcessId.ToString();

    private static string? BuildChangeSummary(GitStatusSnapshot git)
    {
        var parts = new List<string>();

        if (git.StagedCount > 0)
        {
            parts.Add($"{git.StagedCount} staged");
        }

        if (git.ModifiedCount > 0)
        {
            parts.Add($"{git.ModifiedCount} modified");
        }

        if (git.UntrackedCount > 0)
        {
            parts.Add($"{git.UntrackedCount} untracked");
        }

        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    private static int CountWatchItems(InstanceSnapshot selected)
    {
        var count = 0;
        var git = selected.GitStatus;

        if (selected.RuntimeStatus != RuntimeStatus.Running)
        {
            count++;
        }

        if (string.IsNullOrWhiteSpace(git.TrackingBranch))
        {
            count++;
        }

        if (git.BehindCount > 0)
        {
            count++;
        }

        if (git.StagedCount > 0 || git.ModifiedCount > 0 || git.UntrackedCount > 0)
        {
            count++;
        }

        if (selected.Record.PullRequest is null)
        {
            count++;
        }

        return count;
    }

    private static DashboardTone GetHighestAttentionTone(InstanceSnapshot selected)
    {
        var git = selected.GitStatus;
        if (selected.RuntimeStatus == RuntimeStatus.MissingWorktree)
        {
            return DashboardTone.Danger;
        }

        if (selected.RuntimeStatus == RuntimeStatus.Stopped
            || string.IsNullOrWhiteSpace(git.TrackingBranch)
            || git.BehindCount > 0
            || git.StagedCount > 0
            || git.ModifiedCount > 0
            || git.UntrackedCount > 0)
        {
            return DashboardTone.Warning;
        }

        if (selected.Record.PullRequest is null)
        {
            return DashboardTone.Info;
        }

        return DashboardTone.Good;
    }

    private static DashboardTone MaxTone(DashboardTone first, DashboardTone second)
        => (DashboardTone)Math.Max((int)first, (int)second);

    private static string BuildDetailsHeaderText(InstanceSnapshot? selected)
        => selected is null
            ? "  No managed worktrees selected"
            : $"  {selected.Record.LocalBranch}  ·  {selected.Record.Id}";

    private static string FormatRuntimeStatus(RuntimeStatus status)
        => status switch
        {
            RuntimeStatus.Running => "Running",
            RuntimeStatus.Stopped => "Stopped",
            RuntimeStatus.MissingWorktree => "Missing",
            _ => status.ToString(),
        };
}

public static class WorktreeLogReader
{
    private static readonly Regex AnsiEscapeSequence = new(@"\x1B(?:\[[0-?]*[ -/]*[@-~]|[@-_])", RegexOptions.Compiled);
    private static readonly Regex OperatingSystemCommandSequence = new(@"\x1B\][^\a]*(?:\a|\x1B\\)", RegexOptions.Compiled);
    private static readonly Regex ControlCharacters = new(@"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", RegexOptions.Compiled);

    public static string LoadSelectedLogText(ProcessKind? selectedProcessKind, ManagedProcessRecord? selectedProcess)
        => string.Join(Environment.NewLine, BuildInspectorLines(selectedProcessKind, selectedProcess).Select(line => line.Text));

    public static IReadOnlyList<LogStyledLine> BuildInspectorLines(ProcessKind? selectedProcessKind, ManagedProcessRecord? selectedProcess)
    {
        if (selectedProcessKind is null)
        {
            return [new LogStyledLine("No process selected.", DashboardTone.Info)];
        }

        if (selectedProcess is null)
        {
            return [new LogStyledLine($"{selectedProcessKind} is not running.", DashboardTone.Warning)];
        }

        return
        [
            .. BuildLogSectionLines("stdout", selectedProcess.StdOutLogPath, DashboardTone.Info),
            new LogStyledLine(string.Empty, DashboardTone.Neutral),
            .. BuildLogSectionLines("stderr", selectedProcess.StdErrLogPath, DashboardTone.Warning),
        ];
    }

    public static string BuildLogSection(string label, string path)
        => string.Join(Environment.NewLine, BuildLogSectionLines(label, path, label.Equals("stderr", StringComparison.OrdinalIgnoreCase) ? DashboardTone.Warning : DashboardTone.Info).Select(line => line.Text));

    public static IReadOnlyList<LogStyledLine> BuildLogSectionLines(string label, string path, DashboardTone headerTone)
    {
        var lines = new List<LogStyledLine>
        {
            new($"{label}:", headerTone),
        };

        if (!File.Exists(path))
        {
            lines.Add(new LogStyledLine("log not found.", DashboardTone.Warning));
            return lines;
        }

        try
        {
            var tail = ReadLogTail(path, 40)
                .Select(NormalizeLogLine)
                .ToList();

            if (tail.Count == 0)
            {
                lines.Add(new LogStyledLine("(log is empty)", DashboardTone.Neutral));
                return lines;
            }

            lines.AddRange(tail.Select(line => new LogStyledLine(line, ClassifyTone(line))));
            return lines;
        }
        catch (IOException)
        {
            lines.Add(new LogStyledLine("log is currently busy. Try refresh again.", DashboardTone.Warning));
            return lines;
        }
        catch (UnauthorizedAccessException)
        {
            lines.Add(new LogStyledLine("log could not be read.", DashboardTone.Danger));
            return lines;
        }
    }

    public static IReadOnlyList<string> ReadLogTail(string path, int maxLines)
    {
        var lines = new Queue<string>(maxLines);
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);

        while (reader.ReadLine() is { } line)
        {
            if (lines.Count == maxLines)
            {
                lines.Dequeue();
            }

            lines.Enqueue(line);
        }

        return lines.ToArray();
    }

    public static string NormalizeLogLine(string line)
    {
        var withoutOsc = OperatingSystemCommandSequence.Replace(line, string.Empty);
        var withoutAnsi = AnsiEscapeSequence.Replace(withoutOsc, string.Empty);
        var withoutControls = ControlCharacters.Replace(withoutAnsi, string.Empty);
        return withoutControls.Replace("\t", "    ", StringComparison.Ordinal).TrimEnd();
    }

    private static DashboardTone ClassifyTone(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return DashboardTone.Neutral;
        }

        if (ContainsAny(line, "exception", "error", "fatal", "fail", "unhandled"))
        {
            return DashboardTone.Danger;
        }

        if (ContainsAny(line, "warn", "deprecated"))
        {
            return DashboardTone.Warning;
        }

        if (ContainsAny(line, "compiled successfully", "ready in", "started", "listening on", "watching for file changes"))
        {
            return DashboardTone.Good;
        }

        if (line.TrimStart().StartsWith("at ", StringComparison.OrdinalIgnoreCase)
            || line.Contains(" ---> ", StringComparison.Ordinal)
            || line.StartsWith("--- End of stack trace", StringComparison.OrdinalIgnoreCase))
        {
            return DashboardTone.Info;
        }

        return DashboardTone.Neutral;
    }

    private static bool ContainsAny(string text, params string[] needles)
        => needles.Any(needle => text.Contains(needle, StringComparison.OrdinalIgnoreCase));
}

public sealed record LogStyledLine(string Text, DashboardTone Tone);

public sealed record StyledSegment(string Text, DashboardTone Tone);

public sealed record StyledLine(IReadOnlyList<StyledSegment> Segments);
