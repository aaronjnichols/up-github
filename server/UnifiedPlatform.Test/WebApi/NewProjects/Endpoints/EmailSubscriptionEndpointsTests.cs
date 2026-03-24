using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.NewProjects.Endpoints;
using UnifiedPlatform.WebApi.Modules.NewProjects.Services;
using UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels;

namespace UnifiedPlatform.Test.WebApi.NewProjects.Endpoints
{
    [TestClass]
    public class EmailSubscriptionEndpointsTests
    {
        private const string Username = "AHI\\test.user";

        [TestMethod]
        public async Task CreateAndGetSubscriptions_ReturnIndependentSubscriptions()
        {
            await using var dbContext = CreateDbContext(nameof(CreateAndGetSubscriptions_ReturnIndependentSubscriptions));
            var service = CreateService(dbContext);

            var createProjectsResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "CreateSubscription",
                CreateAuthenticatedHttpContext(),
                CreateRequest("R"),
                service);
            AssertStatusCode(createProjectsResult, StatusCodes.Status201Created);

            var createProposalsResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "CreateSubscription",
                CreateAuthenticatedHttpContext(),
                CreateRequest("P"),
                service);
            AssertStatusCode(createProposalsResult, StatusCodes.Status201Created);

            var getResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "GetUserSubscriptions",
                CreateAuthenticatedHttpContext(),
                service);

            AssertStatusCode(getResult, StatusCodes.Status200OK);

            var subscriptions = AssertValueType<List<EmailSubscriptionViewModel>>(getResult);
            Assert.AreEqual(2, subscriptions.Count);
            CollectionAssert.AreEquivalent(new[] { "R", "P" }, subscriptions.Select(GetChargeType).ToArray());
        }

        [TestMethod]
        public async Task UpdateToggleDelete_ApplyOnlyToTargetSubscription()
        {
            await using var dbContext = CreateDbContext(nameof(UpdateToggleDelete_ApplyOnlyToTargetSubscription));
            var service = CreateService(dbContext);

            var projectSubscription = await service.CreateAsync(CreateRequest("R"), Username);
            var proposalSubscription = await service.CreateAsync(CreateRequest("P"), Username);

            var updateResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "UpdateSubscription",
                CreateAuthenticatedHttpContext(),
                projectSubscription.Id,
                CreateUpdateRequest(subject: "Updated", isActive: false),
                service);
            AssertStatusCode(updateResult, StatusCodes.Status200OK);

            var afterUpdate = await dbContext.EmailSubscriptions
                .Where(x => x.SubscriberUsername == Username && x.ModuleCode == "NewProjects" && !x.IsDeleted)
                .OrderBy(x => x.Id)
                .ToListAsync();
            Assert.IsFalse(afterUpdate.Single(x => x.Id == projectSubscription.Id).IsActive);
            Assert.IsTrue(afterUpdate.Single(x => x.Id == proposalSubscription.Id).IsActive);

            var toggleResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "ToggleSubscriptionActive",
                CreateAuthenticatedHttpContext(),
                projectSubscription.Id,
                service);
            AssertStatusCode(toggleResult, StatusCodes.Status200OK);

            var afterToggle = await dbContext.EmailSubscriptions
                .Where(x => x.SubscriberUsername == Username && x.ModuleCode == "NewProjects" && !x.IsDeleted)
                .OrderBy(x => x.Id)
                .ToListAsync();
            Assert.IsTrue(afterToggle.Single(x => x.Id == projectSubscription.Id).IsActive);
            Assert.IsTrue(afterToggle.Single(x => x.Id == proposalSubscription.Id).IsActive);

            var deleteResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "DeleteSubscription",
                CreateAuthenticatedHttpContext(),
                projectSubscription.Id,
                service);
            AssertStatusCode(deleteResult, StatusCodes.Status204NoContent);

            var afterDelete = await dbContext.EmailSubscriptions
                .Where(x => x.SubscriberUsername == Username && x.ModuleCode == "NewProjects")
                .OrderBy(x => x.Id)
                .ToListAsync();
            Assert.IsTrue(afterDelete.Single(x => x.Id == projectSubscription.Id).IsDeleted);
            Assert.IsFalse(afterDelete.Single(x => x.Id == proposalSubscription.Id).IsDeleted);
        }

        [TestMethod]
        public async Task Endpoints_WhenUnauthenticated_ReturnUnauthorized()
        {
            await using var dbContext = CreateDbContext(nameof(Endpoints_WhenUnauthenticated_ReturnUnauthorized));
            var service = CreateService(dbContext);

            var getResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "GetUserSubscriptions",
                new DefaultHttpContext(),
                service);
            AssertStatusCode(getResult, StatusCodes.Status401Unauthorized);

            var createResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "CreateSubscription",
                new DefaultHttpContext(),
                CreateRequest("R"),
                service);
            AssertStatusCode(createResult, StatusCodes.Status401Unauthorized);
        }

        [TestMethod]
        public async Task UpdateSubscription_WhenRequestInvalid_ReturnsBadRequest()
        {
            await using var dbContext = CreateDbContext(nameof(UpdateSubscription_WhenRequestInvalid_ReturnsBadRequest));
            var service = CreateService(dbContext);

            var created = await service.CreateAsync(CreateRequest("R"), Username);
            var invalidRequest = CreateUpdateRequest(subject: "Updated", isActive: true);
            invalidRequest.TimeZoneId = "Not/A_Real_Zone";

            var updateResult = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(EmailSubscriptionEndpoints),
                "UpdateSubscription",
                CreateAuthenticatedHttpContext(),
                created.Id,
                invalidRequest,
                service);

            AssertStatusCode(updateResult, StatusCodes.Status400BadRequest);
        }

        private static UnifiedPlatformDataContext CreateDbContext(string testName)
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase($"{nameof(EmailSubscriptionEndpointsTests)}_{testName}_{Guid.NewGuid():N}")
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        private static EmailSubscriptionService CreateService(UnifiedPlatformDataContext dbContext)
        {
            var userService = new Mock<IUserService>();
            userService
                .Setup(x => x.GetUserDetailsAsync(It.IsAny<string>()))
                .ReturnsAsync(new UserDetails("test.user@atwell.com", "Test User"));

            return new EmailSubscriptionService(dbContext, userService.Object);
        }

        private static HttpContext CreateAuthenticatedHttpContext()
        {
            var context = new DefaultHttpContext();
            context.User = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.Name, Username),
            ], "TestAuth"));
            return context;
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

        private static CreateEmailSubscriptionRequest CreateRequest(string chargeType)
        {
            using var filterDoc = JsonDocument.Parse($$"""{"profitCenters":["PC-1"],"chargeType":"{{chargeType}}"}""");

            return new CreateEmailSubscriptionRequest
            {
                Subject = chargeType == "P" ? "New Proposals" : "New Signed Projects",
                FilterConfig = filterDoc.RootElement.Clone(),
                Schedule = new ScheduleConfig
                {
                    Type = "daily",
                    Hour = 8,
                    Minute = 0,
                },
                TimeZoneId = "Etc/UTC",
                RollingWindowDays = 1,
            };
        }

        private static UpdateEmailSubscriptionRequest CreateUpdateRequest(string subject, bool isActive)
        {
            using var filterDoc = JsonDocument.Parse("""{"profitCenters":["PC-2"],"chargeType":"P"}""");

            return new UpdateEmailSubscriptionRequest
            {
                Subject = subject,
                FilterConfig = filterDoc.RootElement.Clone(),
                Schedule = new ScheduleConfig
                {
                    Type = "weekly",
                    DaysOfWeek = new[] { 1 },
                    Hour = 9,
                    Minute = 30,
                },
                TimeZoneId = "Etc/UTC",
                RollingWindowDays = 7,
                IsActive = isActive,
            };
        }

        private static string GetChargeType(EmailSubscriptionViewModel subscription)
        {
            return subscription.FilterConfig.TryGetProperty("chargeType", out var chargeType)
                ? chargeType.GetString() ?? "R"
                : "R";
        }
    }
}
