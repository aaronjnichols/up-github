using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Configuration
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
                UserGroup = config.GetValue<string>("ProjectFolderCreator:UserGroup") ?? "AHI\\Portal - Developers",
                AdminGroup = config.GetValue<string>("ProjectFolderCreator:AdminGroup") ?? "AHI\\Portal - Developers",
                ContainerName = config.GetValue<string>("ProjectFolderCreator:ContainerName") ?? "portal-projectfoldercreator"
            };

            this.ProjectLocatorConfig = new ProjectLocatorConfig
            {
                AdminGroup = config.GetValue<string>("ProjectLocator:AdminGroup")!,
                ApiKey = config.GetValue<string>("ProjectLocator:ApiKey")!
            };

            this.PTOConfig = new PTOConfig
            {
                AdminGroup = config.GetValue<string>("PTOAdminGroup")!
            };
        }
    }
}
