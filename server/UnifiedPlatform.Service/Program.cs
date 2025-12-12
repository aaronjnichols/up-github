using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.ProjectFolderCreator.Worker.Services;
using UnifiedPlatform.Service.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(opt => opt.ServiceName = "Unified Platform Service");

builder.Services.AddDbContext<UnifiedPlatformDataContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("unifiedPlatformConnectionString")!);
});

builder.Services.AddSingleton<ICurrentUserService, WorkerUserService>();
builder.Services.AddSingleton<IConfigurationService, ConfigurationService>();

string azureConnectionString = builder.Configuration.GetConnectionString("azureConnectionString")!;
builder.Services.AddAzureClients(clientBuilder =>
{
    clientBuilder.AddBlobServiceClient(azureConnectionString);
});

builder.Services.AddHostedService<ProjectFolderCreatorWorker>();

var host = builder.Build();
host.Run();
