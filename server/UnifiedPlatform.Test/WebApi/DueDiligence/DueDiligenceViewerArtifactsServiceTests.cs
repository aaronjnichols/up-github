using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;

namespace UnifiedPlatform.Test.WebApi.DueDiligence
{
    [TestClass]
    public class DueDiligenceViewerArtifactsServiceTests
    {
        [TestMethod]
        public async Task GetViewerPackageAsync_WhenLatestOutputIsMissing_ReturnsEmptyPackage()
        {
            var service = CreateService();
            var request = new DueDiligenceReportRequest
            {
                Id = 42,
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "https://example.test/logo.png",
                MapScale = 100,
                IncludeReport = true,
                Status = "PENDING",
                CreatedUtc = 1000,
                CreatedBy = "creator",
                ModifiedUtc = 1000,
                ModifiedBy = "creator",
                IsDeleted = false
            };

            var package = await service.GetViewerPackageAsync(request);

            Assert.IsNotNull(package);
            Assert.IsNull(package.AnalysisResults);
            Assert.AreEqual(0, package.Layers.Count);
            Assert.AreEqual(0, package.Artifacts.Count);
            Assert.AreEqual(0, package.Warnings.Count);
            Assert.IsFalse(package.ChatEnabled);
        }

        [TestMethod]
        public async Task GetViewerPackageAsync_WhenRequestIsCompleteButOutputIsMissing_ReturnsWarning()
        {
            var service = CreateService();
            var request = new DueDiligenceReportRequest
            {
                Id = 42,
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "https://example.test/logo.png",
                MapScale = 100,
                IncludeReport = true,
                Status = "COMPLETE",
                CreatedUtc = 1000,
                CreatedBy = "creator",
                ModifiedUtc = 1000,
                ModifiedBy = "creator",
                IsDeleted = false
            };

            var package = await service.GetViewerPackageAsync(request);

            Assert.IsNotNull(package);
            Assert.AreEqual(1, package.Warnings.Count);
            Assert.AreEqual("This request is marked complete, but the analysis package is not available yet.", package.Warnings[0]);
            Assert.IsFalse(package.ChatEnabled);
        }

        [TestMethod]
        public async Task GetFileAsync_WhenRelativePathIsInvalid_ReturnsNull()
        {
            var service = CreateService();
            var request = new DueDiligenceReportRequest
            {
                Id = 42,
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "https://example.test/logo.png",
                MapScale = 100,
                IncludeReport = true,
                Status = "PENDING",
                CreatedUtc = 1000,
                CreatedBy = "creator",
                ModifiedUtc = 1000,
                ModifiedBy = "creator",
                IsDeleted = false
            };

            var file = await service.GetFileAsync(request, "../secrets.txt");

            Assert.IsNull(file);
        }

        private static DueDiligenceViewerArtifactsService CreateService()
        {
            var blobServiceClient = new Mock<BlobServiceClient>().Object;
            var logger = new Mock<ILogger<DueDiligenceViewerArtifactsService>>().Object;
            return new DueDiligenceViewerArtifactsService(blobServiceClient, logger);
        }
    }
}
