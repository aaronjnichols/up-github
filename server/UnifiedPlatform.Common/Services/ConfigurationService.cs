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

        public DocumentProcessorConfig DocumentProcessorConfig { get; init; }

        public DocumentSearchConfig DocumentSearchConfig { get; init; }

        public ESGDashboardConfig ESGDashboardConfig { get; init; }

        public OpenAIConfig OpenAIConfig { get; init; }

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
                UserGroup = config["ProjectFolderCreator:UserGroup"] ?? "AHI\\Portal - Developers",
                AdminGroup = config["ProjectFolderCreator:AdminGroup"] ?? "AHI\\Portal - Developers",
                ContainerName = config["ProjectFolderCreator:ContainerName"] ?? "portal-projectfoldercreator"
            };

            this.ProjectLocatorConfig = new ProjectLocatorConfig
            {
                AdminGroup = config["ProjectLocator:AdminGroup"]!,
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
                UserGroup = config["DocumentProcessor:UserGroup"] ?? "AHI\\Portal - Developers",
                AdminGroup = config["DocumentProcessor:AdminGroup"] ?? "AHI\\Portal - Developers"
            };

            this.ESGDashboardConfig = new ESGDashboardConfig
            {
                AdminGroup = config["ESGDashboard:AdminGroup"] ?? "AHI\\Portal - Developers",
                UserGroup = config["ESGDashboard:UserGroup"] ?? "AHI\\Portal - Developers",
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
