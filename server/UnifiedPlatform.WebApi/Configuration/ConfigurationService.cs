using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Configuration
{
    public class ConfigurationService : IConfigurationService
    {
        public required string AzureConnectionString { get; init; }
        public required string BIConnectionString { get; init; }
        public required string UnifiedPlatformConnectionString { get; init; }
        public required string VisionConnectionString { get; init; }
        public required string MicrosoftGraphAppId { get; init; }
        public required string MicrosoftGraphClientSecret { get; init; }
        public required string MicrosoftGraphTenantId { get; init; }

        public ConfigurationService(IConfiguration config)
        {
            this.AzureConnectionString = config.GetConnectionString("azureConnectionString")!;
            this.BIConnectionString = config.GetConnectionString("biConnectionString")!;
            this.UnifiedPlatformConnectionString = config.GetConnectionString("unifiedPlatformConnectionString")!;
            this.VisionConnectionString = config.GetConnectionString("visionConnectionString")!;
            this.MicrosoftGraphAppId = config["MicrosoftGraph:AppId"]!;
            this.MicrosoftGraphClientSecret = config["MicrosoftGraph:ClientSecret"]!;
            this.MicrosoftGraphTenantId = config["MicrosoftGraph:TenantId"]!;
        }
    }
}
