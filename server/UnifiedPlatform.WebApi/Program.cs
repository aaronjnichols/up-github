using Dapper;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.WebApi.Configuration;
using UnifiedPlatform.WebApi.Modules;
using UnifiedPlatform.WebApi.TypeHandlers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
   .AddNegotiate();
builder.Services.AddHttpContextAccessor();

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
               .AllowCredentials();
     });
});

builder.Services.AddMemoryCache();

builder.Services.AddDbContext<UnifiedPlatformDataContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("unifiedPlatformConnectionString")!);
});

builder.Services.AddScoped<IConfigurationService, ConfigurationService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IUserService, GraphService>();
builder.Services.AddScoped<IEmailService, GraphService>();
builder.Services.AddScoped<ICalendarService, GraphService>();

string azureConnectionString = builder.Configuration.GetConnectionString("azureConnectionString")!;

builder.Services.AddAzureClients(clientBuilder =>
{
    clientBuilder.AddBlobServiceClient(azureConnectionString);
    clientBuilder.AddQueueServiceClient(azureConnectionString);
    clientBuilder.AddTableServiceClient(azureConnectionString);
});

builder.Services.Configure<FormOptions>(x =>
{
    x.MultipartBodyLengthLimit = 100 * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 100 * 1024 * 1024);

var configurationServiceInstance = new ConfigurationService(builder.Configuration);
foreach (var moduleType in moduleTypes)
{
    if (Activator.CreateInstance(moduleType) is not IModule moduleInstance)
    {
        throw new InvalidOperationException($"Unable to create module instance for {moduleType.FullName}.");
    }

    moduleInstance.Initialize(builder, configurationServiceInstance);
    modules.Add(moduleInstance);
    builder.Services.AddSingleton(moduleInstance);
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

SqlMapper.AddTypeHandler(new SqlDateOnlyTypeHandler());

foreach (var module in modules)
{
    module.Configure(app);
}

app.Run();

