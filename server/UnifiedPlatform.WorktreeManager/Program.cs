using Microsoft.Extensions.DependencyInjection;
using Spectre.Console.Cli;

using UnifiedPlatform.WorktreeManager;

var errorLog = new FileErrorLog();
errorLog.RegisterGlobalHandlers(Environment.CurrentDirectory);

try
{
    var startupContext = await StartupContext.CreateAsync(Environment.CurrentDirectory);
    errorLog.RegisterGlobalHandlers(startupContext.RepoRoot);

    var services = new ServiceCollection();
    services.AddSingleton<IErrorLog>(errorLog);
    services.AddSingleton(startupContext);
    services.AddSingleton<IProcessRunner, ProcessRunner>();
    services.AddSingleton<TuiLauncher>();
    services.AddSingleton<InstanceRegistry>();
    services.AddSingleton<PortAllocator>();
    services.AddSingleton<GitService>();
    services.AddSingleton<AzureDevOpsService>();
    services.AddSingleton<DatabaseProvisioner>();
    services.AddSingleton<ClientConfigWriter>();
    services.AddSingleton<AzuriteManager>();
    services.AddSingleton<FileLockInspector>();
    services.AddSingleton<ProcessSupervisor>();
    services.AddSingleton<DoctorService>();
    services.AddSingleton<DashboardRenderer>();
    services.AddSingleton<WorkflowManager>();
    services.AddSingleton<IWorktreeManagerBackend, InProcessWorktreeManagerBackend>();

    var registrar = new TypeRegistrar(services);
    var commandArgs = WorktreeCliArguments.Normalize(args);
    var app = new CommandApp(registrar);

    app.Configure(config =>
    {
        config.SetApplicationName("worktree-manager");
        config.AddCommand<TuiCommand>("tui");
        config.AddCommand<CreateCommand>("create");
        config.AddCommand<StartCommand>("start");
        config.AddCommand<StopCommand>("stop");
        config.AddCommand<RemoveCommand>("remove");
        config.AddCommand<AdoptCommand>("adopt");
        config.AddCommand<DoctorCommand>("doctor");
        config.AddCommand<FetchPullCommand>("fetch-pull");
        config.AddCommand<OpenCommand>("open");
        config.AddCommand<RebuildDatabaseCommand>("rebuild-db");
        config.AddCommand<SnapshotCommand>("snapshot");
        config.AddCommand<BranchesCommand>("branches");
        config.AddCommand<RefreshCommand>("refresh");
        config.AddCommand<CleanupCommand>("cleanup");
    });

    return await app.RunAsync(commandArgs);
}
catch (Exception exception)
{
    errorLog.Write("Fatal startup failure", exception, Environment.CurrentDirectory);
    Console.Error.WriteLine(exception);
    Console.Error.WriteLine($"Crash details were written to: {errorLog.LogPath}");
    return 1;
}
