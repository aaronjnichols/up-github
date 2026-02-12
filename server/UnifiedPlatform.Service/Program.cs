using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Logging.EventLog;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.ProjectFolderCreator.Worker.Services;
using UnifiedPlatform.Service.Workers;

var settings = new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
};

var builder = Host.CreateApplicationBuilder(settings);

builder.Services.AddWindowsService(opt => opt.ServiceName = "Unified Platform Service");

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

builder.Services.AddSingleton<ICurrentUserService, WorkerUserService>();
builder.Services.AddSingleton<IConfigurationService, ConfigurationService>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ILoggingService, LoggingService>();
builder.Services.AddScoped<IEmailService, GraphService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<INotificationQueueService, NotificationQueueService>();
builder.Services.AddSingleton<IFileSystem, PhysicalFileSystem>();
builder.Services.AddSingleton<IPythonScriptRunner, PythonScriptRunner>();

string azureConnectionString = builder.Configuration.GetConnectionString("azureConnectionString")!;
builder.Services.AddAzureClients(clientBuilder =>
{
    clientBuilder.AddBlobServiceClient(azureConnectionString);
});

builder.Services.AddHostedService<ProjectFolderCreatorWorker>();
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddHostedService<DueDiligenceWorker>();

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
