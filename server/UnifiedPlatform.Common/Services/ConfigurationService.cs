using Microsoft.Extensions.Configuration;
using UnifiedPlatform.Common.Configuration;

namespace UnifiedPlatform.Common.Services
{
    public class ConfigurationService : IConfigurationService
    {
        public string AzureConnectionString { get; init; }
        public string BIConnectionString { get; init; }
        public string UnifiedPlatformConnectionString { get; init; }
        public string VisionConnectionString { get; init; }
        public string MicrosoftGraphAppId { get; init; }
        public string MicrosoftGraphClientSecret { get; init; }
        public string MicrosoftGraphTenantId { get; init; }

        public ProjectFolderCreatorConfig ProjectFolderCreatorConfig { get; init; }

        public PTOConfig PTOConfig { get; init; }

        public ProjectLocatorConfig ProjectLocatorConfig { get; init; }

        public RoleConfig RoleConfig { get; init; }

        public NavigationRouteConfig NavigationRouteConfig { get; init; }

        public ConfigurationService(IConfiguration config)
        {
            this.AzureConnectionString = config.GetConnectionString("azureConnectionString")!;
            this.BIConnectionString = config.GetConnectionString("biConnectionString")!;
            this.UnifiedPlatformConnectionString = config.GetConnectionString("unifiedPlatformConnectionString")!;
            this.VisionConnectionString = config.GetConnectionString("visionConnectionString")!;
            this.MicrosoftGraphAppId = config["MicrosoftGraph:AppId"]!;
            this.MicrosoftGraphClientSecret = config["MicrosoftGraph:ClientSecret"]!;
            this.MicrosoftGraphTenantId = config["MicrosoftGraph:TenantId"]!;

            this.ProjectFolderCreatorConfig = new ProjectFolderCreatorConfig
            {
                UserGroup = config["ProjectFolderCreator:UserGroup"] ?? "AHI\\Portal - Developers",
                AdminGroup = config["ProjectFolderCreator:AdminGroup"] ?? "AHI\\Portal - Developers",
                ContainerName = config["ProjectFolderCreator:ContainerName"] ?? "portal-projectfoldercreator"
            };

            this.ProjectLocatorConfig = new ProjectLocatorConfig
            {
                AdminGroup = config["ProjectLocator:AdminGroup"]!,
                ApiKey = config["ProjectLocator:ApiKey"]!
            };

            this.PTOConfig = new PTOConfig
            {
                AdminGroup = config["PTOAdminGroup"]!
            };

            this.RoleConfig = new RoleConfig
            {
                AdminGroup = config["Role:AdminGroup"] ?? "AHI\\Portal - Developers",
                UserGroup = config["Role:UserGroup"] ?? "AHI\\Portal - Developers",
            };

            this.NavigationRouteConfig = new NavigationRouteConfig
            {
                AdminGroup = config["NavigationRoute:AdminGroup"] ?? "AHI\\Portal - Developers",
                UserGroup = config["NavigationRoute:UserGroup"] ?? "AHI\\Portal - Developers",
            };
        }
    }
}
