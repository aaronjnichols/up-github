using Microsoft.Extensions.Configuration;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test.Common;

[TestClass]
public class ConfigurationServiceTests
{
    [TestMethod]
    public void TitleResearchConfig_WhenMissing_UsesFallbackContainerName()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:azureConnectionString"] = "UseDevelopmentStorage=true",
                ["ConnectionStrings:biConnectionString"] = "Server=(local)",
                ["ConnectionStrings:unifiedPlatformConnectionString"] = "Server=(local)",
                ["ConnectionStrings:visionConnectionString"] = "Server=(local)",
                ["MicrosoftGraph:AppId"] = "app",
                ["MicrosoftGraph:ClientSecret"] = "secret",
                ["MicrosoftGraph:TenantId"] = "tenant"
            })
            .Build();

        var service = new ConfigurationService(configuration);

        Assert.AreEqual("title-research", service.TitleResearchConfig.ContainerName);
    }

    [TestMethod]
    public void TitleResearchConfig_WhenConfigured_UsesConfiguredContainerName()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:azureConnectionString"] = "UseDevelopmentStorage=true",
                ["ConnectionStrings:biConnectionString"] = "Server=(local)",
                ["ConnectionStrings:unifiedPlatformConnectionString"] = "Server=(local)",
                ["ConnectionStrings:visionConnectionString"] = "Server=(local)",
                ["MicrosoftGraph:AppId"] = "app",
                ["MicrosoftGraph:ClientSecret"] = "secret",
                ["MicrosoftGraph:TenantId"] = "tenant",
                ["TitleResearch:ContainerName"] = "custom-container"
            })
            .Build();

        var service = new ConfigurationService(configuration);

        Assert.AreEqual("custom-container", service.TitleResearchConfig.ContainerName);
    }
}
