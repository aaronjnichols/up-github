using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.DocumentProcessor.Service.Services;
using UnifiedPlatform.DocumentProcessor.Service.Workers;

var serviceName = "Document Processor Service";
var settings = new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
};

var builder = Host.CreateApplicationBuilder(settings);

builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                     .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

var appInsightsConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
builder.Services.AddApplicationInsightsTelemetryWorkerService(options =>
{
    if (!string.IsNullOrWhiteSpace(appInsightsConnectionString))
    {
        options.ConnectionString = appInsightsConnectionString;
    }
});

builder.Services.AddHttpClient();
builder.Services.AddSingleton<IFileSystem, PhysicalFileSystem>();
builder.Services.AddSingleton<IPythonScriptRunner, PythonScriptRunner>();
builder.Services.AddSingleton<IDbConnectionFactory>(sp =>
{
    var connectionString = sp.GetRequiredService<IConfiguration>().GetValue<string>("AzureStorage:SqlConnectionString") ?? string.Empty;
    return new SqlDbConnectionFactory(connectionString);
});
builder.Services.AddSingleton<IDocumentRepository, DocumentRepository>();
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = serviceName;
});

builder.Services.AddAzureClients(clientBuilder =>
{
    var connectionString = builder.Configuration.GetValue<string>("AzureStorage:ConnectionString") ?? "UseDevelopmentStorage=true";
    clientBuilder.AddBlobServiceClient(connectionString);
    clientBuilder.AddQueueServiceClient(connectionString);
});

if (OperatingSystem.IsWindows())
{
#pragma warning disable CA1416
    builder.Services.Configure<EventLogSettings>(config =>
    {
        config.LogName = "Application";
        config.SourceName = serviceName;
    });
#pragma warning restore CA1416
}

var doclingEnabled = builder.Configuration.GetValue("Workers:DoclingWorker:Enabled", true);
var embeddingEnabled = builder.Configuration.GetValue("Workers:EmbeddingWorker:Enabled", true);

if (doclingEnabled)
{
    builder.Services.AddHostedService<DoclingWorker>();
}

if (embeddingEnabled)
{
    builder.Services.AddHostedService<EmbeddingWorker>();
}

var host = builder.Build();

var startupLogger = host.Services.GetRequiredService<ILogger<Program>>();
startupLogger.LogInformation("{Service} starting. DoclingWorker enabled: {DoclingEnabled}, EmbeddingWorker enabled: {EmbeddingEnabled}", serviceName, doclingEnabled, embeddingEnabled);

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
