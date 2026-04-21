using System.Collections.ObjectModel;
using System.Diagnostics;
using Terminal.Gui;

namespace UnifiedPlatform.WorktreeManager;

public sealed class WorktreeManagerTuiApp
{
    private sealed record OpenTargetOption(string Label, OpenTarget Target);
    private sealed class DelegatingProgress(Action<string> handler) : IProgress<string>
    {
        public void Report(string value)
            => handler(value);
    }

    private const int DetailsHeaderHeight = 3;
    private const int DetailsAwarenessHeight = 4;
    private const int DetailsMetricsHeight = 3;
    private const int ProcessesPanelHeight = 10;
    private const int ProcessesPanelAnchorOffset = ProcessesPanelHeight + 1;
    private static readonly IReadOnlyList<OpenTargetOption> OpenTargetOptions =
    [
        new("Browser", OpenTarget.Browser),
        new("Shell", OpenTarget.Shell),
        new("Explorer", OpenTarget.Explorer),
        new("VS Code", OpenTarget.VsCode),
        new("Visual Studio", OpenTarget.VisualStudio),
    ];

    private readonly WorktreeManagerController controller;
    private readonly IErrorLog errorLog;
    private readonly CommandCatalog commandCatalog = new();
    private readonly FooterPresenter footerPresenter;
    private readonly DashboardPresenter dashboardPresenter;
    private readonly HelpPresenter helpPresenter;
    private readonly CommandPalettePresenter commandPalettePresenter;
    private readonly PanelTitlePresenter panelTitlePresenter;
    private readonly SummaryPresenter summaryPresenter;
    private readonly CommandPlanner commandPlanner;
    private readonly WorktreeKeyboardRouter keyboardRouter;
    private ObservableCollection<string> instanceItems = [];
    private ObservableCollection<string> processItems = [];

    private Toplevel? topLevel;
    private Window? window;
    private StatusBar? statusBar;
    private View? summaryView;
    private Label? repoKeyLabel;
    private Label? repoValueLabel;
    private Label? stateKeyLabel;
    private Label? stateValueLabel;
    private Label? runningStatLabel;
    private Label? stoppedStatLabel;
    private Label? missingStatLabel;
    private Label? refreshTimeLabel;
    private Label? statusLabel;
    private Label? detailsTitleLabel;
    private Label? detailsHealthLabel;
    private Label? detailsAwarenessLabel;
    private Label? runtimeMetricLabel;
    private Label? gitMetricLabel;
    private Label? prMetricLabel;
    private Label? portsMetricLabel;
    private FrameView? instancesFrame;
    private FrameView? detailsFrame;
    private FrameView? processesFrame;
    private FrameView? logFrame;
    private ListView? instancesListView;
    private ListView? processesListView;
    private SegmentedTextView? detailsTextView;
    private TextView? logTextView;
    private WorktreeManagerThemeSettingsStore? themeSettingsStore;
    private ThemeDefinition currentTheme = WorktreeManagerThemes.Resolve(null);
    private PanelId activePanel = PanelId.Instances;
    private bool isCompact;
    private bool suppressSelectionChanged;
    private object? refreshTimerToken;
    private string currentRepoRoot = string.Empty;
    private string currentStateRoot = string.Empty;
    private CancellationTokenSource? activeOperationCts;
    private Task? activeOperationTask;
    private bool quitRequestedAfterCancellation;
    private int? uiThreadId;

    public WorktreeManagerTuiApp(WorktreeManagerController controller, IErrorLog errorLog)
    {
        this.controller = controller;
        this.errorLog = errorLog;
        footerPresenter = new FooterPresenter(commandCatalog);
        dashboardPresenter = new DashboardPresenter();
        helpPresenter = new HelpPresenter(footerPresenter);
        commandPalettePresenter = new CommandPalettePresenter(commandCatalog);
        panelTitlePresenter = new PanelTitlePresenter();
        summaryPresenter = new SummaryPresenter();
        commandPlanner = new CommandPlanner(commandCatalog);
        keyboardRouter = new WorktreeKeyboardRouter(commandCatalog);
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        await controller.InitializeAsync(cancellationToken);
        themeSettingsStore = new WorktreeManagerThemeSettingsStore(controller.State.Snapshot.StartupContext.StateRoot);
        currentTheme = WorktreeManagerThemes.Resolve(themeSettingsStore.LoadThemeId());

        WindowsConsoleBootstrap.EnsureConsole();
        Application.Init();
        uiThreadId = Environment.CurrentManagedThreadId;
        topLevel = EnsureHostToplevel(Application.Top);
        WorktreeManagerThemes.Apply(currentTheme);

        BuildShell();
        RefreshViews();
        FocusPanel(PanelId.Instances, refresh: false);

        refreshTimerToken = Application.AddTimeout(TimeSpan.FromSeconds(3), () =>
        {
            if (!controller.State.IsBusy && !cancellationToken.IsCancellationRequested)
            {
                RunBackgroundAction(token => controller.RefreshSnapshotAsync(token), null);
            }

            return true;
        });

        Application.Run(topLevel!);

        if (refreshTimerToken is not null)
        {
            Application.RemoveTimeout(refreshTimerToken);
        }

        Application.Shutdown();
        return 0;
    }

    private void BuildShell()
    {
        window = new Window
        {
            Title = "UnifiedPlatform Worktree Manager",
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill(1),
        };

        summaryView = new View
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = 3,
        };
        repoKeyLabel = CreateLabel("📁", 2, 0, 2, 1);
        repoValueLabel = CreateLinkLabel(string.Empty, 5, 0, 100, 1, () => OpenPathInExplorer(currentRepoRoot, "repo path"));
        stateKeyLabel = CreateLabel("💾", 2, 1, 2, 1);
        stateValueLabel = CreateLinkLabel(string.Empty, 5, 1, 100, 1, () => OpenPathInExplorer(currentStateRoot, "state path"));
        runningStatLabel = CreateLabel(string.Empty, 4, 2, 4, 1);
        stoppedStatLabel = CreateLabel(string.Empty, 9, 2, 4, 1);
        missingStatLabel = CreateLabel(string.Empty, 14, 2, 4, 1);
        refreshTimeLabel = CreateLabel(string.Empty, 20, 2, Dim.Fill(), 1);
        statusLabel = CreateLabel(string.Empty, 0, Pos.AnchorEnd(1), Dim.Fill(), 1);
        detailsTitleLabel = CreateLabel(string.Empty, 0, 0, Dim.Fill(), 1);
        detailsHealthLabel = CreateLabel(string.Empty, 0, 1, Dim.Fill(), 2);
        detailsAwarenessLabel = CreateLabel(string.Empty, 0, DetailsHeaderHeight, Dim.Fill(), DetailsAwarenessHeight);
        runtimeMetricLabel = CreateMetricLabel(0);
        gitMetricLabel = CreateMetricLabel(1);
        prMetricLabel = CreateMetricLabel(2);
        portsMetricLabel = CreateMetricLabel(3);

        instancesFrame = new FrameView
        {
            Title = "[1] Instances",
            X = 0,
            Y = Pos.Bottom(summaryView),
            Width = 36,
            Height = Dim.Fill(1),
        };

        detailsFrame = new FrameView
        {
            Title = "[2] Details",
            X = Pos.Right(instancesFrame),
            Y = Pos.Bottom(summaryView),
            Width = Dim.Fill(),
            Height = Dim.Fill(1),
        };

        processesFrame = new FrameView
        {
            Title = "[3] Processes",
            X = 0,
            Y = Pos.AnchorEnd(ProcessesPanelAnchorOffset),
            Width = Dim.Fill(),
            Height = ProcessesPanelHeight,
        };

        logFrame = new FrameView
        {
            Title = "[4] Logs",
            X = 0,
            Y = Pos.AnchorEnd(11),
            Width = Dim.Fill(),
            Height = 10,
        };

        instancesListView = new ListView { Width = Dim.Fill(), Height = Dim.Fill() };
        instancesListView.SetSource(instanceItems);
        instancesListView.SelectedItemChanged += (_, args) =>
        {
            if (suppressSelectionChanged)
            {
                return;
            }

            controller.SelectInstanceByIndex(args.Item);
            activePanel = PanelId.Instances;
            TryFocus(instancesListView);
            RefreshViews();
        };

        processesListView = new ListView { Width = Dim.Fill(), Height = Dim.Fill() };
        processesListView.SetSource(processItems);
        processesListView.SelectedItemChanged += (_, args) =>
        {
            if (suppressSelectionChanged)
            {
                return;
            }

            controller.SelectProcessByIndex(args.Item);
            activePanel = PanelId.Processes;
            TryFocus(processesListView);
            RefreshViews();
        };

        detailsTextView = new SegmentedTextView([])
        {
            X = 0,
            Y = DetailsHeaderHeight + DetailsAwarenessHeight + DetailsMetricsHeight,
            Width = Dim.Fill(),
            Height = Dim.Fill(DetailsHeaderHeight + DetailsAwarenessHeight + DetailsMetricsHeight + ProcessesPanelAnchorOffset),
        };

        logTextView = new TextView
        {
            Width = Dim.Fill(),
            Height = Dim.Fill(),
            ReadOnly = true,
            WordWrap = false,
        };

        statusBar = new StatusBar([]);

        summaryView.Add(repoKeyLabel);
        summaryView.Add(repoValueLabel);
        summaryView.Add(stateKeyLabel);
        summaryView.Add(stateValueLabel);
        summaryView.Add(runningStatLabel);
        summaryView.Add(stoppedStatLabel);
        summaryView.Add(missingStatLabel);
        summaryView.Add(refreshTimeLabel);
        window.Add(summaryView);
        window.Add(instancesFrame);
        window.Add(detailsFrame);
        window.Add(logFrame);
        window.Add(statusLabel);
        instancesFrame.Add(instancesListView);
        detailsFrame.Add(detailsTitleLabel);
        detailsFrame.Add(detailsHealthLabel);
        detailsFrame.Add(detailsAwarenessLabel);
        detailsFrame.Add(runtimeMetricLabel);
        detailsFrame.Add(gitMetricLabel);
        detailsFrame.Add(prMetricLabel);
        detailsFrame.Add(portsMetricLabel);
        detailsFrame.Add(detailsTextView);
        detailsFrame.Add(processesFrame);
        processesFrame.Add(processesListView);
        logFrame.Add(logTextView);

