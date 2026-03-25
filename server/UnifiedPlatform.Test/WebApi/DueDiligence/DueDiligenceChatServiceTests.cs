using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Services
{
    [TestClass]
    public class DueDiligenceChatServiceTests
    {
        [TestMethod]
        public async Task ChatAsync_WhenLatestUserMessageIsBlank_ThrowsArgumentException()
        {
            var service = new DueDiligenceChatService(new TestConfigurationService());

            try
            {
                await service.ChatAsync(new DueDiligenceChatRequest
                {
                    LatestUserMessage = "   "
                }, null);
                Assert.Fail("Expected ArgumentException.");
            }
            catch (ArgumentException)
            {
            }
        }

        [TestMethod]
        public async Task ChatAsync_WhenAnalysisResultsAreMissing_ReturnsCannedResponseAndNormalizesConversation()
        {
            var service = new DueDiligenceChatService(new TestConfigurationService());
            var request = new DueDiligenceChatRequest
            {
                LatestUserMessage = "Where is the site?",
                RecentConversation =
                [
                    new DueDiligenceChatTurn { Role = "user", Message = "  Turn 1  " },
                    new DueDiligenceChatTurn { Role = "assistant", Message = "  Turn 2  " },
                    new DueDiligenceChatTurn { Role = "user", Message = "  Turn 3  " },
                    new DueDiligenceChatTurn { Role = "assistant", Message = "  Turn 4  " },
                    new DueDiligenceChatTurn { Role = "user", Message = "  Turn 5  " },
                    new DueDiligenceChatTurn { Role = "assistant", Message = "  Turn 6  " },
                    new DueDiligenceChatTurn { Role = "user", Message = "  Turn 7  " },
                    new DueDiligenceChatTurn { Role = "assistant", Message = "  Turn 8  " },
                    new DueDiligenceChatTurn { Role = "user", Message = "  Turn 9  " },
                    new DueDiligenceChatTurn { Role = "assistant", Message = "   " }
                ]
            };

            var response = await service.ChatAsync(request, null);

            Assert.AreEqual("Where is the site?", response.LatestUserMessage);
            Assert.AreEqual("Analysis results are not available for this request yet, so I can't answer questions about the site just yet.", response.Answer);
            Assert.AreEqual(8, response.RecentConversation.Length);
            Assert.AreEqual("assistant", response.RecentConversation[0].Role);
            Assert.AreEqual("Turn 2", response.RecentConversation[0].Message);
            Assert.AreEqual("user", response.RecentConversation[^1].Role);
            Assert.AreEqual("Turn 9", response.RecentConversation[^1].Message);
            Assert.AreEqual(0, response.UsedSections.Length);
        }

        private sealed class TestConfigurationService : IConfigurationService
        {
            public string AzureConnectionString => string.Empty;
            public string BIConnectionString => string.Empty;
            public string UnifiedPlatformConnectionString => string.Empty;
            public string VisionConnectionString => string.Empty;
            public string MicrosoftGraphAppId => string.Empty;
            public string MicrosoftGraphClientSecret => string.Empty;
            public string MicrosoftGraphTenantId => string.Empty;
            public ProjectFolderCreatorConfig ProjectFolderCreatorConfig => new() { ContainerName = string.Empty };
            public TitleResearchConfig TitleResearchConfig => new() { ContainerName = string.Empty };
            public ProjectLocatorConfig ProjectLocatorConfig => new() { ApiKey = string.Empty };
            public DocumentProcessorConfig DocumentProcessorConfig => new();
            public DocumentSearchConfig DocumentSearchConfig => new();
            public OpenAIConfig OpenAIConfig => new()
            {
                EmbeddingEndpointUrl = string.Empty,
                ChatEndpointUrl = string.Empty,
                ApiKey = string.Empty,
                EmbeddingModel = string.Empty,
                ChatModel = string.Empty
            };
            public PDQConnectConfig PDQConnectConfig => new()
            {
                ApiUrl = string.Empty,
                ApiKey = string.Empty
            };
            public NotificationConfig NotificationConfig => new()
            {
                SystemSenderEmail = "system@atwell.com",
                InAppSenderIdentifier = "system",
                ClientAppUrl = string.Empty
            };
            public EntraUserConfig EntraUserConfig => new();
        }
    }
}
