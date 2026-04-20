using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using UnifiedPlatform.NetworkMonitor.Collector.Configuration;
using UnifiedPlatform.NetworkMonitor.Collector.Services;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

var settings = new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
};

var builder = Host.CreateApplicationBuilder(settings);
var installedSettingsFilePath = GetInstalledSettingsFilePath(builder.Configuration);

builder.Configuration.AddJsonFile(installedSettingsFilePath, optional: true, reloadOnChange: true);

builder.Services.AddWindowsService(options => options.ServiceName = "Unified Platform Network Monitor Collector");
builder.Logging.ClearProviders();

var appInsightsConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
if (!string.IsNullOrWhiteSpace(appInsightsConnectionString))
{
    builder.Services.AddApplicationInsightsTelemetryWorkerService(options =>
    {
        options.ConnectionString = appInsightsConnectionString;
    });
}

builder.Services.Configure<NetworkMonitorCollectorOptions>(
    builder.Configuration.GetSection(NetworkMonitorCollectorOptions.SectionName));
builder.Services.AddSerilog((serviceProvider, loggerConfiguration) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<NetworkMonitorCollectorOptions>>().Value;
    var logDirectory = Environment.ExpandEnvironmentVariables(options.LogDirectory);

    Directory.CreateDirectory(logDirectory);

    loggerConfiguration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
        .Enrich.FromLogContext()
        .WriteTo.File(
            path: Path.Combine(logDirectory, "collector-.log"),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
        .WriteTo.Console(outputTemplate: "[{Level:u3}] {Message:lj}{NewLine}{Exception}");
});

builder.Services.AddSingleton<ICollectorIdentityStore, CollectorIdentityStore>();
builder.Services.AddSingleton<ICollectorMachineInfoProvider, CollectorMachineInfoProvider>();
builder.Services.AddSingleton<ICollectorDelayStrategy, CollectorDelayStrategy>();
builder.Services.AddHttpClient<INetworkMonitorApiClient, NetworkMonitorApiClient>((serviceProvider, client) =>
{
    var options = serviceProvider
        .GetRequiredService<IOptions<NetworkMonitorCollectorOptions>>()
        .Value;

    client.BaseAddress = new Uri(options.WebApiBaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.RequestTimeoutSeconds));
});
builder.Services.AddHostedService<CollectorHeartbeatWorker>();

var host = builder.Build();

var options = host.Services.GetRequiredService<IOptions<NetworkMonitorCollectorOptions>>().Value;

try
{
    host.Run();
}
catch (Exception ex)
{
    var startupErrorPath = Environment.ExpandEnvironmentVariables(options.StartupErrorFilePath);
    var startupErrorDirectory = Path.GetDirectoryName(startupErrorPath);
    if (!string.IsNullOrEmpty(startupErrorDirectory))
    {
        Directory.CreateDirectory(startupErrorDirectory);
    }

    try
    {
        File.WriteAllText(startupErrorPath, ex.ToString());
    }
    catch
    {
    }

    Log.Fatal(ex, "Collector terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

static string GetInstalledSettingsFilePath(IConfiguration configuration)
{
    var configuredPath = configuration[$"{NetworkMonitorCollectorOptions.SectionName}:{nameof(NetworkMonitorCollectorOptions.InstalledSettingsFilePath)}"];
    var defaultPath = new NetworkMonitorCollectorOptions().InstalledSettingsFilePath;

    return Environment.ExpandEnvironmentVariables(
        string.IsNullOrWhiteSpace(configuredPath)
            ? defaultPath
            : configuredPath);
}
