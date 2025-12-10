using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.ProjectFolderCreator.Worker.Services;

namespace UnifiedPlatform.ProjectFolderCreator.Worker
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);

            builder.Services.AddDbContext<UnifiedPlatformDataContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("unifiedPlatformConnectionString")!);
            });

            string azureConnectionString = builder.Configuration.GetConnectionString("azureConnectionString")!;
            builder.Services.AddAzureClients(clientBuilder =>
            {
                clientBuilder.AddBlobServiceClient(azureConnectionString);
            });

            builder.Services.AddSingleton<ICurrentUserService, WorkerUserService>();

            builder.Services.AddHostedService<Worker>();

            var host = builder.Build();
            host.Run();
        }
    }
}