        topLevel!.Add(window);
        topLevel.Add(statusBar);

        AttachFocusTracking(instancesListView, PanelId.Instances);
        AttachFocusTracking(detailsTextView, PanelId.Details);
        AttachFocusTracking(processesListView, PanelId.Processes);
        AttachFocusTracking(logTextView, PanelId.Logs);
        RegisterShellShortcutRouting();
    }

    private void RegisterShellShortcutRouting()
    {
        Application.KeyDown += (_, key) =>
        {
            if (HandleShellShortcutKey(key))
            {
                key.Handled = true;
            }
        };
    }

    private bool HandleShellShortcutKey(Key key)
    {
        if (IsReservedControlKey(key))
        {
            return false;
        }

        var keyToken = TerminalGuiKeyNormalizer.Normalize(key);
        if (string.IsNullOrWhiteSpace(keyToken))
        {
            return false;
        }

        if (controller.State.IsBusy
            && string.Equals(keyToken, "q", StringComparison.OrdinalIgnoreCase)
            && TryCancelActiveOperationAndRequestQuit())
        {
            return true;
        }

        if (Application.Top is not null && topLevel is not null && !topLevel.IsCurrentTop)
        {
            return false;
        }

        if (!keyboardRouter.TryRoute(keyToken, GetPanelContext(), out var command))
        {
            return false;
        }

        ExecuteCommand(command);
        return true;
    }

    private static bool IsReservedControlKey(Key key)
        => key.KeyCode == Key.CursorUp.KeyCode
            || key.KeyCode == Key.CursorDown.KeyCode
            || key.KeyCode == Key.CursorLeft.KeyCode
            || key.KeyCode == Key.CursorRight.KeyCode
            || key.KeyCode == Key.Home.KeyCode
            || key.KeyCode == Key.End.KeyCode
            || key.KeyCode == Key.PageUp.KeyCode
            || key.KeyCode == Key.PageDown.KeyCode
            || key.KeyCode == Key.Enter.KeyCode;

    private void AttachFocusTracking(View view, PanelId panelId)
    {
        view.HasFocusChanged += (_, args) =>
        {
            if (!args.NewValue || activePanel == panelId)
            {
                return;
            }

            activePanel = panelId;
            RunOnUiThread(RefreshViews);
        };
    }

    private void ExecuteCommand(WorktreeCommand command)
    {
        var plan = commandPlanner.Plan(command, GetPanelContext());
        if (!plan.IsEnabled)
        {
            RefreshViews();
            return;
        }

        switch (plan.Kind)
        {
            case CommandExecutionKind.FocusPanel:
                FocusPanel(plan.TargetPanel ?? activePanel);
                break;
            case CommandExecutionKind.ShowCommandPalette:
                ShowCommandPalette();
                break;
            case CommandExecutionKind.ShowHelp:
                OpenTextDialog("Help", helpPresenter.Build(GetPanelContext()).Text, 72, 22);
                break;
            case CommandExecutionKind.Refresh:
                RunBackgroundAction(token => controller.RefreshAsync(includeMetadataRefresh: true, cancellationToken: token), "Refreshing dashboard...");
                break;
            case CommandExecutionKind.Quit:
                if (topLevel is not null)
                {
                    Application.RequestStop(topLevel);
                }
                break;
            case CommandExecutionKind.ShowCreateDialog:
                ShowCreateDialog();
                break;
            case CommandExecutionKind.ShowAdoptDialog:
                ShowAdoptDialog();
                break;
            case CommandExecutionKind.ShowStartDialog:
                ShowStartDialog();
                break;
            case CommandExecutionKind.ShowStopDialog:
                ShowStopDialog();
                break;
            case CommandExecutionKind.ShowRemoveDialog:
                ShowRemoveDialog();
                break;
            case CommandExecutionKind.StartProcess:
                StartSelectedProcess();
                break;
            case CommandExecutionKind.RestartProcess:
                RestartSelectedProcess();
                break;
            case CommandExecutionKind.StopProcess:
                StopSelectedProcess();
                break;
            case CommandExecutionKind.ExecuteFetchPull:
                ExecuteFetchPull();
                break;
            case CommandExecutionKind.ShowRebuildDialog:
                ShowRebuildDialog();
                break;
            case CommandExecutionKind.CycleLogs:
                controller.SelectNextProcess();
                RefreshViews();
                break;
            case CommandExecutionKind.ShowOpenDialog:
                ShowOpenDialog();
                break;
            case CommandExecutionKind.ShowDoctorDialog:
                ShowDoctorDialog();
                break;
            case CommandExecutionKind.ShowThemesDialog:
                ShowThemeDialog();
                break;
            case CommandExecutionKind.ShowLogInspector:
                ShowLogInspector();
                break;
        }
    }

    private void ApplyResponsiveLayout()
    {
        if (instancesFrame is null || detailsFrame is null || processesFrame is null || logFrame is null || topLevel is null)
        {
            return;
        }

        var layout = ShellLayoutPlanner.Build(topLevel.Frame.Width, activePanel);
        isCompact = layout.IsCompact;
        activePanel = layout.ActivePanel;
        logFrame.Visible = layout.ShowLogsPanel;
        logFrame.Y = Pos.AnchorEnd(layout.LogHeight + 1);
        logFrame.Height = layout.LogHeight;
        instancesFrame.Width = layout.InstancesWidth;
        instancesFrame.Height = Dim.Fill(layout.LogHeight + 1);
        detailsFrame.Height = Dim.Fill(layout.LogHeight + 1);
        processesFrame.Y = Pos.AnchorEnd(ProcessesPanelAnchorOffset);
    }

    private void RefreshViews()
    {
        ApplyResponsiveLayout();

        if (summaryView is null || repoKeyLabel is null || repoValueLabel is null || stateKeyLabel is null || stateValueLabel is null || runningStatLabel is null
            || stoppedStatLabel is null || missingStatLabel is null || refreshTimeLabel is null || statusLabel is null || detailsTitleLabel is null || detailsHealthLabel is null || detailsAwarenessLabel is null
            || runtimeMetricLabel is null || gitMetricLabel is null || prMetricLabel is null || portsMetricLabel is null
            || instancesListView is null || processesListView is null || detailsTextView is null || logTextView is null
            || instancesFrame is null || detailsFrame is null || processesFrame is null || logFrame is null)
        {
            return;
        }

        WorktreeManagerThemes.Apply(currentTheme);

        var presentation = dashboardPresenter.Build(controller.State, activePanel, isCompact);
        var panelTitles = panelTitlePresenter.Build(GetPanelContext());
        var summaryViewModel = summaryPresenter.Build(controller.State, currentRepoRoot, currentStateRoot);

        currentRepoRoot = controller.State.Snapshot.StartupContext.RepoRoot;
        currentStateRoot = controller.State.Snapshot.StartupContext.StateRoot;

        // Update header with rich summary
        repoValueLabel.Text = summaryViewModel.RepoPath;
        stateValueLabel.Text = summaryViewModel.StatePath;

        // Update stat labels with color-coded values
        runningStatLabel.Text = summaryViewModel.RunningCount ?? string.Empty;
        stoppedStatLabel.Text = summaryViewModel.StoppedCount ?? string.Empty;
        missingStatLabel.Text = summaryViewModel.MissingCount ?? string.Empty;
        refreshTimeLabel.Text = "  " + summaryViewModel.RefreshTime;

        statusLabel.Text = presentation.StatusBanner.Text;
        detailsTitleLabel.Text = presentation.DetailsHeaderText;
        detailsHealthLabel.Text = presentation.HealthBanner.Text;
        detailsAwarenessLabel.Text = presentation.AwarenessBanner.Text;
        ApplyMetric(runtimeMetricLabel, presentation.Metrics[0]);
        ApplyMetric(gitMetricLabel, presentation.Metrics[1]);
        ApplyMetric(prMetricLabel, presentation.Metrics[2]);
        ApplyMetric(portsMetricLabel, presentation.Metrics[3]);
        detailsTextView?.UpdateLines(presentation.StyledDetailsLines);
        logTextView.Text = presentation.LogText;

        ReplaceItems(instancesListView, ref instanceItems, presentation.InstanceItems.Select(item => item.Text).ToList());
        ReplaceItems(processesListView, ref processItems, presentation.ProcessItems.Select(item => item.Text).ToList());

        suppressSelectionChanged = true;
        try
        {
            instancesListView.SelectedItem = presentation.SelectedInstanceIndex >= 0 && presentation.SelectedInstanceIndex < instanceItems.Count
                ? presentation.SelectedInstanceIndex
                : -1;
            processesListView.SelectedItem = presentation.SelectedProcessIndex >= 0 && presentation.SelectedProcessIndex < processItems.Count
                ? presentation.SelectedProcessIndex
                : -1;
        }
        finally
        {
            suppressSelectionChanged = false;
        }

        instancesFrame.Title = panelTitles.InstancesTitle;
        detailsFrame.Title = panelTitles.DetailsTitle;
        processesFrame.Title = panelTitles.ProcessesTitle;
        logFrame.Title = panelTitles.LogsTitle;
        logFrame.Visible = presentation.ShowLogsPanel;
        ApplyThemeToShell(presentation);
        RebuildFooter();
        EnsureActivePanelFocus();
        if (Application.Top is not null)
        {
            Application.Wakeup();
        }
    }

    private void FocusPanel(PanelId panelId, bool refresh = true)
    {
        activePanel = panelId;

        switch (panelId)
        {
            case PanelId.Instances:
                TryFocus(instancesListView);
                break;
            case PanelId.Details:
                TryFocus(detailsTextView);
                break;
            case PanelId.Processes:
                TryFocus(processesListView);
                break;
            case PanelId.Logs:
                if (!isCompact)
                {
                    TryFocus(logTextView);
                }
                break;
        }

        if (refresh)
        {
            RefreshViews();
        }
    }

    private void ShowCommandPalette()
    {
        var dialog = CreateDialog("Command Palette", 90, 22);
        var filterField = new TextField { X = 1, Y = 1, Width = 34 };
        var listView = new ListView { X = 1, Y = 3, Width = 34, Height = Dim.Fill(5) };
        var descriptionView = new TextView
        {
            X = Pos.Right(listView) + 1,
            Y = 3,
            Width = Dim.Fill(2),
            Height = Dim.Fill(5),
            ReadOnly = true,
            WordWrap = true,
        };
        var items = new ObservableCollection<string>();
        listView.SetSource(items);
        var viewModel = commandPalettePresenter.Build(GetPanelContext(), filter: null, selectedIndex: 0);
        var isClosing = false;
        var suppressRun = false;

        void ClosePalette()
        {
            if (isClosing)
            {
                return;
            }

            isClosing = true;
            Application.RequestStop(dialog);
        }

        void RefreshEntries()
        {
            viewModel = commandPalettePresenter.Build(GetPanelContext(), filterField.Text?.ToString(), listView.SelectedItem);
            ReplaceItems(items, viewModel.Entries.Select(entry => $"{entry.KeyText,-10} {entry.Name}").ToList());
            listView.SelectedItem = viewModel.SelectedIndex;
            descriptionView.Text = viewModel.DescriptionText;
        }

        listView.SelectedItemChanged += (_, args) =>
        {
            viewModel = commandPalettePresenter.Build(GetPanelContext(), filterField.Text?.ToString(), args.Item);
            descriptionView.Text = viewModel.DescriptionText;
        };
        listView.OpenSelectedItem += (_, args) =>
        {
            if (args.Item < 0 || args.Item >= viewModel.Entries.Count)
            {
                return;
            }

            var command = viewModel.Entries[args.Item].Command;
            if (command == WorktreeCommand.Themes)
            {
                ShowThemePickerInPalette(dialog, listView, descriptionView);
                return;
            }

            ClosePalette();
            ExecuteCommand(command);
        };
        filterField.TextChanged += (_, _) => RefreshEntries();

        dialog.Add(CreateLabel("Filter", 1, 0, 16, 1));
        dialog.Add(filterField);
        dialog.Add(listView);
        dialog.Add(descriptionView);
        var runButton = CreateButton("Run", Pos.Center() - 10, Pos.AnchorEnd(2), () =>
        {
            if (isClosing || suppressRun)
            {
                return;
            }

            if (listView.SelectedItem < 0 || listView.SelectedItem >= viewModel.Entries.Count)
            {
                return;
            }

            var command = viewModel.Entries[listView.SelectedItem].Command;
            if (command == WorktreeCommand.Themes)
            {
                ShowThemePickerInPalette(dialog, listView, descriptionView);
                return;
            }

            ClosePalette();
            ExecuteCommand(command);
        }, true);
        dialog.Add(runButton);
        var cancelButton = CreateButton("Cancel", Pos.Center() + 2, Pos.AnchorEnd(2), () =>
        {
            suppressRun = true;
            ClosePalette();
        });
        dialog.Add(cancelButton);

        // Prevent global shortcuts from firing when Command Palette is open
        dialog.KeyDown += (_, args) =>
        {
            if (args.KeyCode == Key.Esc.KeyCode)
            {
                args.Handled = true;
                suppressRun = true;
                ClosePalette();
            }
        };

        ApplyThemeToDialog(dialog);
        RefreshEntries();
        Application.Run(dialog);
    }

    private void ShowThemePickerInPalette(Dialog parentDialog, ListView commandList, TextView descriptionView)
    {
        var originalTheme = currentTheme;
        var themeDialog = CreateDialog("Select Theme", 78, 18);
        var listView = new ListView { X = 1, Y = 1, Width = 22, Height = 12 };
        listView.SetSource(new ObservableCollection<string>(WorktreeManagerThemes.All.Select(theme => theme.DisplayName).ToList()));
        listView.SelectedItem = WorktreeManagerThemes.All
            .Select((theme, index) => new { theme, index })
            .FirstOrDefault(entry => entry.theme.Id == currentTheme.Id)
            ?.index ?? 0;

        var previewLabel = CreateLabel(BuildThemePreviewText(currentTheme), 25, 1, 48, 5);
        var themeDescriptionView = new TextView
        {
            X = 25,
            Y = 7,
            Width = 48,
            Height = 6,
            ReadOnly = true,
            WordWrap = true,
            Text = currentTheme.Description,
        };

        listView.SelectedItemChanged += (_, args) =>
        {
            if (args.Item < 0 || args.Item >= WorktreeManagerThemes.All.Count)
            {
                return;
            }

            currentTheme = WorktreeManagerThemes.All[args.Item];
            previewLabel.Text = BuildThemePreviewText(currentTheme);
            themeDescriptionView.Text = currentTheme.Description;
            RefreshViews();
        };

        var isClosing = false;

        void CloseThemePicker(bool applyTheme)
        {
            if (isClosing)
            {
                return;
            }

            isClosing = true;
            if (!applyTheme)
            {
                currentTheme = originalTheme;
                RefreshViews();
            }

            Application.RequestStop(themeDialog);
        }

        themeDialog.Add(listView);
        themeDialog.Add(previewLabel);
        themeDialog.Add(themeDescriptionView);
        var applyButton = CreateButton("Apply", Pos.Center() - 10, Pos.AnchorEnd(2), () =>
        {
            themeSettingsStore?.SaveThemeId(currentTheme.Id);
            controller.State.SetStatus($"Theme set to {currentTheme.DisplayName}.");
            CloseThemePicker(applyTheme: true);
            RefreshViews();
        }, true);
        themeDialog.Add(applyButton);
        var cancelButton = CreateButton("Cancel", Pos.Center() + 2, Pos.AnchorEnd(2), () =>
        {
            CloseThemePicker(applyTheme: false);
        });
        themeDialog.Add(cancelButton);
        themeDialog.KeyDown += (_, args) =>
        {
            if (args.KeyCode != Key.Esc.KeyCode)
            {
                return;
            }

            args.Handled = true;
            CloseThemePicker(applyTheme: false);
        };
        ApplyThemeToDialog(themeDialog);
        Application.Run(themeDialog);
    }

    private void ShowCreateDialog()
    {
        RunBackgroundAction(async cancellationToken =>
        {
            var branches = await controller.GetRemoteBranchesAsync(cancellationToken);
            RunOnUiThread(() => OpenCreateDialog(branches));
        }, "Loading branches...");
    }

    private void OpenCreateDialog(IReadOnlyList<string> branches)
    {
        var dialog = CreateDialog("Create Worktree", 96, 25);
        var filterField = new TextField { X = 1, Y = 1, Width = 34 };
        var branchList = new ListView { X = 1, Y = 3, Width = 34, Height = 12 };
        var localBranchField = new TextField { X = 42, Y = 4, Width = 48 };
        var pathField = new TextField { X = 42, Y = 8, Width = 48 };
        var items = new ObservableCollection<string>();
        branchList.SetSource(items);
        var filteredBranches = branches.ToList();
        var localBranchManuallyEdited = false;
        var isProgrammaticUpdate = false;

        void RefreshBranches()
        {
            var previousSelectedBranch = branchList.SelectedItem >= 0 && branchList.SelectedItem < filteredBranches.Count
                ? filteredBranches[branchList.SelectedItem]
                : null;

            filteredBranches = branches
                .Where(branch => branch.Contains(filterField.Text?.ToString() ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                .OrderBy(branch => branch, StringComparer.OrdinalIgnoreCase)
                .ToList();

            ReplaceItems(items, filteredBranches);

            if (previousSelectedBranch is not null)
            {
                var newIndex = filteredBranches.IndexOf(previousSelectedBranch);
                branchList.SelectedItem = newIndex >= 0 ? newIndex : 0;
            }
            else
            {
                branchList.SelectedItem = filteredBranches.Count == 0 ? -1 : 0;
            }

            UpdateLocalBranchFromSelection();
        }

        void UpdateLocalBranchFromSelection()
        {
            if (localBranchManuallyEdited)
            {
                return;
            }

            var selectedIndex = branchList.SelectedItem;
            if (selectedIndex < 0 || selectedIndex >= filteredBranches.Count)
            {
                return;
            }

            isProgrammaticUpdate = true;
            localBranchField.Text = filteredBranches[selectedIndex].Replace("origin/", string.Empty, StringComparison.OrdinalIgnoreCase);
            isProgrammaticUpdate = false;
        }

        branchList.SelectedItemChanged += (_, args) =>
        {
            if (args.Item < 0 || args.Item >= filteredBranches.Count)
            {
                return;
            }

            UpdateLocalBranchFromSelection();
        };

        localBranchField.TextChanged += (_, _) =>
        {
            if (!isProgrammaticUpdate)
            {
                localBranchManuallyEdited = true;
            }
        };

        filterField.TextChanged += (_, _) => RefreshBranches();

        dialog.Add(CreateLabel("Filter", 1, 0, 12, 1));
        dialog.Add(filterField);
        dialog.Add(branchList);
        dialog.Add(CreateLabel("Local Branch", 42, 3, 20, 1));
        dialog.Add(localBranchField);
        dialog.Add(CreateLabel("Custom Path", 42, 7, 20, 1));
        dialog.Add(pathField);
        dialog.Add(CreateLabel("Select a remote branch. Override the local branch name or path only when needed.", 42, 11, 48, 5));
        dialog.Add(CreateButton("Create", Pos.Center() - 12, Pos.AnchorEnd(2), () =>
        {
            if (branchList.SelectedItem < 0 || branchList.SelectedItem >= filteredBranches.Count)
            {
                MessageBox.ErrorQuery("Branch Required", "Select a remote branch to create from.", "OK");
                return;
            }

            RunDialogBackgroundAction(
                async () =>
                {
                    await controller.CreateAsync(
                        new CreateInstanceRequest(
                            filteredBranches[branchList.SelectedItem],
                            EmptyToNull(localBranchField.Text?.ToString()),
                            EmptyToNull(pathField.Text?.ToString())));
                    RunOnUiThread(() => Application.RequestStop(dialog));
                },
                "Creating worktree...");
        }, true));
        dialog.Add(CreateButton("Cancel", Pos.Center() + 2, Pos.AnchorEnd(2), () => Application.RequestStop(dialog)));
        ApplyThemeToDialog(dialog);
        RefreshBranches();
        Application.Run(dialog);
    }

    private void ShowAdoptDialog()
    {
        RunBackgroundAction(async cancellationToken =>
        {
            var branches = await controller.GetRemoteBranchesAsync(cancellationToken);
            RunOnUiThread(() => OpenAdoptDialog(controller.State.Snapshot.UnmanagedWorktrees, branches));
        }, "Loading adoption options...");
    }

    private void OpenAdoptDialog(IReadOnlyList<GitWorktreeInfo> unmanagedWorktrees, IReadOnlyList<string> branches)
    {
        if (unmanagedWorktrees.Count == 0)
        {
            MessageBox.Query("Adopt Worktree", "No unmanaged worktrees were detected.", "OK");
            return;
        }

        var dialog = CreateDialog("Adopt Worktree", 102, 25);
        var worktreeList = new ListView { X = 1, Y = 2, Width = 40, Height = 12 };
        var pathField = new TextField { X = 1, Y = 17, Width = 40 };
        var remoteFilterField = new TextField { X = 46, Y = 1, Width = 46 };
        var remoteList = new ListView { X = 46, Y = 3, Width = 46, Height = 11 };
        var worktreeItems = new ObservableCollection<string>();
        var remoteItems = new ObservableCollection<string>();
        worktreeList.SetSource(worktreeItems);
        remoteList.SetSource(remoteItems);

        var filteredWorktrees = unmanagedWorktrees.OrderBy(worktree => worktree.Path, StringComparer.OrdinalIgnoreCase).ToList();
        var filteredBranches = branches.OrderBy(branch => branch, StringComparer.OrdinalIgnoreCase).ToList();

        ReplaceItems(worktreeItems, filteredWorktrees.Select(worktree => $"{worktree.Path}  [{worktree.Branch ?? "detached"}]").ToList());
        ReplaceItems(remoteItems, filteredBranches);

        worktreeList.SelectedItemChanged += (_, args) =>
        {
            if (args.Item >= 0 && args.Item < filteredWorktrees.Count)
            {
                pathField.Text = filteredWorktrees[args.Item].Path;
            }
        };
        remoteFilterField.TextChanged += (_, _) =>
        {
            filteredBranches = branches
                .Where(branch => branch.Contains(remoteFilterField.Text?.ToString() ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                .OrderBy(branch => branch, StringComparer.OrdinalIgnoreCase)
                .ToList();
            ReplaceItems(remoteItems, filteredBranches);
            remoteList.SelectedItem = filteredBranches.Count == 0 ? -1 : 0;
        };

        dialog.Add(CreateLabel("Detected unmanaged worktrees", 1, 0, 40, 1));
        dialog.Add(worktreeList);
        dialog.Add(CreateLabel("Path", 1, 16, 10, 1));
        dialog.Add(pathField);
        dialog.Add(CreateLabel("Remote branch filter", 46, 0, 24, 1));
        dialog.Add(remoteFilterField);
        dialog.Add(CreateLabel("Remote branch options", 46, 2, 24, 1));
        dialog.Add(remoteList);
        dialog.Add(CreateButton("Adopt", Pos.Center() - 12, Pos.AnchorEnd(2), () =>
        {
            var path = EmptyToNull(pathField.Text?.ToString());
            if (path is null)
            {
                MessageBox.ErrorQuery("Path Required", "Select or enter a worktree path to adopt.", "OK");
                return;
            }

            var selectedRemote = remoteList.SelectedItem >= 0 && remoteList.SelectedItem < filteredBranches.Count
                ? filteredBranches[remoteList.SelectedItem]
                : null;

            RunDialogBackgroundAction(
                async () =>
                {
                    await controller.AdoptAsync(new AdoptWorktreeRequest(path, EmptyToNull(selectedRemote)));
                    RunOnUiThread(() => Application.RequestStop(dialog));
                },
                "Adopting worktree...");
        }, true));
        dialog.Add(CreateButton("Cancel", Pos.Center() + 2, Pos.AnchorEnd(2), () => Application.RequestStop(dialog)));
        ApplyThemeToDialog(dialog);
        worktreeList.SelectedItem = 0;
        remoteList.SelectedItem = filteredBranches.Count == 0 ? -1 : 0;
        Application.Run(dialog);
    }

    private void ShowStartDialog()
    {
        var selection = TryGetSelection();
        if (selection is null)
        {
            return;
        }

        var dialog = CreateDialog("Start Instance", 70, 21);
        StartInstanceRequest? request = null;
        var angularCheck = new CheckBox { Text = "Angular client", X = 1, Y = 4, Width = 30, CheckedState = CheckState.Checked };
        var webApiCheck = new CheckBox { Text = "Web API", X = 1, Y = 6, Width = 30, CheckedState = CheckState.Checked };
        var azuriteCheck = new CheckBox { Text = "Azurite", X = 1, Y = 8, Width = 30, CheckedState = CheckState.Checked };
        var workersCheck = new CheckBox { Text = "Document processor workers", X = 1, Y = 10, Width = 30, CheckedState = CheckState.UnChecked };
        var serviceCheck = new CheckBox { Text = "UnifiedPlatform.Service", X = 1, Y = 12, Width = 30, CheckedState = CheckState.UnChecked };
        var indexerCheck = new CheckBox { Text = "ProjectLocator indexer", X = 1, Y = 14, Width = 30, CheckedState = CheckState.UnChecked };

        dialog.Add(CreateLabel("Start launches only the checked services for the selected worktree.", 1, 1, 62, 2));
        dialog.Add(CreateLabel($"Selected: {controller.State.SelectedInstance?.Record.LocalBranch ?? selection.InstanceId ?? string.Empty}", 1, 2, 62, 1));
        dialog.Add(angularCheck);
        dialog.Add(webApiCheck);
        dialog.Add(azuriteCheck);
        dialog.Add(workersCheck);
        dialog.Add(serviceCheck);
        dialog.Add(indexerCheck);
        dialog.Add(CreateButton("Start", Pos.Center() - 12, Pos.AnchorEnd(2), () =>
        {
            request = new StartInstanceRequest(
                selection,
                angularCheck.CheckedState == CheckState.Checked,
                webApiCheck.CheckedState == CheckState.Checked,
                azuriteCheck.CheckedState == CheckState.Checked,
                workersCheck.CheckedState == CheckState.Checked,
                serviceCheck.CheckedState == CheckState.Checked,
                indexerCheck.CheckedState == CheckState.Checked);
            Application.RequestStop(dialog);
        }, true));
        dialog.Add(CreateButton("Cancel", Pos.Center() + 2, Pos.AnchorEnd(2), () => Application.RequestStop(dialog)));
        ApplyThemeToDialog(dialog);
        Application.Run(dialog);

        if (request is null)
        {
            return;
        }

        RunBackgroundAction(
            (progress, cancellationToken) => controller.StartAsync(request, progress, cancellationToken),
            "Starting instance...",
            "Start canceled.");
    }

    private void ShowStopDialog()
    {
        var selection = TryGetSelection();
        if (selection is null)
        {
            return;
        }

        if (MessageBox.Query("Stop Instance", "Stop the selected instance?", "Cancel", "Stop") == 1)
        {
            RunBackgroundAction(token => controller.StopAsync(new StopInstanceRequest(selection), token), "Stopping instance...");
        }
    }

    private void ShowRemoveDialog()
    {
        var selection = TryGetSelection();
        if (selection is null)
        {
            return;
        }

        var dialog = CreateDialog("Remove Instance", 78, 16);
        var dropDatabaseCheck = new CheckBox { Text = "Drop per-instance database", X = 1, Y = 7, Width = 28, CheckedState = CheckState.UnChecked };

        dialog.Add(CreateLabel("Remove unregisters the instance, stops managed processes, and deletes the worktree.", 1, 1, 70, 3));
        dialog.Add(dropDatabaseCheck);
        dialog.Add(CreateButton("Remove", Pos.Center() - 12, Pos.AnchorEnd(2), () =>
        {
            Application.RequestStop(dialog);
            RunBackgroundAction(
                token => controller.RemoveAsync(new RemoveInstanceRequest(selection, dropDatabaseCheck.CheckedState == CheckState.Checked), token),
                "Removing instance...");
        }, true));
        dialog.Add(CreateButton("Cancel", Pos.Center() + 2, Pos.AnchorEnd(2), () => Application.RequestStop(dialog)));
        ApplyThemeToDialog(dialog);
        Application.Run(dialog);
    }

    private void ShowRebuildDialog()
    {
        var selection = TryGetSelection();
        if (selection is null)
        {
            return;
        }

        if (MessageBox.Query("Rebuild Database", "Rebuild the selected instance database?", "Cancel", "Rebuild") == 1)
        {
            RunBackgroundAction(token => controller.RebuildDatabaseAsync(new RebuildDatabaseRequest(selection), token), "Rebuilding database...");
        }
    }

    private void ExecuteFetchPull()
    {
        var selection = TryGetSelection();
        if (selection is null)
        {
            return;
        }

        RunBackgroundAction(token => controller.FetchPullAsync(new FetchPullRequest(selection), token), "Fetching and pulling...");
    }

    private void StartSelectedProcess()
    {
        var selection = TryGetProcessSelection();
        if (selection is null)
        {
            return;
        }

        RunBackgroundAction(
            token => controller.StartProcessAsync(selection, token),
            $"Starting {selection.ProcessKind}...");
    }

    private void StopSelectedProcess()
    {
        var selection = TryGetProcessSelection();
        if (selection is null)
        {
            return;
        }

        RunBackgroundAction(
            token => controller.StopProcessAsync(selection, token),
            $"Stopping {selection.ProcessKind}...");
    }

    private void RestartSelectedProcess()
    {
        var selection = TryGetProcessSelection();
        if (selection is null)
        {
            return;
        }

        RunBackgroundAction(
            token => controller.RestartProcessAsync(selection, token),
            $"Restarting {selection.ProcessKind}...");
    }

    private void ShowOpenDialog()
    {
        var selection = TryGetSelection();
        if (selection is null)
        {
            return;
        }

        var dialog = CreateDialog("Open", 56, 15);
        var radioGroup = new RadioGroup
        {
            X = 1,
            Y = 1,
            Width = 28,
            Height = OpenTargetOptions.Count + 1,
            RadioLabels = OpenTargetOptions.Select(option => option.Label).ToArray(),
            SelectedItem = 0,
        };

        var result = false;
        var isOpenClicked = false;

        dialog.Add(radioGroup);

        var openButton = CreateButton("Open", Pos.Center() - 10, Pos.AnchorEnd(2), () =>
        {
            if (isOpenClicked)
            {
                return;
            }
            isOpenClicked = true;
            result = true;
            Application.RequestStop(dialog);
        }, true);

        var cancelButton = CreateButton("Cancel", Pos.Center() + 2, Pos.AnchorEnd(2), () =>
        {
            result = false;
            Application.RequestStop(dialog);
        });

        // Handle Escape key to cancel
        dialog.KeyDown += (sender, args) =>
        {
            if (args.KeyCode == Key.Esc.KeyCode)
            {
                result = false;
                args.Handled = true;
                Application.RequestStop(dialog);
            }
        };

        dialog.Add(openButton);
        dialog.Add(cancelButton);
        ApplyThemeToDialog(dialog);

        // Ensure buttons don't trigger each other's actions
        openButton.Accepting += (_, args) =>
        {
            if (isOpenClicked)
            {
                args.Cancel = true;
                return;
            }
            isOpenClicked = true;
            result = true;
            Application.RequestStop(dialog);
        };

        cancelButton.Accepting += (_, _) =>
        {
            result = false;
            Application.RequestStop(dialog);
        };

        Application.Run(dialog);

        if (result)
        {
            RunBackgroundAction(
                token => controller.OpenAsync(new OpenInstanceRequest(selection, ResolveOpenTarget(radioGroup.SelectedItem)), token),
                "Opening tool...");
        }
    }

    private void ShowDoctorDialog()
    {
        RunBackgroundAction(async (_, cancellationToken) =>
        {
            var result = await controller.RunDoctorAsync(cancellationToken);
            RunOnUiThread(() => OpenTextDialog(
                "Doctor",
                string.Join(Environment.NewLine, result.Checks.Select(check => $"{(check.IsSuccess ? "[OK]" : "[!!]")} {check.Name}  {check.Detail}"))));
        }, "Running doctor...");
    }

    private void ShowThemeDialog()
    {
        var originalTheme = currentTheme;
        var dialog = CreateDialog("Themes", 78, 18);
        var listView = new ListView { X = 1, Y = 1, Width = 22, Height = 12 };
        listView.SetSource(new ObservableCollection<string>(WorktreeManagerThemes.All.Select(theme => theme.DisplayName).ToList()));
        listView.SelectedItem = WorktreeManagerThemes.All
            .Select((theme, index) => new { theme, index })
            .FirstOrDefault(entry => entry.theme.Id == currentTheme.Id)
            ?.index ?? 0;

        var previewLabel = CreateLabel(BuildThemePreviewText(currentTheme), 25, 1, 48, 5);
        var descriptionView = new TextView
        {
            X = 25,
            Y = 7,
            Width = 48,
            Height = 6,
            ReadOnly = true,
            WordWrap = true,
            Text = currentTheme.Description,
        };

        listView.SelectedItemChanged += (_, args) =>
        {
            if (args.Item < 0 || args.Item >= WorktreeManagerThemes.All.Count)
            {
                return;
            }

            currentTheme = WorktreeManagerThemes.All[args.Item];
            previewLabel.Text = BuildThemePreviewText(currentTheme);
            descriptionView.Text = currentTheme.Description;
            RefreshViews();
        };

        dialog.Add(listView);
        dialog.Add(previewLabel);
        dialog.Add(descriptionView);
        dialog.Add(CreateButton("Apply", Pos.Center() - 10, Pos.AnchorEnd(2), () =>
        {
            themeSettingsStore?.SaveThemeId(currentTheme.Id);
            controller.State.SetStatus($"Theme set to {currentTheme.DisplayName}.");
            Application.RequestStop(dialog);
            RefreshViews();
        }, true));
        dialog.Add(CreateButton("Cancel", Pos.Center() + 2, Pos.AnchorEnd(2), () =>
        {
            currentTheme = originalTheme;
            RefreshViews();
            Application.RequestStop(dialog);
        }));
        ApplyThemeToDialog(dialog);
        Application.Run(dialog);
    }

    private void ShowLogInspector()
        => OpenLogInspectorDialog(
            "Log Inspector",
            WorktreeLogReader.BuildInspectorLines(controller.State.SelectedProcessKind, controller.State.SelectedProcess),
            140,
            40);

    private void RunDialogBackgroundAction(Func<Task> action, string? busyMessage)
    {
        var previousStatusMessage = controller.State.StatusMessage;
        if (!string.IsNullOrWhiteSpace(busyMessage))
        {
            controller.State.UpdateBusy(busyMessage);
            RefreshViews();
        }

        Task.Run(async () =>
        {
            try
            {
                await action();
                RunOnUiThread(() =>
                {
                    CompleteTransientBusyState(controller.State, busyMessage, previousStatusMessage);
                    RefreshViews();
                });
            }
            catch (Exception exception)
            {
                var errorMessage = GetExceptionMessage(exception);
                errorLog.Write("Background action failure", exception, controller.State.Snapshot.StartupContext.RepoRoot);
                RunOnUiThread(() =>
                {
                    FailTransientBusyState(controller.State, busyMessage, errorMessage);
                    RefreshViews();
                    ShowErrorDialog(exception);
                });
            }
        });
    }

    private void RunBackgroundAction(Func<CancellationToken, Task> action, string? busyMessage, string cancellationMessage = "Operation canceled.")
    {
        if (controller.State.IsBusy)
        {
            MessageBox.ErrorQuery("Busy", "Another operation is currently in progress. Please wait for it to complete.", "OK");
            return;
        }

        var previousStatusMessage = controller.State.StatusMessage;
        if (!string.IsNullOrWhiteSpace(busyMessage))
        {
            controller.State.UpdateBusy(busyMessage);
            RefreshViews();
        }

        var operationCts = new CancellationTokenSource();
        quitRequestedAfterCancellation = false;
        var backgroundTask = Task.Run(async () =>
        {
            try
            {
                await action(operationCts.Token);
                RunOnUiThread(() =>
                {
                    ClearActiveOperation(operationCts);
                    CompleteTransientBusyState(controller.State, busyMessage, previousStatusMessage);
                    RefreshViews();
                    RequestDeferredQuitIfNeeded();
                });
            }
            catch (OperationCanceledException) when (operationCts.IsCancellationRequested)
            {
                RunOnUiThread(() =>
                {
                    ClearActiveOperation(operationCts);
                    CompleteCanceledBusyState(controller.State, cancellationMessage);
                    RefreshViews();
                    RequestDeferredQuitIfNeeded();
                });
            }
            catch (Exception exception)
            {
                var errorMessage = GetExceptionMessage(exception);
                errorLog.Write("Background action failure", exception, controller.State.Snapshot.StartupContext.RepoRoot);
                RunOnUiThread(() =>
                {
                    ClearActiveOperation(operationCts);
                    FailTransientBusyState(controller.State, busyMessage, errorMessage);
                    RefreshViews();
                    ShowErrorDialog(exception);
                    RequestDeferredQuitIfNeeded();
                });
            }
        });
        activeOperationCts = operationCts;
        activeOperationTask = backgroundTask;
    }

    private void RunBackgroundAction(Func<IProgress<string>, CancellationToken, Task> action, string? busyMessage, string cancellationMessage = "Operation canceled.")
    {
        if (controller.State.IsBusy)
        {
            MessageBox.ErrorQuery("Busy", "Another operation is currently in progress. Please wait for it to complete.", "OK");
            return;
        }

        var previousStatusMessage = controller.State.StatusMessage;
        if (!string.IsNullOrWhiteSpace(busyMessage))
        {
            controller.State.UpdateBusy(busyMessage);
            RefreshViews();
        }

        var progress = CreateBusyProgressReporter();

        var operationCts = new CancellationTokenSource();
        quitRequestedAfterCancellation = false;
        var backgroundTask = Task.Run(async () =>
        {
            try
            {
                await action(progress, operationCts.Token);
                RunOnUiThread(() =>
                {
                    ClearActiveOperation(operationCts);
                    CompleteManagedBusyState(controller.State);
                    RefreshViews();
                    RequestDeferredQuitIfNeeded();
                });
            }
            catch (OperationCanceledException) when (operationCts.IsCancellationRequested)
            {
                RunOnUiThread(() =>
                {
                    ClearActiveOperation(operationCts);
                    CompleteCanceledBusyState(controller.State, cancellationMessage);
                    RefreshViews();
                    RequestDeferredQuitIfNeeded();
                });
            }
            catch (Exception exception)
            {
                var errorMessage = GetExceptionMessage(exception);
                errorLog.Write("Background action failure", exception, controller.State.Snapshot.StartupContext.RepoRoot);
                RunOnUiThread(() =>
                {
                    ClearActiveOperation(operationCts);
                    FailManagedBusyState(controller.State, errorMessage);
                    RefreshViews();
                    ShowErrorDialog(exception);
                    RequestDeferredQuitIfNeeded();
                });
            }
        });
        activeOperationCts = operationCts;
        activeOperationTask = backgroundTask;
    }

    internal static void CompleteTransientBusyState(WorktreeDashboardState state, string? busyMessage, string previousStatusMessage)
    {
        if (string.IsNullOrWhiteSpace(busyMessage)
            || !state.IsBusy
            || !string.Equals(state.BusyMessage, busyMessage, StringComparison.Ordinal))
        {
            return;
        }

        state.EndBusy(previousStatusMessage);
    }

    internal static void FailTransientBusyState(WorktreeDashboardState state, string? busyMessage, string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(busyMessage)
            || !state.IsBusy
            || !string.Equals(state.BusyMessage, busyMessage, StringComparison.Ordinal))
        {
            return;
        }

        state.SetError(errorMessage);
    }

    internal static void CompleteManagedBusyState(WorktreeDashboardState state)
    {
        if (state.IsBusy)
        {
            state.EndBusy(state.StatusMessage);
        }
    }

    internal static void FailManagedBusyState(WorktreeDashboardState state, string errorMessage)
    {
        if (state.IsBusy)
        {
            state.SetError(errorMessage);
            return;
        }

        state.SetStatus(errorMessage);
    }

    internal static void CompleteCanceledBusyState(WorktreeDashboardState state, string cancellationMessage)
    {
        if (state.IsBusy)
        {
            state.EndBusy(cancellationMessage);
            return;
        }

        state.SetStatus(cancellationMessage);
    }

    private void OpenTextDialog(string title, string content, int width = 92, int height = 24)
    {
        var dialog = CreateDialog(title, width, height);
        dialog.Add(new TextView
        {
            X = 1,
            Y = 1,
            Width = Dim.Fill(2),
            Height = Dim.Fill(4),
            ReadOnly = true,
            WordWrap = false,
            Text = content,
        });
        dialog.Add(CreateButton("Close", Pos.Center() - 4, Pos.AnchorEnd(2), () => Application.RequestStop(dialog), true));
        ApplyThemeToDialog(dialog);
        Application.Run(dialog);
    }

    private void OpenLogInspectorDialog(string title, IReadOnlyList<LogStyledLine> lines, int width = 92, int height = 24)
    {
        var dialog = CreateDialog(title, ResolveLogInspectorWidth(width), ResolveLogInspectorHeight(height));
        var logView = new HighlightedLogView(lines)
        {
            X = 1,
            Y = 1,
            Width = Dim.Fill(2),
            Height = Dim.Fill(4),
        };

        dialog.Add(logView);
        dialog.Add(CreateButton("Close", Pos.Center() - 4, Pos.AnchorEnd(2), () => Application.RequestStop(dialog), true));
        ApplyThemeToDialog(dialog);
        Application.Run(dialog);
    }

    private int ResolveLogInspectorWidth(int minimumWidth)
    {
        if (topLevel is null)
        {
            return minimumWidth;
        }

        var availableWidth = Math.Max(60, topLevel.Frame.Width - 6);
        return Math.Min(Math.Max(minimumWidth, availableWidth), topLevel.Frame.Width);
    }

    private int ResolveLogInspectorHeight(int minimumHeight)
    {
        if (topLevel is null)
        {
            return minimumHeight;
        }

        var availableHeight = Math.Max(18, topLevel.Frame.Height - 4);
        return Math.Min(Math.Max(minimumHeight, availableHeight), topLevel.Frame.Height);
    }

    private InstanceSelection? TryGetSelection()
    {
        try
        {
            return controller.GetSelectedInstanceSelection();
        }
        catch (Exception exception)
        {
            MessageBox.ErrorQuery("Selection Required", exception.Message, "OK");
            return null;
        }
    }

    private ProcessSelectionRequest? TryGetProcessSelection()
    {
        try
        {
            return controller.GetSelectedProcessSelection();
        }
        catch (Exception exception)
        {
            MessageBox.ErrorQuery("Selection Required", exception.Message, "OK");
            return null;
        }
    }

    private void ApplyThemeToShell(DashboardPresentation presentation)
    {
        if (window is null || summaryView is null || repoKeyLabel is null || repoValueLabel is null || stateKeyLabel is null || stateValueLabel is null || runningStatLabel is null || stoppedStatLabel is null || missingStatLabel is null || refreshTimeLabel is null || statusLabel is null || detailsTitleLabel is null || detailsHealthLabel is null
            || detailsAwarenessLabel is null || runtimeMetricLabel is null || gitMetricLabel is null || prMetricLabel is null
            || portsMetricLabel is null || instancesFrame is null || detailsFrame is null || processesFrame is null
            || logFrame is null || instancesListView is null || processesListView is null || detailsTextView is null
            || logTextView is null || statusBar is null)
        {
            return;
        }

        WorktreeManagerThemes.Apply(currentTheme);

        var activeListScheme = WorktreeManagerThemes.GetScheme("Menu");
        var inactiveListScheme = WorktreeManagerThemes.GetScheme("Base");
        var activeSurfaceScheme = WorktreeManagerThemes.GetScheme("Base");
        var detailSurfaceScheme = WorktreeManagerThemes.GetScheme("DetailSurface");
        var logSurfaceScheme = WorktreeManagerThemes.GetScheme("LogSurface");

        window.ColorScheme = WorktreeManagerThemes.GetScheme("TopLevel");
        summaryView.ColorScheme = WorktreeManagerThemes.GetScheme("TopLevel");
        repoKeyLabel.ColorScheme = WorktreeManagerThemes.GetScheme("Menu");
        stateKeyLabel.ColorScheme = WorktreeManagerThemes.GetScheme("Menu");
        runningStatLabel.ColorScheme = WorktreeManagerThemes.GetScheme("Status");
        stoppedStatLabel.ColorScheme = WorktreeManagerThemes.GetScheme("DetailSurface");
        missingStatLabel.ColorScheme = WorktreeManagerThemes.GetScheme("Error");
        refreshTimeLabel.ColorScheme = WorktreeManagerThemes.GetScheme("LogSurface");
        repoValueLabel.ColorScheme = WorktreeManagerThemes.GetScheme("Menu");
        stateValueLabel.ColorScheme = WorktreeManagerThemes.GetScheme("Menu");
        statusLabel.ColorScheme = ResolveToneColorScheme(presentation.StatusBanner.Tone);
        detailsTitleLabel.ColorScheme = WorktreeManagerThemes.GetScheme("Menu");
        detailsHealthLabel.ColorScheme = ResolveToneColorScheme(presentation.HealthBanner.Tone);
        detailsAwarenessLabel.ColorScheme = ResolveToneColorScheme(presentation.AwarenessBanner.Tone);
        runtimeMetricLabel.ColorScheme = ResolveToneColorScheme(presentation.Metrics[0].Tone);
        gitMetricLabel.ColorScheme = ResolveToneColorScheme(presentation.Metrics[1].Tone);
        prMetricLabel.ColorScheme = ResolveToneColorScheme(presentation.Metrics[2].Tone);
        portsMetricLabel.ColorScheme = ResolveToneColorScheme(presentation.Metrics[3].Tone);
        if (detailsTextView is not null)
        {
            detailsTextView.ColorScheme = activePanel == PanelId.Details ? activeSurfaceScheme : detailSurfaceScheme;
        }
        logTextView.ColorScheme = activePanel == PanelId.Logs ? activeSurfaceScheme : logSurfaceScheme;
        instancesListView.ColorScheme = activePanel == PanelId.Instances ? activeListScheme : inactiveListScheme;
        processesListView.ColorScheme = activePanel == PanelId.Processes ? activeListScheme : inactiveListScheme;
        statusBar.ColorScheme = WorktreeManagerThemes.GetScheme("Menu");
        instancesFrame.ColorScheme = activePanel == PanelId.Instances ? WorktreeManagerThemes.GetScheme("Menu") : WorktreeManagerThemes.GetScheme("NavigationPanel");
        detailsFrame.ColorScheme = activePanel == PanelId.Details ? WorktreeManagerThemes.GetScheme("Menu") : WorktreeManagerThemes.GetScheme("DetailPanel");
        processesFrame.ColorScheme = activePanel == PanelId.Processes ? WorktreeManagerThemes.GetScheme("Menu") : WorktreeManagerThemes.GetScheme("ProcessPanel");
        logFrame.ColorScheme = activePanel == PanelId.Logs ? WorktreeManagerThemes.GetScheme("Menu") : WorktreeManagerThemes.GetScheme("LogPanel");
    }

    private static void ApplyThemeToDialog(Dialog dialog)
    {
        dialog.ColorScheme = WorktreeManagerThemes.GetScheme("Dialog");
        foreach (var subview in dialog.Subviews)
        {
            subview.ColorScheme = subview switch
            {
                Button => WorktreeManagerThemes.GetScheme("Menu"),
                TextView => WorktreeManagerThemes.GetScheme("DetailSurface"),
                ListView => WorktreeManagerThemes.GetScheme("Base"),
                _ => WorktreeManagerThemes.GetScheme("Dialog"),
            };
        }
    }

    private ColorScheme ResolveToneColorScheme(DashboardTone tone)
        => tone switch
        {
            DashboardTone.Good => WorktreeManagerThemes.GetScheme("Status"),
            DashboardTone.Info => WorktreeManagerThemes.GetScheme("Menu"),
            DashboardTone.Warning => WorktreeManagerThemes.GetScheme("StatusBusy"),
            DashboardTone.Danger => WorktreeManagerThemes.GetScheme("Error"),
            _ => WorktreeManagerThemes.GetScheme("DetailSurface"),
        };

    private void RebuildFooter()
    {
        if (topLevel is null || statusBar is null)
        {
            return;
        }

        topLevel.Remove(statusBar);
        statusBar.Dispose();

        var footer = footerPresenter.Build(GetPanelContext());
        var shortcuts = footer.GlobalShortcuts
            .Concat(footer.LocalShortcuts)
            .Where(shortcut => shortcut.IsEnabled)
            .Select(shortcut => new Shortcut(
                ParseShortcutKey(shortcut.KeyText),
                shortcut.Label,
                () => ExecuteCommand(shortcut.Command)));

        statusBar = new StatusBar(shortcuts)
        {
            X = 0,
            Y = Pos.AnchorEnd(1),
            Width = Dim.Fill(),
            Height = 1,
        };
        topLevel.Add(statusBar);
    }

    internal void InitializeShellForTesting(Toplevel host)
    {
        topLevel = host;
        uiThreadId = Environment.CurrentManagedThreadId;
        WorktreeManagerThemes.Apply(currentTheme);
        BuildShell();
    }

    internal static Toplevel EnsureHostToplevel(Toplevel? host)
        => host ?? new Toplevel
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill(),
        };

    internal void RefreshViewsForTesting()
        => RefreshViews();

    internal void FocusPanelForTesting(PanelId panelId, bool refresh = true)
        => FocusPanel(panelId, refresh);

    internal IReadOnlyList<string> GetProcessItemsForTesting()
        => processItems.ToList();

    internal int GetSelectedProcessIndexForTesting()
        => processesListView?.SelectedItem ?? -1;

    internal void SendProcessListKeyForTesting(Key key)
    {
        TryFocus(processesListView);
        processesListView?.NewKeyDownEvent(key);
    }

    internal void SendShellKeyForTesting(Key key)
        => HandleShellShortcutKey(key);

    internal void SendGlobalKeyForTesting(Key key)
        => SendShellKeyForTesting(key);

    internal PanelId GetActivePanelForTesting()
        => activePanel;

    internal void StartCancelableOperationForTesting(string busyMessage = "Starting instance...")
    {
        controller.State.BeginBusy(busyMessage);
        activeOperationCts = new CancellationTokenSource();
        activeOperationTask = Task.Delay(System.Threading.Timeout.Infinite, activeOperationCts.Token);
    }

    internal bool IsActiveOperationCancellationRequestedForTesting()
        => activeOperationCts?.IsCancellationRequested ?? false;

    internal bool IsQuitRequestedAfterCancellationForTesting()
        => quitRequestedAfterCancellation;

    internal void ReportBusyProgressForTesting(string message)
        => CreateBusyProgressReporter().Report(message);

    internal static IReadOnlyList<string> GetOpenTargetLabelsForTesting()
        => OpenTargetOptions.Select(option => option.Label).ToArray();

    internal static OpenTarget ResolveOpenTargetForTesting(int selectedItem)
        => ResolveOpenTarget(selectedItem);

    private PanelContext GetPanelContext()
        => PanelContext.FromState(controller.State, activePanel, isCompact);

    private IProgress<string> CreateBusyProgressReporter()
        => new DelegatingProgress(message => RunOnUiThread(() =>
        {
            controller.State.UpdateBusy(message);
            RefreshViews();
        }));

    private bool TryCancelActiveOperationAndRequestQuit()
    {
        if (activeOperationCts is null)
        {
            return false;
        }

        quitRequestedAfterCancellation = true;
        controller.State.SetStatus("Canceling startup...");
        activeOperationCts.Cancel();
        RefreshViews();
        return true;
    }

    private void ClearActiveOperation(CancellationTokenSource operationCts)
    {
        if (!ReferenceEquals(activeOperationCts, operationCts))
        {
            return;
        }

        activeOperationCts = null;
        activeOperationTask = null;
        operationCts.Dispose();
    }

    private void RequestDeferredQuitIfNeeded()
    {
        if (!quitRequestedAfterCancellation || topLevel is null)
        {
            return;
        }

        quitRequestedAfterCancellation = false;
        Application.RequestStop(topLevel);
    }

    private void RunOnUiThread(Action action)
    {
        if (uiThreadId == Environment.CurrentManagedThreadId || Application.Top is null)
        {
            action();
            return;
        }

        Application.Invoke(action);
    }

    private static void ReplaceItems(ListView listView, ref ObservableCollection<string> collection, IReadOnlyList<string> items)
    {
        if (collection.SequenceEqual(items))
        {
            return;
        }

        collection = new ObservableCollection<string>(items);
        listView.SetSource(collection);
    }

    private static void ReplaceItems(ObservableCollection<string> collection, IReadOnlyList<string> items)
    {
        if (collection.SequenceEqual(items))
        {
            return;
        }

        collection.Clear();
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }

    private static void TryFocus(View? view)
    {
        if (view is null || !view.CanFocus || !view.Visible || view.HasFocus)
        {
            return;
        }

        view.SetFocus();
    }

    private void EnsureActivePanelFocus()
    {
        switch (activePanel)
        {
            case PanelId.Instances:
                TryFocus(instancesListView);
                break;
            case PanelId.Details:
                TryFocus(detailsTextView);
                break;
            case PanelId.Processes:
                TryFocus(processesListView);
                break;
            case PanelId.Logs:
                if (!isCompact)
                {
                    TryFocus(logTextView);
                }
                break;
        }
    }

    private void ApplyMetric(Label label, DashboardMetric metric)
    {
        label.Text = $"{metric.Title}{Environment.NewLine}{metric.Value}";
        label.ColorScheme = ResolveToneColorScheme(metric.Tone);
    }

    private static Label CreateMetricLabel(int columnIndex)
        => CreateLabel(string.Empty, Pos.Percent(columnIndex * 25), DetailsHeaderHeight + DetailsAwarenessHeight, Dim.Percent(25), DetailsMetricsHeight, Alignment.Center);

    private static Label CreateLabel(string text, Pos x, Pos y, Dim? width, Dim? height, Alignment textAlignment = Alignment.Start, bool canFocus = false)
        => new()
        {
            Text = text,
            X = x,
            Y = y,
            Width = width ?? Dim.Fill(),
            Height = height ?? Dim.Fill(),
            TextAlignment = textAlignment,
            CanFocus = canFocus,
        };

    private static Label CreateLinkLabel(string text, Pos x, Pos y, Dim? width, Dim? height, Action action)
    {
        var label = CreateLabel(text, x, y, width, height);
        label.MouseClick += (_, args) =>
        {
            action();
            args.Handled = true;
        };
        return label;
    }

    private static Button CreateButton(string text, Pos x, Pos y, Action action, bool isDefault = false)
    {
        var button = new Button
        {
            Text = text,
            X = x,
            Y = y,
            IsDefault = isDefault,
        };
        button.Accepting += (_, _) => action();
        return button;
    }

    private static Dialog CreateDialog(string title, int width, int height)
        => new()
        {
            Title = title,
            X = Pos.Center(),
            Y = Pos.Center(),
            Width = width,
            Height = height,
        };

    private static Key ParseShortcutKey(string keyText)
        => keyText.ToUpperInvariant() switch
        {
            "1" => Key.D1,
            "2" => Key.D2,
            "3" => Key.D3,
            "4" => Key.D4,
            ":" => (Key)':',
            "?" => (Key)'?',
            "R" => (Key)'r',
            "Q" => (Key)'q',
            "C" => (Key)'c',
            "A" => (Key)'a',
            "S" => (Key)'s',
            "X" => (Key)'x',
            "M" => (Key)'m',
            "F" => (Key)'f',
            "B" => (Key)'b',
            "L" => (Key)'l',
            "D" => (Key)'d',
            "T" => (Key)'t',
            "O" => (Key)'o',
            "P" => (Key)'p',
            "ENTER" => Key.Enter,
            "TAB" => Key.Tab,
            "SHIFT+TAB" => Key.Tab.WithShift,
            _ => Key.Empty,
        };

    private static string BuildThemePreviewText(ThemeDefinition theme)
        => $"{theme.DisplayName}{Environment.NewLine}{Environment.NewLine}{theme.Description}";

    private static string NormalizeErrorMessage(string rawMessage)
        => rawMessage.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();

    private static string? EmptyToNull(string? text)
        => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private void OpenPathInExplorer(string? path, string label)
    {
        var normalizedPath = EmptyToNull(path);
        if (normalizedPath is null)
        {
            controller.State.SetError($"No {label} is available.");
            RefreshViews();
            return;
        }

        if (!Directory.Exists(normalizedPath) && !File.Exists(normalizedPath))
        {
            controller.State.SetError($"{normalizedPath} does not exist.");
            RefreshViews();
            return;
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo("explorer.exe", $"\"{normalizedPath}\"")
            {
                UseShellExecute = true,
            });
            controller.State.SetStatus($"Opened {label} in Explorer.");
            RefreshViews();
        }
        catch (Exception ex)
        {
            controller.State.SetError(ex.Message);
            RefreshViews();
        }
    }

    private static OpenTarget ResolveOpenTarget(int selectedItem)
        => selectedItem >= 0 && selectedItem < OpenTargetOptions.Count
            ? OpenTargetOptions[selectedItem].Target
            : OpenTarget.Browser;

    private void ShowErrorDialog(Exception exception)
    {
        var message = GetExceptionMessage(exception);
        var suggestion = TryGetInstallSuggestion(message);

        if (suggestion is null)
        {
            MessageBox.ErrorQuery("Error", NormalizeErrorMessage(message), "OK");
            return;
        }

        if (MessageBox.ErrorQuery("Missing Dependency", BuildErrorMessage(message, suggestion), "Copy Command", "Close") == 0)
        {
            CopyInstallCommandToClipboard(suggestion);
            controller.State.SetStatus("Winget command copied to clipboard.");
            RefreshViews();
        }
    }

    private static string GetExceptionMessage(Exception exception)
    {
        if (exception is InvalidOperationException || exception is DirectoryNotFoundException)
        {
            return exception.Message;
        }

        var innerMost = exception;
        while (innerMost.InnerException is not null)
        {
            innerMost = innerMost.InnerException;
        }

        if (!string.IsNullOrWhiteSpace(exception.Message) && exception.Message != innerMost.Message)
        {
            return $"{exception.Message}{Environment.NewLine}Details: {innerMost.Message}";
        }

        return innerMost.Message ?? "An unknown error occurred.";
    }

    private static string BuildErrorMessage(string rawMessage, InstallSuggestion suggestion)
        => $"{suggestion.DisplayName} does not appear to be installed or available on PATH.{Environment.NewLine}{Environment.NewLine}Winget command: {BuildWingetCommand(suggestion)}{Environment.NewLine}{Environment.NewLine}{NormalizeErrorMessage(rawMessage)}";

    private static InstallSuggestion? TryGetInstallSuggestion(string message)
    {
        var normalizedMessage = NormalizeErrorMessage(message);
        var isMissingExecutableError = normalizedMessage.Contains("trying to start process", StringComparison.OrdinalIgnoreCase)
            || normalizedMessage.Contains("failed to start", StringComparison.OrdinalIgnoreCase)
            || normalizedMessage.Contains("not appear to be installed or available on PATH", StringComparison.OrdinalIgnoreCase)
            || normalizedMessage.Contains("The system cannot find the file specified", StringComparison.OrdinalIgnoreCase);

        if (!isMissingExecutableError)
        {
            return null;
        }

        return InstallSuggestion.Known.FirstOrDefault(suggestion =>
            normalizedMessage.Contains($"'{suggestion.Executable}'", StringComparison.OrdinalIgnoreCase)
            || normalizedMessage.Contains($"\"{suggestion.Executable}\"", StringComparison.OrdinalIgnoreCase));
    }

    private static void CopyInstallCommandToClipboard(InstallSuggestion suggestion)
    {
        var command = BuildWingetCommand(suggestion).Replace("'", "''", StringComparison.Ordinal);
        using var process = Process.Start(
            new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoLogo -NoProfile -Command \"Set-Clipboard -Value '{command}'\"",
                UseShellExecute = false,
                CreateNoWindow = true,
            }) ?? throw new InvalidOperationException("Failed to copy the Winget command to the clipboard.");

        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException("PowerShell could not copy the Winget command to the clipboard.");
        }
    }

    private static string BuildWingetCommand(InstallSuggestion suggestion)
        => string.Join(" ", BuildWingetArguments(suggestion).Select(QuoteIfNeeded));

    private static IReadOnlyList<string> BuildWingetArguments(InstallSuggestion suggestion)
        => ["install", "--id", suggestion.PackageId, "--exact", "--accept-source-agreements", "--accept-package-agreements"];

    private static string QuoteIfNeeded(string value)
        => value.Contains(' ', StringComparison.Ordinal) ? $"\"{value}\"" : value;

    private sealed record InstallSuggestion(string Executable, string DisplayName, string PackageId)
    {
        public static IReadOnlyList<InstallSuggestion> Known { get; } =
        [
            new("az.cmd", "Azure CLI", "Microsoft.AzureCLI"),
            new("git", "Git", "Git.Git"),
            new("node", "Node.js LTS", "OpenJS.NodeJS.LTS"),
            new("code.cmd", "Visual Studio Code", "Microsoft.VisualStudioCode"),
            new("dotnet", ".NET SDK 10", "Microsoft.DotNet.SDK.10"),
        ];
    }
}

