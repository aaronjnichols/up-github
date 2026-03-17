using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Endpoints
{
    [TestClass]
    public class DueDiligenceServicesEndpointsTests
    {
        private Mock<IDueDiligenceServicesService> _mockServices = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockServices = new Mock<IDueDiligenceServicesService>();
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenIncludeLazDefaultIsTrue_PreservesTrueValue()
        {
            var service = new DueDiligenceService
            {
                Id = 1,
                Code = "USGS_TOPO",
                Name = "USGS DEM",
                Description = "Download DEM data",
                BaseUrl = "http://example.test",
                IsActive = true,
                CreatedUtc = 1,
                CreatedBy = "tester",
                ModifiedUtc = 1,
                ModifiedBy = "tester",
                DueDiligenceServiceOptions =
                [
                    new DueDiligenceServiceOption
                    {
                        Id = 10,
                        ServiceId = 1,
                        TypeCode = "Boolean",
                        Code = "INCLUDE_LAZ",
                        Name = "Include LAZ",
                        DefaultValue = "True",
                        IsActive = true,
                        CreatedUtc = 1,
                        CreatedBy = "tester",
                        ModifiedUtc = 1,
                        ModifiedBy = "tester",
                        IsDeleted = false
                    }
                ]
            };

            _mockServices.Setup(x => x.GetServiceByIdAsync(service.Id)).ReturnsAsync(service);

            var result = await DueDiligenceServicesEndpoints.GetByIdAsync(
                service.Id,
                _mockServices.Object);

            var okResult = result as Ok<DueDiligenceServiceViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual("true", okResult.Value!.Options.Single().DefaultValue);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenServiceIsMissing_ReturnsNotFound()
        {
            _mockServices.Setup(x => x.GetServiceByIdAsync(99)).ReturnsAsync((DueDiligenceService?)null);

            var result = await DueDiligenceServicesEndpoints.GetByIdAsync(
                99,
                _mockServices.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status404NotFound, statusResult.StatusCode);
        }
    }
}
