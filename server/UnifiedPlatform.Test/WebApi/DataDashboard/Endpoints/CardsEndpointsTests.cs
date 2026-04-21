using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules.DataDashboard;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Security;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DataDashboard.Endpoints
{
    [TestClass]
    public class CardsEndpointsTests
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";
        private Mock<ICardsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<ICardsService>();
        }

        [TestMethod]
        public void AddCardsEndpoints_WhenWriteEndpointsAreMapped_RequiresAdminAuthorization()
        {
            var builder = WebApplication.CreateBuilder();
            builder.Services.AddScoped(_ => Mock.Of<ICardsService>());
            var app = builder.Build();

            app.AddCardsEndpoints("/data-dashboards");

            var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(x => x.Endpoints).OfType<RouteEndpoint>().ToList();

            AssertEndpointRequiresPolicy(endpoints, "POST", "/data-dashboards/cards", DataDashboardAuthorizationPolicies.DataDashboardAdminVerification);
            AssertEndpointRequiresPolicy(endpoints, "PUT", "/data-dashboards/cards/{id}", DataDashboardAuthorizationPolicies.DataDashboardAdminVerification);
            AssertEndpointRequiresPolicy(endpoints, "DELETE", "/data-dashboards/cards/{id}", DataDashboardAuthorizationPolicies.DataDashboardAdminVerification);
        }

        [TestMethod]
        public async Task DataDashboardAdminPolicy_WhenHttpContextContainsAdminClaim_Succeeds()
        {
            var builder = WebApplication.CreateBuilder();
            var configurationService = Mock.Of<IConfigurationService>();
            var moduleSecurityService = new Mock<IModuleSecurityService>();

            moduleSecurityService
                .Setup(x => x.GetSecurityGroupsAsync("ESGDashboard", It.IsAny<string>()))
                .ReturnsAsync((string _, string roleType) => Result.Success<IEnumerable<string>>([$"ESGDashboard_{roleType}"]));

            new Module().Initialize(builder, configurationService, moduleSecurityService.Object);

            await using var serviceProvider = builder.Services.BuildServiceProvider();
            var authorizationService = serviceProvider.GetRequiredService<IAuthorizationService>();
            var context = new DefaultHttpContext
            {
                RequestServices = serviceProvider
            };
            context.Items[ClaimsMiddleware.HttpContextClaimsKey] = new List<string> { AdminClaim };

            var result = await authorizationService.AuthorizeAsync(
                new ClaimsPrincipal(),
                context,
                DataDashboardAuthorizationPolicies.DataDashboardAdminVerification);

            Assert.IsTrue(result.Succeeded);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenCardsExist_ReturnsOkWithCards()
        {
            var cards = new List<DataDashboardCard>
            {
                CreateCard(1, 1, "Total Emissions"),
                CreateCard(2, 1, "Water Usage")
            };

            _mockService.Setup(x => x.GetAllCards(false)).ReturnsAsync(cards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetAllAsync",
                false,
                _mockService.Object,
                CreateUserContext());

            var okResult = result as Ok<IEnumerable<CardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNonAdminRequestsInactiveContent_ReturnsForbid()
        {
            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetAllAsync",
                true,
                _mockService.Object,
                CreateUserContext());

            Assert.IsInstanceOfType<ForbidHttpResult>(result);
            _mockService.Verify(x => x.GetAllCards(It.IsAny<bool>()), Times.Never);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenAdminRequestsInactiveContent_CallsServiceWithIncludeInactive()
        {
            _mockService.Setup(x => x.GetAllCards(true)).ReturnsAsync([CreateCard(1, 1, "Hidden Card")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetAllAsync",
                true,
                _mockService.Object,
                CreateAdminContext());

            var okResult = result as Ok<IEnumerable<CardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            _mockService.Verify(x => x.GetAllCards(true), Times.Once);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCardExists_ReturnsOkWithCard()
        {
            _mockService.Setup(x => x.GetCardById(1, false)).ReturnsAsync(CreateCard(1, 1, "Total Emissions"));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetByIdAsync",
                1,
                false,
                _mockService.Object,
                CreateUserContext());

            var okResult = result as Ok<CardViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCardHasRounding_ReturnsRoundingFields()
        {
            var card = CreateCard(9, 1, "Rounded Card");
            card.RoundEnabled = true;
            card.RoundMode = "up";
            card.RoundDecimalPlaces = 2;
            _mockService.Setup(x => x.GetCardById(9, false)).ReturnsAsync(card);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetByIdAsync",
                9,
                false,
                _mockService.Object,
                CreateUserContext());

            var okResult = result as Ok<CardViewModel>;
            Assert.IsNotNull(okResult);
            Assert.IsTrue(okResult.Value!.RoundEnabled);
            Assert.AreEqual("up", okResult.Value.RoundMode);
            Assert.AreEqual(2, okResult.Value.RoundDecimalPlaces);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenAdminRequestsInactiveContent_CallsServiceWithIncludeInactive()
        {
            _mockService.Setup(x => x.GetCardById(7, true)).ReturnsAsync(CreateCard(7, 1, "Hidden Card"));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetByIdAsync",
                7,
                true,
                _mockService.Object,
                CreateAdminContext());

            var okResult = result as Ok<CardViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(7, okResult.Value!.Id);
        }

        [TestMethod]
        public async Task GetCardsByDashboardAsync_WhenCardsExist_ReturnsOkWithCards()
        {
            _mockService.Setup(x => x.GetCardsByDashboard(1, false)).ReturnsAsync([CreateCard(1, 1, "Total Emissions")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetCardsByDashboardAsync",
                1,
                false,
                _mockService.Object,
                CreateUserContext());

            var okResult = result as Ok<IEnumerable<CardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetCardsByDashboardAsync_WhenNonAdminRequestsInactiveContent_ReturnsForbid()
        {
            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetCardsByDashboardAsync",
                1,
                true,
                _mockService.Object,
                CreateUserContext());

            Assert.IsInstanceOfType<ForbidHttpResult>(result);
            _mockService.Verify(x => x.GetCardsByDashboard(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [TestMethod]
        public async Task GetCardsBySectionAsync_WhenAdminRequestsInactiveContent_CallsServiceWithIncludeInactive()
        {
            _mockService.Setup(x => x.GetCardsBySection(10, true)).ReturnsAsync([CreateCard(3, 1, "Hidden Section Card")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetCardsBySectionAsync",
                10,
                true,
                _mockService.Object,
                CreateAdminContext());

            var okResult = result as Ok<IEnumerable<CardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            _mockService.Verify(x => x.GetCardsBySection(10, true), Times.Once);
        }

        private static HttpContext CreateUserContext()
        {
            return new DefaultHttpContext();
        }

        private static HttpContext CreateAdminContext()
        {
            var context = new DefaultHttpContext();
            context.Items["UserClaims"] = new List<string> { AdminClaim };
            return context;
        }

        private static DataDashboardCard CreateCard(int id, int dashboardId, string title)
        {
            return new DataDashboardCard
            {
                Id = id,
                DashboardId = dashboardId,
                CardTypeId = 1,
                MetricId = 10,
                Title = title,
                Description = "desc",
                DisplayOrder = id,
                IsActive = true,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                ShowBorder = true,
                ShowAggregationStrategy = true,
                RoundEnabled = false,
                RoundMode = null,
                RoundDecimalPlaces = null,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsDeleted = false
            };
        }

        private static void AssertEndpointRequiresPolicy(IEnumerable<RouteEndpoint> endpoints, string httpMethod, string routePattern, string expectedPolicy)
        {
            var matchingEndpoints = endpoints.Where(e =>
                (string.Equals(e.RoutePattern.RawText, routePattern, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(e.RoutePattern.RawText, routePattern.TrimStart('/'), StringComparison.OrdinalIgnoreCase) ||
                 (e.DisplayName?.Contains($"{httpMethod} {routePattern}", StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (e.DisplayName?.Contains($"{httpMethod} {routePattern.TrimStart('/')}", StringComparison.OrdinalIgnoreCase) ?? false)) &&
                e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(httpMethod, StringComparer.OrdinalIgnoreCase) == true);

            Assert.IsTrue(matchingEndpoints.Any(endpoint =>
                endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(a => a.Policy == expectedPolicy)));
        }
    }
}
