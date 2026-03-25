using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.DueDiligence;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Endpoints
{
    [TestClass]
    public class DueDiligenceAoiPreviewEndpointsTests
    {
        [TestMethod]
        public async Task PreviewAsync_WhenServiceReturnsPreview_ReturnsOk()
        {
            var preview = new DueDiligenceAoiPreviewResponse
            {
                Geometry = JsonDocument.Parse("""{"type":"Polygon"}""").RootElement.Clone(),
                Bounds = new DueDiligenceMapBoundsViewModel
                {
                    West = -112.1,
                    South = 33.3,
                    East = -111.9,
                    North = 33.4
                },
                Warnings = ["Check the uploaded boundary."],
                Metadata = new DueDiligenceAoiPreviewMetadataViewModel
                {
                    SourceMode = "draw",
                    SourceFileName = null,
                    GeometryType = "Polygon",
                    FeatureCount = 1,
                    WasPolygonized = false,
                    AreaSquareMeters = 10,
                    CentroidLongitude = -112.0,
                    CentroidLatitude = 33.35
                }
            };

            var mockService = new Mock<IDueDiligenceAoiPreviewService>();
            mockService
                .Setup(x => x.PreviewAsync(It.IsAny<DueDiligenceAoiPreviewRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(preview);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DueDiligenceAoiPreviewEndpoints),
                "PreviewAsync",
                new DueDiligenceAoiPreviewRequest(),
                mockService.Object,
                CancellationToken.None);

            var okResult = result as Ok<DueDiligenceAoiPreviewResponse>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual("draw", okResult.Value!.Metadata.SourceMode);
            Assert.AreEqual(33.4, okResult.Value!.Bounds.North);
            Assert.AreEqual("Polygon", okResult.Value!.Metadata.GeometryType);
        }

        [TestMethod]
        public async Task PreviewAsync_WhenServiceThrowsArgumentException_ReturnsBadRequest()
        {
            var mockService = new Mock<IDueDiligenceAoiPreviewService>();
            mockService
                .Setup(x => x.PreviewAsync(It.IsAny<DueDiligenceAoiPreviewRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ArgumentException("Either an uploaded AOI file or drawn GeoJSON is required."));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DueDiligenceAoiPreviewEndpoints),
                "PreviewAsync",
                new DueDiligenceAoiPreviewRequest(),
                mockService.Object,
                CancellationToken.None);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status400BadRequest, statusResult.StatusCode);
        }

        [TestMethod]
        public async Task PreviewAsync_WhenServiceThrowsInvalidOperationException_ReturnsBadRequest()
        {
            var mockService = new Mock<IDueDiligenceAoiPreviewService>();
            mockService
                .Setup(x => x.PreviewAsync(It.IsAny<DueDiligenceAoiPreviewRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("The drawn AOI must be valid GeoJSON."));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DueDiligenceAoiPreviewEndpoints),
                "PreviewAsync",
                new DueDiligenceAoiPreviewRequest(),
                mockService.Object,
                CancellationToken.None);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status400BadRequest, statusResult.StatusCode);
        }
    }
}
