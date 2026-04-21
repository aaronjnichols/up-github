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

        ProjectFolderCreatorConfig ProjectFolderCreatorConfig { get; }
        TitleResearchConfig TitleResearchConfig { get; }
        ProjectLocatorConfig ProjectLocatorConfig { get; }
        DocumentProcessorConfig DocumentProcessorConfig { get; }
        DocumentSearchConfig DocumentSearchConfig { get; }
        OpenAIConfig OpenAIConfig { get; }
        PDQConnectConfig PDQConnectConfig { get; }
        NotificationConfig NotificationConfig { get; }
        EntraUserConfig EntraUserConfig { get; }
        TaskTrackerRealtimeConfig TaskTrackerRealtimeConfig { get; }
        NetworkMonitorConfig NetworkMonitorConfig { get; }
    }
}
