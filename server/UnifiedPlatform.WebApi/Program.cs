using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Graph;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Common.TypeHandlers;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Extensions;
using UnifiedPlatform.WebApi.Hubs;
using UnifiedPlatform.WebApi.Logging.Services;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules;
using UnifiedPlatform.WebApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddNegotiateAuthenticationWithLogging();
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = options.DefaultPolicy;
});
builder.Services.AddHttpContextAccessor();

builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});

builder.Services.AddSingleton<IUserIdProvider, SignalRUserIdProvider>();
builder.Services.AddSingleton<IMainHubContext, MainHubContext>();
builder.Services.AddSingleton<INotificationService, NotificationService>();

var moduleTypes = typeof(IModule).Assembly
    .GetTypes()
    .Where(t => typeof(IModule).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface)
    .ToList();
var modules = new List<IModule>(moduleTypes.Count);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
     {
         var clientOrigins = builder.Configuration.GetSection("ClientOrigins").GetChildren().Select(x => x.Get<string>()).ToArray();

         policy.WithOrigins(clientOrigins!)
               .AllowAnyHeader()
               .AllowAnyMethod()
               .AllowCredentials()
               .WithExposedHeaders("traceparent", "request-id", "server-timing", "retry-after");
     });
});

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();

builder.Services.AddDbContext<UnifiedPlatformDataContext>((serviceProvider, options) =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("unifiedPlatformConnectionString")!);
}, contextLifetime: ServiceLifetime.Scoped, optionsLifetime: ServiceLifetime.Scoped);

builder.Services.AddSingleton<IConfigurationService, ConfigurationService>();
builder.Services.AddScoped<IModuleSecurityService, ModuleSecurityService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddSingleton(sp =>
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
builder.Services.AddScoped<IEntraUserService, EntraUserService>();

builder.Services.AddScoped<IUserService, GraphUserService>();
builder.Services.AddScoped<IEmailService, GraphEmailService>();
builder.Services.AddScoped<ICalendarService, GraphCalendarService>();
builder.Services.AddScoped<IClaimsService, ClaimsService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Register ICurrentUserContext adapter - bridges ICurrentUserService to DbContext
// This avoids having DbContext depend directly on ICurrentUserService
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();
builder.Services.AddScoped<IVisionService, VisionService>();

var appInsightsConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
var enableApplicationInsights = !builder.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(appInsightsConnectionString);

if (enableApplicationInsights)
{
    builder.Services.AddApplicationInsightsTelemetry(options =>
    {
        options.ConnectionString = appInsightsConnectionString;
    });
    builder.Services.AddSingleton<IApplicationInsightsService, ApplicationInsightsService>();
}
else
{
    builder.Services.AddSingleton<IApplicationInsightsService, NoOpApplicationInsightsService>();
}

string azureConnectionString = builder.Configuration.GetConnectionString("azureConnectionString")!;
builder.Services.AddSingleton(_ => CreateBlobServiceClient(azureConnectionString));

builder.Services.AddAzureClients(clientBuilder =>
{
    clientBuilder.AddQueueServiceClient(azureConnectionString);
    clientBuilder.AddTableServiceClient(azureConnectionString);
});

builder.Services.Configure<FormOptions>(x =>
{
    x.MultipartBodyLengthLimit = 100 * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 100 * 1024 * 1024);

var configurationServiceInstance = new ConfigurationService(builder.Configuration);
var memoryCacheInstance = new MemoryCache(new MemoryCacheOptions());
var moduleSecurityServiceInstance = new ModuleSecurityService(
    configurationServiceInstance,
    memoryCacheInstance,
    builder.Configuration);

foreach (var moduleType in moduleTypes)
{
    if (Activator.CreateInstance(moduleType) is not IModule moduleInstance)
    {
        throw new InvalidOperationException($"Unable to create module instance for {moduleType.FullName}.");
    }

    moduleInstance.Initialize(builder, configurationServiceInstance, moduleSecurityServiceInstance);
    modules.Add(moduleInstance);
    builder.Services.AddSingleton(moduleType, moduleInstance);
    builder.Services.AddSingleton(moduleInstance);
}

builder.Services.AddSingleton<IModuleRegistry>(new ModuleRegistry(modules));

DapperTypeHandlerRegistrar.RegisterDateOnlyHandler();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseMiddleware<CorrelationHeadersMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseClaimsMiddleware();
app.UseMiddleware<AuthFailureLoggingMiddleware>();
app.UseAuthorization();

app.MapHub<MainHub>("/hubs/main");

app.UseMiddleware<UserActivityTrackingMiddleware>();

foreach (var module in modules)
{
    module.Configure(app);
}

app.Run();

static bool IsAzuriteConnectionString(string connectionString)
    => connectionString.Contains("devstoreaccount1", StringComparison.OrdinalIgnoreCase)
        || connectionString.Contains("127.0.0.1:10000", StringComparison.OrdinalIgnoreCase);

static BlobServiceClient CreateBlobServiceClient(string connectionString)
    => IsAzuriteConnectionString(connectionString)
        ? new BlobServiceClient(connectionString, new BlobClientOptions(BlobClientOptions.ServiceVersion.V2023_11_03))
        : new BlobServiceClient(connectionString);