sealed class SegmentedTextView : View
{
    private IReadOnlyList<StyledLine> lines;
    private int topRow;

    public SegmentedTextView(IReadOnlyList<StyledLine> lines)
    {
        this.lines = lines;
        CanFocus = true;
        KeyDown += (_, key) =>
        {
            if (HandleNavigationKey(key))
            {
                key.Handled = true;
            }
        };
    }

    public void UpdateLines(IReadOnlyList<StyledLine> newLines)
    {
        lines = newLines;
        topRow = 0;
        SetNeedsDraw();
    }

    protected override bool OnDrawingContent(DrawContext? context)
    {
        _ = base.OnDrawingContent(context);

        var width = Math.Max(0, Viewport.Width);
        var height = Math.Max(0, Viewport.Height);

        for (var row = 0; row < height; row++)
        {
            Move(0, row);
            SetAttribute((ColorScheme ?? WorktreeManagerThemes.GetScheme("DetailSurface")).Normal);
            AddStr(new string(' ', width));

            var lineIndex = topRow + row;
            if (lineIndex >= lines.Count)
            {
                continue;
            }

            Move(0, row);
            RenderLine(lines[lineIndex], width);
        }

        return true;
    }

    private void RenderLine(StyledLine line, int width)
    {
        var currentX = 0;
        foreach (var segment in line.Segments)
        {
            if (currentX >= width)
            {
                break;
            }

            SetAttribute(ResolveToneAttribute(segment.Tone));
            var remainingWidth = width - currentX;
            var text = segment.Text.Length > remainingWidth
                ? segment.Text[..remainingWidth]
                : segment.Text;
            AddStr(text);
            currentX += text.Length;
        }

        // Clear remainder of line
        if (currentX < width)
        {
            SetAttribute((ColorScheme ?? WorktreeManagerThemes.GetScheme("DetailSurface")).Normal);
            AddStr(new string(' ', width - currentX));
        }
    }

