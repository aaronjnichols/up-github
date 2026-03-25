using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence
{
    [TestClass]
    public class DueDiligenceReportRequestsEndpointsTests
    {
        private Mock<ICurrentUserService> _mockCurrentUserService = null!;
        private Mock<IClaimsService> _mockClaimsService = null!;
        private Mock<IDueDiligenceReportRequestsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockCurrentUserService = new Mock<ICurrentUserService>();
            _mockClaimsService = new Mock<IClaimsService>();
            _mockService = new Mock<IDueDiligenceReportRequestsService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenCallerIsNotAdmin_ReturnsOnlyCurrentUsersRequests()
        {
            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\owner");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\owner", "DUEDILIGENCE_ADMIN")).ReturnsAsync(false);
            _mockService.Setup(x => x.GetRecentAsync(It.IsAny<long>(), "AHI\\owner"))
                .ReturnsAsync([CreateRequest(1, "AHI\\owner", "READY")]);

            var result = await DueDiligenceReportRequestsEndpoints.GetAllAsync(
                _mockService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object);

            var okResult = result as Ok<IEnumerable<DueDiligenceReportRequestViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.HasCount(1, okResult.Value!.ToList());
            Assert.AreEqual("READY", okResult.Value!.Single().Status);

            _mockService.Verify(x => x.GetRecentAsync(It.IsAny<long>(), "AHI\\owner"), Times.Once);
            _mockService.Verify(x => x.GetRecentAsync(It.IsAny<long>()), Times.Never);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenCallerIsAdmin_ReturnsAllRecentRequests()
        {
            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\admin");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\admin", "DUEDILIGENCE_ADMIN")).ReturnsAsync(true);
            _mockService.Setup(x => x.GetRecentAsync(It.IsAny<long>()))
                .ReturnsAsync([CreateRequest(1, "AHI\\owner", "READY"), CreateRequest(2, "AHI\\other", "PENDING")]);

            var result = await DueDiligenceReportRequestsEndpoints.GetAllAsync(
                _mockService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object);

            var okResult = result as Ok<IEnumerable<DueDiligenceReportRequestViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.HasCount(2, okResult.Value!.ToList());
            Assert.AreEqual("READY", okResult.Value!.First().Status);

            _mockService.Verify(x => x.GetRecentAsync(It.IsAny<long>()), Times.Once);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCallerOwnsRequest_ReturnsMappedRequest()
        {
            var request = CreateRequest(42, "AHI\\owner", "COMPLETE");

            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\owner");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\owner", "DUEDILIGENCE_ADMIN")).ReturnsAsync(false);
            _mockService.Setup(x => x.GetByIdAsync(request.Id)).ReturnsAsync(request);

            var result = await DueDiligenceReportRequestsEndpoints.GetByIdAsync(
                request.Id,
                _mockService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object);

            var okResult = result as Ok<DueDiligenceReportRequestViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual("COMPLETE", okResult.Value!.Status);
            Assert.AreEqual(request.DueDiligenceReportRequestFiles.Count, okResult.Value!.Files.Count);
            Assert.AreEqual(request.DueDiligenceReportRequestOutputs.Count, okResult.Value!.Outputs.Count);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCallerIsNotOwnerOrAdmin_ReturnsNotFound()
        {
            var request = CreateRequest(42, "AHI\\other", "COMPLETE");

            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\owner");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\owner", "DUEDILIGENCE_ADMIN")).ReturnsAsync(false);
            _mockService.Setup(x => x.GetByIdAsync(request.Id)).ReturnsAsync(request);

            var result = await DueDiligenceReportRequestsEndpoints.GetByIdAsync(
                request.Id,
                _mockService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status404NotFound, statusResult.StatusCode);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCallerIsAdmin_ReturnsMappedRequest()
        {
            var request = CreateRequest(42, "AHI\\other", "COMPLETE");

            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\admin");
            _mockClaimsService.Setup(x => x.HasClaimAsync("AHI\\admin", "DUEDILIGENCE_ADMIN")).ReturnsAsync(true);
            _mockService.Setup(x => x.GetByIdAsync(request.Id)).ReturnsAsync(request);

            var result = await DueDiligenceReportRequestsEndpoints.GetByIdAsync(
                request.Id,
                _mockService.Object,
                _mockCurrentUserService.Object,
                _mockClaimsService.Object);

            var okResult = result as Ok<DueDiligenceReportRequestViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual("COMPLETE", okResult.Value!.Status);
        }

        [TestMethod]
        public async Task CreateAsync_WhenServiceRejectsInvalidFileUrl_ReturnsBadRequest()
        {
            _mockService.Setup(x => x.CreateAsync(It.IsAny<DueDiligenceReportRequestSubmission>()))
                .ThrowsAsync(new ArgumentException("File URL must reference a portal-managed uploaded AOI attachment."));

            var result = await DueDiligenceReportRequestsEndpoints.CreateAsync(
                new DueDiligenceReportRequestSubmission
                {
                    Files = [],
                    ProjectName = "Project",
                    ProjectNumber = "P-001",
                    CompanyName = "Company",
                    DrawnBy = "JD",
                    LogoUrl = ""
                },
                _mockService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status400BadRequest, statusResult.StatusCode);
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
