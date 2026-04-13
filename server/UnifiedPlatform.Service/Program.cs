using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Logging.EventLog;
using Microsoft.Graph;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Common.TypeHandlers;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.ProjectFolderCreator.Worker.Services;
using UnifiedPlatform.Service.Services;
using UnifiedPlatform.Service.Workers;

var settings = new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
};

var builder = Host.CreateApplicationBuilder(settings);

builder.Services.AddWindowsService(opt => opt.ServiceName = "Unified Platform Service");

var appInsightsConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
if (!string.IsNullOrWhiteSpace(appInsightsConnectionString))
{
    builder.Services.AddApplicationInsightsTelemetryWorkerService(options =>
    {
        options.ConnectionString = appInsightsConnectionString;
    });
}

if (OperatingSystem.IsWindows())
{
#pragma warning disable CA1416
    builder.Services.Configure<EventLogSettings>(config =>
    {
        config.LogName = "Application";
        config.SourceName = "Unified Platform Service";
    });
#pragma warning restore CA1416
}

builder.Services.AddDbContext<UnifiedPlatformDataContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("unifiedPlatformConnectionString")!);
});

builder.Services.AddScoped<ICurrentUserService, WorkerUserService>();
builder.Services.AddSingleton<IConfigurationService, ConfigurationService>();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<ITaskTrackerRealtimeNotifier, TaskTrackerRealtimeNotifier>((serviceProvider, client) =>
{
    var taskTrackerRealtimeConfig = serviceProvider.GetRequiredService<IConfigurationService>().TaskTrackerRealtimeConfig;
    client.BaseAddress = new Uri(taskTrackerRealtimeConfig.WebApiBaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(taskTrackerRealtimeConfig.RequestTimeoutSeconds);
});
builder.Services.AddScoped(sp =>
{
    var config = sp.GetRequiredService<IConfigurationService>();
    var scopes = new[] { "https://graph.microsoft.com/.default" };
    var clientSecretCredential = new ClientSecretCredential(
        config.MicrosoftGraphTenantId,
        config.MicrosoftGraphAppId,
        config.MicrosoftGraphClientSecret
    );
    return new GraphServiceClient(clientSecretCredential, scopes);
});
builder.Services.AddScoped<IGraphServiceClientWrapper, GraphServiceClientWrapper>();
builder.Services.AddScoped<ILoggingService, LoggingService>();
builder.Services.AddScoped<IUserService, GraphUserService>();
builder.Services.AddScoped<IEmailService, GraphEmailService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IEntraUserService, EntraUserService>();
builder.Services.AddScoped<INotificationQueueService, NotificationQueueService>();
builder.Services.AddSingleton<IFileSystem, PhysicalFileSystem>();
builder.Services.AddSingleton<IPythonScriptRunner, PythonScriptRunner>();
builder.Services.AddScoped<IVisionService, VisionService>();
builder.Services.AddScoped<INewProjectsVisionService, NewProjectsVisionService>();
builder.Services.AddScoped<ISubscriptionReportGenerator, NewProjectsReportGenerator>();
builder.Services.AddScoped<IFileSystem, PhysicalFileSystem>();
builder.Services.AddScoped<IPythonScriptRunner, PythonScriptRunner>();

string azureConnectionString = builder.Configuration.GetConnectionString("azureConnectionString")!;
builder.Services.AddSingleton(_ => CreateBlobServiceClient(azureConnectionString));
builder.Services.AddAzureClients(clientBuilder =>
{
});

var projectFolderCreatorWorkerEnabled = builder.Configuration.GetValue<bool>("Workers:ProjectFolderCreatorWorker:Enabled", true);
if (projectFolderCreatorWorkerEnabled)
{
    builder.Services.AddHostedService<ProjectFolderCreatorWorker>();
}

var notificationWorkerEnabled = builder.Configuration.GetValue<bool>("Workers:NotificationWorker:Enabled", true);
if (notificationWorkerEnabled)
{
    builder.Services.AddHostedService<NotificationWorker>();
}

var entraUserSyncWorkerEnabled = builder.Configuration.GetValue<bool>("Workers:EntraUserSyncWorker:Enabled", true);
if (entraUserSyncWorkerEnabled)
{
    builder.Services.AddHostedService<EntraUserSyncWorker>();
}

var dueDiligenceWorkerEnabled = builder.Configuration.GetValue<bool>("Workers:DueDiligenceWorker:Enabled", true);
if (dueDiligenceWorkerEnabled)
{
    builder.Services.AddHostedService<DueDiligenceWorker>();
}

var scheduledEmailWorkerEnabled = builder.Configuration.GetValue<bool>("Workers:ScheduledEmailWorker:Enabled", true);
if (scheduledEmailWorkerEnabled)
{
    builder.Services.AddHostedService<ScheduledEmailWorker>();
}

var supportTrendingWorkerEnabled = builder.Configuration.GetValue<bool>("Workers:SupportTrendingWorker:Enabled", true);
if (supportTrendingWorkerEnabled)
{
    builder.Services.AddHostedService<SupportTrendingWorker>();
}

var emailToTaskWorkerEnabled = builder.Configuration.GetValue<bool>("Workers:EmailToTaskWorker:Enabled", true);
if (emailToTaskWorkerEnabled)
{
    builder.Services.AddHostedService<EmailToTaskWorker>();
}

var titleResearchWorkerEnabled = builder.Configuration.GetValue<bool>("Workers:TitleResearchWorker:Enabled", true);
if (titleResearchWorkerEnabled && OperatingSystem.IsWindows())
{
    builder.Services.AddHostedService<TitleResearchWorker>();
}

DapperTypeHandlerRegistrar.RegisterDateOnlyHandler();

var host = builder.Build();

try
{
    host.Run();
}
catch (Exception ex)
{
    try
    {
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "startup_error.txt"), ex.ToString());
    }
    catch { }

    var logger = host.Services.GetRequiredService<ILogger<Program>>();
    logger.LogCritical(ex, "Application terminated unexpectedly");
    throw;
}

static bool IsAzuriteConnectionString(string connectionString)
    => connectionString.Contains("devstoreaccount1", StringComparison.OrdinalIgnoreCase)
        || connectionString.Contains("127.0.0.1:10000", StringComparison.OrdinalIgnoreCase);

static BlobServiceClient CreateBlobServiceClient(string connectionString)
    => IsAzuriteConnectionString(connectionString)
        ? new BlobServiceClient(connectionString, new BlobClientOptions(BlobClientOptions.ServiceVersion.V2023_11_03))
        : new BlobServiceClient(connectionString);
