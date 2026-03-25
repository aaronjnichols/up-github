using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.DueDiligence;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Endpoints
{
    [TestClass]
    public class DueDiligenceViewerEndpointsTests
    {
        private Mock<IClaimsService> _mockClaimsService = null!;
        private Mock<ICurrentUserService> _mockCurrentUserService = null!;
        private Mock<IDueDiligenceChatService> _mockChatService = null!;
        private Mock<IDueDiligenceReportRequestsService> _mockReportRequestsService = null!;
        private Mock<IDueDiligenceViewerArtifactsService> _mockViewerArtifactsService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockClaimsService = new Mock<IClaimsService>();
            _mockCurrentUserService = new Mock<ICurrentUserService>();
            _mockChatService = new Mock<IDueDiligenceChatService>();
            _mockReportRequestsService = new Mock<IDueDiligenceReportRequestsService>();
            _mockViewerArtifactsService = new Mock<IDueDiligenceViewerArtifactsService>();
        }

        [TestMethod]
        public async Task GetViewerAsync_WhenRequestIsNotVisible_ReturnsNotFound()
        {
            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\owner");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\owner", "DUEDILIGENCE_ADMIN")).ReturnsAsync(false);
            _mockReportRequestsService.Setup(x => x.GetVisibleByIdAsync(42, "AHI\\owner", false)).ReturnsAsync((DueDiligenceReportRequest?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DueDiligenceViewerEndpoints),
                "GetViewerAsync",
                42,
                _mockReportRequestsService.Object,
                _mockViewerArtifactsService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object,
                CancellationToken.None);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status404NotFound, statusResult.StatusCode);
        }

        [TestMethod]
        public async Task GetViewerAsync_WhenRequestIsVisible_ReturnsMappedResponse()
        {
            var request = CreateRequest(42, "AHI\\owner", "COMPLETE");
            var analysisResults = JsonDocument.Parse("""{"analysis":"value"}""").RootElement.Clone();

            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\owner");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\owner", "DUEDILIGENCE_ADMIN")).ReturnsAsync(false);
            _mockReportRequestsService.Setup(x => x.GetVisibleByIdAsync(42, "AHI\\owner", false)).ReturnsAsync(request);
            _mockViewerArtifactsService.Setup(x => x.GetViewerPackageAsync(request, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DueDiligenceViewerPackage
                {
                    AnalysisResults = analysisResults,
                    Layers =
                    [
                        new DueDiligenceMapLayerViewModel
                        {
                            Id = "layer-1",
                            Name = "Flood Zones",
                            Group = "Results",
                            GeometryType = "Polygon",
                            SourceUrl = "/duediligence/reportrequests/42/viewer/files/layers/flood.geojson",
                            VisibleByDefault = true,
                            ZIndex = 400
                        }
                    ],
                    Artifacts =
                    [
                        new DueDiligenceViewerArtifactDownloadViewModel
                        {
                            Id = "artifact-1",
                            Name = "Report",
                            Kind = "artifact",
                            ContentType = "application/pdf",
                            DownloadUrl = "/duediligence/reportrequests/42/viewer/files/report.pdf"
                        }
                    ],
                    Warnings = ["Check the viewer manifest."],
                    ChatEnabled = true
                });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DueDiligenceViewerEndpoints),
                "GetViewerAsync",
                42,
                _mockReportRequestsService.Object,
                _mockViewerArtifactsService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object,
                CancellationToken.None);

            var okResult = result as Ok<DueDiligenceViewerResponse>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(42, okResult.Value!.Request.Id);
            Assert.AreEqual("COMPLETE", okResult.Value!.RequestStatus);
            Assert.AreEqual("COMPLETE", okResult.Value!.Request.Status);
            Assert.AreEqual("value", okResult.Value!.AnalysisResults!.Value.GetProperty("analysis").GetString());
            Assert.AreEqual("layer-1", okResult.Value!.LayerCatalog[0].Id);
            Assert.AreEqual("artifact-1", okResult.Value!.ArtifactDownloads[0].Id);
            Assert.IsTrue(okResult.Value!.ChatEnabled);
            Assert.AreEqual("Check the viewer manifest.", okResult.Value!.Warnings[0]);
            Assert.AreEqual("a.pdf", okResult.Value!.Request.Files[0].FileName);
            Assert.AreEqual("analysis.zip", okResult.Value!.Request.Outputs[0].FileName);
        }

        [TestMethod]
        public async Task GetViewerFileAsync_WhenFileIsReturned_ReturnsFileResult()
        {
            var request = CreateRequest(42, "AHI\\owner", "COMPLETE");

            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\owner");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\owner", "DUEDILIGENCE_ADMIN")).ReturnsAsync(false);
            _mockReportRequestsService.Setup(x => x.GetVisibleByIdAsync(42, "AHI\\owner", false)).ReturnsAsync(request);
            _mockViewerArtifactsService.Setup(x => x.GetFileAsync(request, "layers/results.geojson", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DueDiligenceViewerFileResult
                {
                    Content = new MemoryStream([1, 2, 3]),
                    FileName = "results.geojson",
                    ContentType = "application/geo+json"
                });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DueDiligenceViewerEndpoints),
                "GetViewerFileAsync",
                42,
                "layers/results.geojson",
                _mockReportRequestsService.Object,
                _mockViewerArtifactsService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object,
                CancellationToken.None);

            Assert.IsInstanceOfType(result, typeof(IFileHttpResult));
        }

        [TestMethod]
        public async Task ChatAsync_WhenRequestIsVisible_ReturnsChatResponse()
        {
            var request = CreateRequest(42, "AHI\\owner", "COMPLETE");
            var analysisResults = JsonDocument.Parse("""{"analysis":"value"}""").RootElement.Clone();

            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\owner");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\owner", "DUEDILIGENCE_ADMIN")).ReturnsAsync(false);
            _mockReportRequestsService.Setup(x => x.GetVisibleByIdAsync(42, "AHI\\owner", false)).ReturnsAsync(request);
            _mockViewerArtifactsService.Setup(x => x.GetViewerPackageAsync(request, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DueDiligenceViewerPackage
                {
                    AnalysisResults = analysisResults,
                    Layers = [],
                    Artifacts = [],
                    Warnings = [],
                    ChatEnabled = true
                });
            _mockChatService.Setup(x => x.ChatAsync(It.IsAny<DueDiligenceChatRequest>(), analysisResults, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DueDiligenceChatResponse
                {
                    LatestUserMessage = "Where is the site?",
                    RecentConversation = [],
                    Answer = "The site is in a flood zone.",
                    UsedSections = ["analysis"]
                });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DueDiligenceViewerEndpoints),
                "ChatAsync",
                42,
                new DueDiligenceChatRequest
                {
                    LatestUserMessage = "Where is the site?"
                },
                _mockReportRequestsService.Object,
                _mockViewerArtifactsService.Object,
                _mockChatService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object,
                CancellationToken.None);

            var okResult = result as Ok<DueDiligenceChatResponse>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual("The site is in a flood zone.", okResult.Value!.Answer);
            Assert.AreEqual("analysis", okResult.Value!.UsedSections[0]);
        }

        private static DueDiligenceReportRequest CreateRequest(int id, string createdBy, string status)
        {
            return new DueDiligenceReportRequest
            {
                Id = id,
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "https://example.test/logo.png",
                MapScale = 100,
                IncludeReport = true,
                Status = status,
                CreatedUtc = 1000,
                CreatedBy = createdBy,
                ModifiedUtc = 2000,
                ModifiedBy = createdBy,
                IsDeleted = false,
                DueDiligenceReportRequestFiles =
                [
                    new DueDiligenceReportRequestFile
                    {
                        Id = 1,
                        ReportRequestId = id,
                        FileName = "a.pdf",
                        FileType = "pdf",
                        FileSize = 10,
                        FileUrl = "https://example.test/a.pdf",
                        CreatedUtc = 100,
                        CreatedBy = createdBy,
                        ModifiedUtc = 100,
                        ModifiedBy = createdBy,
                        IsDeleted = false
                    }
                ],
                DueDiligenceReportRequestOutputs =
                [
                    new DueDiligenceReportRequestOutput
                    {
                        Id = 1,
                        ReportRequestId = id,
                        FileName = "analysis.zip",
                        FileType = "zip",
                        FileSize = 100,
                        FileUrl = "https://example.test/analysis.zip",
                        CreatedUtc = 200,
                        CreatedBy = createdBy,
                        ModifiedUtc = 200,
                        ModifiedBy = createdBy,
                        IsDeleted = false
                    }
                ]
            };
        }
    }
}
