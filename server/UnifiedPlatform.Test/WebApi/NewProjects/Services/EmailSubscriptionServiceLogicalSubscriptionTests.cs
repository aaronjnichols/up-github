using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Models.NewProjects;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.NewProjects.Services;
using UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels;

namespace UnifiedPlatform.Test.WebApi.NewProjects.Services
{
    [TestClass]
    public class EmailSubscriptionServiceLogicalSubscriptionTests
    {
        private const string Username = "AHI\\test.user";

        [TestMethod]
        public async Task CreateAsync_CreatesSingleSubscriptionForRequestedChargeType()
        {
            await using var dbContext = CreateDbContext(nameof(CreateAsync_CreatesSingleSubscriptionForRequestedChargeType));
            var service = CreateService(dbContext);

            var created = await service.CreateAsync(CreateRequest("R"), Username);

            var rows = await dbContext.EmailSubscriptions
                .Where(x => x.SubscriberUsername == Username && x.ModuleCode == "NewProjects" && !x.IsDeleted)
                .ToListAsync();

            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("R", GetChargeType(rows.Single()));
            Assert.AreEqual("New Signed Projects", rows.Single().Subject);
            Assert.AreEqual(created.Id, rows.Single().Id);
        }

        [TestMethod]
        public async Task CreateAsync_CreatesProposalSubscriptionWhenRequested()
        {
            await using var dbContext = CreateDbContext(nameof(CreateAsync_CreatesProposalSubscriptionWhenRequested));
            var service = CreateService(dbContext);

            var created = await service.CreateAsync(CreateRequest("P"), Username);

            var rows = await dbContext.EmailSubscriptions
                .Where(x => x.SubscriberUsername == Username && x.ModuleCode == "NewProjects" && !x.IsDeleted)
                .ToListAsync();

            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("P", GetChargeType(rows.Single()));
            Assert.AreEqual("New Proposals", rows.Single().Subject);
            Assert.AreEqual(created.Id, rows.Single().Id);
        }

        [TestMethod]
        public async Task UpdateAsync_UpdatesOnlyTheTargetSubscription()
        {
            await using var dbContext = CreateDbContext(nameof(UpdateAsync_UpdatesOnlyTheTargetSubscription));
            var service = CreateService(dbContext);

            var projectSubscription = await service.CreateAsync(CreateRequest("R"), Username);
            var proposalSubscription = await service.CreateAsync(CreateRequest("P"), Username);
            var updateRequest = CreateUpdateRequest("Updated Subject", isActive: false, rollingWindowDays: 7);

            await service.UpdateAsync(projectSubscription.Id, updateRequest, Username);

            var rows = await dbContext.EmailSubscriptions
                .Where(x => x.SubscriberUsername == Username && x.ModuleCode == "NewProjects" && !x.IsDeleted)
                .OrderBy(x => x.Id)
                .ToListAsync();

            Assert.AreEqual(2, rows.Count);
            Assert.IsFalse(rows.Single(x => x.Id == projectSubscription.Id).IsActive);
            Assert.IsTrue(rows.Single(x => x.Id == proposalSubscription.Id).IsActive);
            Assert.AreEqual(7, rows.Single(x => x.Id == projectSubscription.Id).RollingWindowDays);
            Assert.AreEqual(1, rows.Single(x => x.Id == proposalSubscription.Id).RollingWindowDays);
            Assert.AreEqual("R", GetChargeType(rows.Single(x => x.Id == projectSubscription.Id)));
            Assert.AreEqual("P", GetChargeType(rows.Single(x => x.Id == proposalSubscription.Id)));
        }

        [TestMethod]
        public async Task ToggleActiveAsync_TogglesOnlyTheTargetSubscription()
        {
            await using var dbContext = CreateDbContext(nameof(ToggleActiveAsync_TogglesOnlyTheTargetSubscription));
            var service = CreateService(dbContext);

            var projectSubscription = await service.CreateAsync(CreateRequest("R"), Username);
            await service.CreateAsync(CreateRequest("P"), Username);

            await service.ToggleActiveAsync(projectSubscription.Id, Username);

            var rows = await dbContext.EmailSubscriptions
                .Where(x => x.SubscriberUsername == Username && x.ModuleCode == "NewProjects" && !x.IsDeleted)
                .OrderBy(x => x.Id)
                .ToListAsync();

            Assert.IsFalse(rows.Single(x => x.Id == projectSubscription.Id).IsActive);
            Assert.IsTrue(rows.Single(x => x.Id != projectSubscription.Id).IsActive);
        }