    private bool HandleNavigationKey(Key key)
    {
        switch (key.KeyCode)
        {
            case var code when code == Key.CursorUp.KeyCode:
                ScrollBy(-1);
                return true;
            case var code when code == Key.CursorDown.KeyCode:
                ScrollBy(1);
                return true;
            case var code when code == Key.PageUp.KeyCode:
                ScrollBy(-Math.Max(1, Viewport.Height - 1));
                return true;
            case var code when code == Key.PageDown.KeyCode:
                ScrollBy(Math.Max(1, Viewport.Height - 1));
                return true;
            case var code when code == Key.Home.KeyCode:
                ScrollTo(0);
                return true;
            case var code when code == Key.End.KeyCode:
                ScrollTo(GetMaxTopRow());
                return true;
            default:
                return false;
        }
    }

    private void ScrollBy(int delta)
    {
        var newTop = Math.Clamp(topRow + delta, 0, GetMaxTopRow());
        if (newTop != topRow)
        {
            topRow = newTop;
            SetNeedsDraw();
        }
    }

    private void ScrollTo(int row)
    {
        if (row != topRow)
        {
            topRow = Math.Clamp(row, 0, GetMaxTopRow());
            SetNeedsDraw();
        }
    }

    private int GetMaxTopRow() => Math.Max(0, lines.Count - Viewport.Height);

