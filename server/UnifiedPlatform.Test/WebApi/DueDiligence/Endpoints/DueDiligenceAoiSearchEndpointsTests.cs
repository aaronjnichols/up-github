using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Moq;
using Moq.Protected;
using UnifiedPlatform.WebApi.Modules.DueDiligence;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Endpoints
{
    [TestClass]
    public class DueDiligenceAoiSearchEndpointsTests
    {
        [TestMethod]
        public async Task SearchAsync_WhenQueryTooShort_ReturnsEmptyResults()
        {
            var httpClientFactory = new Mock<IHttpClientFactory>(MockBehavior.Strict);

            var result = await DueDiligenceAoiSearchEndpoints.SearchAsync("12", httpClientFactory.Object, CancellationToken.None);

            AssertStatusCode(result, StatusCodes.Status200OK);

            var payload = AssertValueType<IEnumerable<DueDiligenceAoiSearchResultViewModel>>(result);
            Assert.AreEqual(0, payload.Count());
            httpClientFactory.Verify(x => x.CreateClient(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task SearchAsync_WhenCensusReturnsMatches_MapsAndLimitsResults()
        {
            var responsePayload = new
            {
                result = new
                {
                    addressMatches = Enumerable.Range(1, 7).Select(index => new
                    {
                        matchedAddress = $"Address {index}",
                        coordinates = new
                        {
                            x = -111.9 + index,
                            y = 33.4 + index,
                        }
                    })
                }
            };

            var httpClientFactory = CreateHttpClientFactory(HttpStatusCode.OK, JsonSerializer.Serialize(responsePayload));

            var result = await DueDiligenceAoiSearchEndpoints.SearchAsync("Phoenix", httpClientFactory.Object, CancellationToken.None);

            AssertStatusCode(result, StatusCodes.Status200OK);

            var payload = AssertValueType<List<DueDiligenceAoiSearchResultViewModel>>(result);
            Assert.AreEqual(5, payload.Count);
            Assert.AreEqual("Address 1", payload[0].Label);
            Assert.AreEqual(-110.9, payload[0].Longitude, 0.0001);
            Assert.AreEqual(34.4, payload[0].Latitude, 0.0001);
        }

        [TestMethod]
        public async Task SearchAsync_WhenCensusFails_ReturnsBadGateway()
        {
            var httpClientFactory = CreateHttpClientFactory(HttpStatusCode.BadGateway, "{}");

            var result = await DueDiligenceAoiSearchEndpoints.SearchAsync("Phoenix", httpClientFactory.Object, CancellationToken.None);

            AssertStatusCode(result, StatusCodes.Status502BadGateway);
        }

        private static Mock<IHttpClientFactory> CreateHttpClientFactory(HttpStatusCode statusCode, string content)
        {
            var handler = new Mock<HttpMessageHandler>();
            handler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent(content, Encoding.UTF8, "application/json")
                });

            var httpClientFactory = new Mock<IHttpClientFactory>();
            httpClientFactory.Setup(x => x.CreateClient(It.IsAny<string>())).Returns(new HttpClient(handler.Object));
            return httpClientFactory;
        }

        private static void AssertStatusCode(IResult result, int expectedStatusCode)
        {
            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(expectedStatusCode, statusResult.StatusCode);
        }

        private static T AssertValueType<T>(IResult result)
        {
            var valueResult = result as IValueHttpResult;
            Assert.IsNotNull(valueResult);
            Assert.IsInstanceOfType(valueResult.Value, typeof(T));
            return (T)valueResult.Value!;
        }
    }
}