        [TestMethod]
        public async Task ToggleActiveAsync_WhenReactivationScheduleIsInvalid_ThrowsAndLeavesSubscriptionInactive()
        {
            await using var dbContext = CreateDbContext(nameof(ToggleActiveAsync_WhenReactivationScheduleIsInvalid_ThrowsAndLeavesSubscriptionInactive));
            var service = CreateService(dbContext);

            var subscription = await service.CreateAsync(CreateRequest("R"), Username);
            await service.ToggleActiveAsync(subscription.Id, Username);

            var stored = await dbContext.EmailSubscriptions.SingleAsync(x => x.Id == subscription.Id);
            stored.ScheduleConfigJson = """{"type":"weekly","hour":8,"minute":0}""";
            stored.NextExecutionUtc = null;
            await dbContext.SaveChangesAsync();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.ToggleActiveAsync(subscription.Id, Username));

            dbContext.ChangeTracker.Clear();

            var reloaded = await dbContext.EmailSubscriptions.SingleAsync(x => x.Id == subscription.Id);
            Assert.IsFalse(reloaded.IsActive);
            Assert.IsNull(reloaded.NextExecutionUtc);
        }

        [TestMethod]
        public async Task DeleteAsync_DeletesOnlyTheTargetSubscription()
        {
            await using var dbContext = CreateDbContext(nameof(DeleteAsync_DeletesOnlyTheTargetSubscription));
            var service = CreateService(dbContext);

            var projectSubscription = await service.CreateAsync(CreateRequest("R"), Username);
            var proposalSubscription = await service.CreateAsync(CreateRequest("P"), Username);

            await service.DeleteAsync(projectSubscription.Id, Username);

            var rows = await dbContext.EmailSubscriptions
                .Where(x => x.SubscriberUsername == Username && x.ModuleCode == "NewProjects")
                .OrderBy(x => x.Id)
                .ToListAsync();

            Assert.AreEqual(2, rows.Count);
            Assert.IsTrue(rows.Single(x => x.Id == projectSubscription.Id).IsDeleted);
            Assert.IsFalse(rows.Single(x => x.Id == proposalSubscription.Id).IsDeleted);
        }

        private static UnifiedPlatformDataContext CreateDbContext(string testName)
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase($"{nameof(EmailSubscriptionServiceLogicalSubscriptionTests)}_{testName}_{Guid.NewGuid():N}")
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

        private static CreateEmailSubscriptionRequest CreateRequest(
            string chargeType,
            string subject = "Weekly New Projects",
            int rollingWindowDays = 1)
        {
            var filterJson = $$"""{"profitCenters":["PC-1"],"chargeType":"{{chargeType}}"}""";
            using var filterDoc = JsonDocument.Parse(filterJson);

            return new CreateEmailSubscriptionRequest
            {
                Subject = subject,
                FilterConfig = filterDoc.RootElement.Clone(),
                Schedule = new ScheduleConfig
                {
                    Type = "daily",
                    Hour = 8,
                    Minute = 0,
                },
                TimeZoneId = "Etc/UTC",
                RollingWindowDays = rollingWindowDays,
            };
        }

        private static UpdateEmailSubscriptionRequest CreateUpdateRequest(
            string subject,
            bool isActive,
            int rollingWindowDays)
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
                RollingWindowDays = rollingWindowDays,
                IsActive = isActive,
            };
        }

        private static string GetChargeType(EmailSubscription subscription)
        {
            var config = JsonSerializer.Deserialize<NewProjectsFilterConfig>(subscription.FilterConfigJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            });
            return config?.ChargeType ?? "R";
        }
    }
}
