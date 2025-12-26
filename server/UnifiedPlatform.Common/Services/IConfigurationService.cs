using UnifiedPlatform.Common.Configuration;

namespace UnifiedPlatform.Common.Services
{
    public interface IConfigurationService
    {
        string AzureConnectionString { get; }
        string BIConnectionString { get; }
        string UnifiedPlatformConnectionString { get; }
        string VisionConnectionString { get; }
        string MicrosoftGraphAppId { get; }
        string MicrosoftGraphClientSecret { get; }
        string MicrosoftGraphTenantId { get; }

        ESGDashboardConfig ESGDashboardConfig { get; }
        ProjectFolderCreatorConfig ProjectFolderCreatorConfig { get; }
        ProjectLocatorConfig ProjectLocatorConfig { get; }
        DocumentProcessorConfig DocumentProcessorConfig { get; }
        DocumentSearchConfig DocumentSearchConfig { get; }
        OpenAIConfig OpenAIConfig { get; }
        PTOConfig PTOConfig { get; }
        RoleConfig RoleConfig { get; }
        NavigationRouteConfig NavigationRouteConfig { get; }
    }
}
