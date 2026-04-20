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

        public TitleResearchConfig TitleResearchConfig { get; init; }

        public DocumentProcessorConfig DocumentProcessorConfig { get; init; }

        public DocumentSearchConfig DocumentSearchConfig { get; init; }

        public OpenAIConfig OpenAIConfig { get; init; }

        public ProjectLocatorConfig ProjectLocatorConfig { get; init; }

        public PDQConnectConfig PDQConnectConfig { get; init; }
        public NotificationConfig NotificationConfig { get; init; }

        public EntraUserConfig EntraUserConfig { get; init; }
        public TaskTrackerRealtimeConfig TaskTrackerRealtimeConfig { get; init; }
        public NetworkMonitorConfig NetworkMonitorConfig { get; init; }

        public ConfigurationService(IConfiguration config)
        {
            this.AzureConnectionString = config.GetConnectionString("azureConnectionString")!;
            this.BIConnectionString = config.GetConnectionString("biConnectionString")!;
            this.UnifiedPlatformConnectionString = config.GetConnectionString("unifiedPlatformConnectionString")!;
            this.VisionConnectionString = config.GetConnectionString("visionConnectionString")!;
            this.MicrosoftGraphAppId = config["MicrosoftGraph:AppId"]!;
            this.MicrosoftGraphClientSecret = config["MicrosoftGraph:ClientSecret"]!;
            this.MicrosoftGraphTenantId = config["MicrosoftGraph:TenantId"]!;

            this.OpenAIConfig = new OpenAIConfig
            {
                EmbeddingEndpointUrl = config["OpenAI:EmbeddingEndpointUrl"] ?? "https://api.openai.com/v1",
                ChatEndpointUrl = config["OpenAI:ChatEndpointUrl"] ?? "https://api.openai.com/v1",
                ApiKey = config["OpenAI:ApiKey"] ?? string.Empty,
                EmbeddingModel = config["OpenAI:EmbeddingModel"] ?? "text-embedding-3-small",
                ChatModel = config["OpenAI:ChatModel"] ?? "gpt-3.5-turbo"
            };

            this.ProjectFolderCreatorConfig = new ProjectFolderCreatorConfig
            {
                ContainerName = config["ProjectFolderCreator:ContainerName"] ?? "portal-projectfoldercreator"
            };

            this.TitleResearchConfig = new TitleResearchConfig
            {
                ContainerName = config["TitleResearch:ContainerName"] ?? "title-research"
            };

            this.ProjectLocatorConfig = new ProjectLocatorConfig
            {
                ApiKey = config["ProjectLocator:ApiKey"]!
            };

            this.DocumentSearchConfig = new DocumentSearchConfig
            {
                ContextBufferCount = int.Parse(config["DocumentSearch:ContextBufferCount"] ?? "3")
            };

            this.DocumentProcessorConfig = new DocumentProcessorConfig
            {
                ContainerName = config["AzureStorage:ContainerName"] ?? "docproc",
                QueueName = config["AzureStorage:QueueName"] ?? "docproc",
                EmbeddingQueueName = config["AzureStorage:EmbeddingQueueName"] ?? "embedding",
            };

            this.PDQConnectConfig = new PDQConnectConfig
            {
                ApiUrl = config["PDQConnect:ApiUrl"] ?? "https://app.pdq.com/v1/api/",
                ApiKey = config["PDQConnect:ApiKey"] ?? string.Empty,
                RequestTimeoutSeconds = int.Parse(config["PDQConnect:RequestTimeoutSeconds"] ?? "30")
            };

            this.NotificationConfig = new NotificationConfig
            {
                SystemSenderEmail = config["Notifications:SystemSenderEmail"] ?? "system@atwell-group.com",
                InAppSenderIdentifier = config["Notifications:InAppSenderIdentifier"] ?? "system",
                ClientAppUrl = config["Notifications:ClientAppUrl"] ?? "https://portal.atwell.com"
            };

            this.EntraUserConfig = new EntraUserConfig
            {
                PhotoContainerName = config["EntraUser:PhotoContainerName"] ?? "entra-user-photos",
                SyncIntervalHours = int.Parse(config["Workers:EntraUserSyncWorker:SyncIntervalHours"] ?? "4"),
                StartupDelaySeconds = int.Parse(config["Workers:EntraUserSyncWorker:StartupDelaySeconds"] ?? "10"),
                MaxBackoffDelayHours = int.Parse(config["Workers:EntraUserSyncWorker:MaxBackoffDelayHours"] ?? "1"),
                BatchSize = int.Parse(config["Workers:EntraUserSyncWorker:BatchSize"] ?? "50")
            };

            this.TaskTrackerRealtimeConfig = new TaskTrackerRealtimeConfig
            {
                ApiKey = config["TaskTrackerRealtime:ApiKey"] ?? string.Empty,
                WebApiBaseUrl = config["TaskTrackerRealtime:WebApiBaseUrl"] ?? "https://portal.atwell.com/api",
                RequestTimeoutSeconds = int.Parse(config["TaskTrackerRealtime:RequestTimeoutSeconds"] ?? "30")
            };

            this.NetworkMonitorConfig = new NetworkMonitorConfig
            {
                CollectorBootstrapKey = config["NetworkMonitor:CollectorBootstrapKey"] ?? string.Empty,
                DefaultHeartbeatIntervalSeconds = int.Parse(config["NetworkMonitor:DefaultHeartbeatIntervalSeconds"] ?? "60"),
                DefaultOfflineThresholdSeconds = int.Parse(config["NetworkMonitor:DefaultOfflineThresholdSeconds"] ?? "300"),
                CollectorEndpointsEnabled = bool.Parse(config["NetworkMonitor:CollectorEndpointsEnabled"] ?? "true")
            };
        }
    }
}