    private static Terminal.Gui.Attribute ResolveToneAttribute(DashboardTone tone)
        => tone switch
        {
            DashboardTone.Good => WorktreeManagerThemes.GetScheme("Status").Normal,
            DashboardTone.Info => WorktreeManagerThemes.GetScheme("Menu").Normal,
            DashboardTone.Warning => WorktreeManagerThemes.GetScheme("StatusBusy").Normal,
            DashboardTone.Danger => WorktreeManagerThemes.GetScheme("Error").Normal,
            _ => WorktreeManagerThemes.GetScheme("DetailSurface").Normal,
        };
}

file sealed class HighlightedLogView : View
{
    private IReadOnlyList<LogStyledLine> lines;
    private int topRow;

    public HighlightedLogView(IReadOnlyList<LogStyledLine> lines)
    {
        this.lines = lines;
        CanFocus = true;
        KeyDown += (_, key) =>
        {
            if (HandleNavigationKey(key))
            {
                key.Handled = true;
            }
        };
    }

    protected override bool OnDrawingContent(DrawContext? context)
    {
        _ = base.OnDrawingContent(context);

        var width = Math.Max(0, Viewport.Width);
        var height = Math.Max(0, Viewport.Height);
        var wrappedLines = BuildWrappedLines(width);

        for (var row = 0; row < height; row++)
        {
            Move(0, row);
            SetAttribute((ColorScheme ?? WorktreeManagerThemes.GetScheme("DetailSurface")).Normal);
            AddStr(new string(' ', width));

            var lineIndex = topRow + row;
            if (lineIndex >= wrappedLines.Count)
            {
                continue;
            }

            Move(0, row);
            SetAttribute(ResolveAttribute(wrappedLines[lineIndex].Tone));
            AddStr(TrimToWidth(wrappedLines[lineIndex].Text, width));
        }

        return true;
    }

    private bool HandleNavigationKey(Key key)
    {
        switch (key.KeyCode)
        {
            case var code when code == Key.CursorUp.KeyCode:
                ScrollBy(-1);
                return true;
            case var code when code == Key.CursorDown.KeyCode:
                ScrollBy(1);
                return true;
            case var code when code == Key.PageUp.KeyCode:
                ScrollBy(-Math.Max(1, Viewport.Height - 1));
                return true;
            case var code when code == Key.PageDown.KeyCode:
                ScrollBy(Math.Max(1, Viewport.Height - 1));
                return true;
            case var code when code == Key.Home.KeyCode:
                ScrollTo(0);
                return true;
            case var code when code == Key.End.KeyCode:
                ScrollTo(GetMaxTopRow());
                return true;
            default:
                return false;
        }
    }

    private void ScrollBy(int delta)
        => ScrollTo(topRow + delta);

    private void ScrollTo(int candidateTopRow)
    {
        var normalized = Math.Clamp(candidateTopRow, 0, GetMaxTopRow());
        if (normalized == topRow)
        {
            return;
        }

        topRow = normalized;
        SetNeedsDraw();
    }

    private int GetMaxTopRow()
        => Math.Max(0, BuildWrappedLines(Math.Max(1, Viewport.Width)).Count - Math.Max(1, Viewport.Height));

    private static string TrimToWidth(string text, int width)
        => width <= 0
            ? string.Empty
            : text.Length <= width
                ? text.PadRight(width)
                : text[..width];

    private IReadOnlyList<LogStyledLine> BuildWrappedLines(int width)
    {
        var normalizedWidth = Math.Max(1, width);
        var wrapped = new List<LogStyledLine>();

        foreach (var line in lines)
        {
            wrapped.AddRange(WrapLine(line, normalizedWidth));
        }

        return wrapped;
    }

    private static IReadOnlyList<LogStyledLine> WrapLine(LogStyledLine line, int width)
    {
        if (string.IsNullOrEmpty(line.Text))
        {
            return [new LogStyledLine(string.Empty, line.Tone)];
        }

        var segments = new List<LogStyledLine>();
        var remaining = line.Text;

        while (remaining.Length > width)
        {
            var splitIndex = remaining.LastIndexOf(' ', width - 1, width);
            if (splitIndex <= 0 || splitIndex < width / 3)
            {
                splitIndex = width;
            }

            segments.Add(new LogStyledLine(remaining[..splitIndex].TrimEnd(), line.Tone));
            remaining = remaining[splitIndex..].TrimStart();
        }

        segments.Add(new LogStyledLine(remaining, line.Tone));
        return segments;
    }

    private static Terminal.Gui.Attribute ResolveAttribute(DashboardTone tone)
        => tone switch
        {
            DashboardTone.Good => WorktreeManagerThemes.GetScheme("Status").Normal,
            DashboardTone.Info => WorktreeManagerThemes.GetScheme("Menu").Normal,
            DashboardTone.Warning => WorktreeManagerThemes.GetScheme("StatusBusy").Normal,
            DashboardTone.Danger => WorktreeManagerThemes.GetScheme("Error").Normal,
            _ => WorktreeManagerThemes.GetScheme("DetailSurface").Normal,
        };
}
