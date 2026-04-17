using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Service.Workers;

namespace UnifiedPlatform.Test.Common.Services;

[TestClass]
public class ScheduledEmailWorkerTests
{
    [TestMethod]
    public async Task ClaimDueSubscriptionIdsAsync_ClaimsSubscriptionOnce()
    {
        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        await SeedSubscriptionAsync(seedContext, CreateSubscription());
        var worker = CreateWorker(databaseName);

        var firstClaim = await InvokeClaimAsync(worker);
        var secondClaim = await InvokeClaimAsync(worker);

        Assert.AreEqual(1, firstClaim.Count);
        Assert.AreEqual(0, secondClaim.Count);
    }

    [TestMethod]
    public async Task ProcessDueSubscriptionsAsync_QueuesEmailUsingGeneratedSubject()
    {
        var queueMock = new Mock<INotificationQueueService>();
        queueMock
            .Setup(x => x.QueueEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<List<string>>(),
                It.IsAny<bool>(),
                It.IsAny<long?>(),
                It.IsAny<NotificationPriority>(),
                It.IsAny<List<int>?>()))
            .ReturnsAsync(123);

        var generatorMock = new Mock<ISubscriptionReportGenerator>();
        generatorMock.SetupGet(x => x.ModuleCode).Returns("NewProjects");
        generatorMock
            .Setup(x => x.GenerateReportAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<long>()))
            .ReturnsAsync(new SubscriptionReportResult
            {
                Subject = "Generated Subject",
                HtmlBody = "<p>Generated Body</p>",
                MatchingRecordCount = 1,
            });

        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        await SeedSubscriptionAsync(seedContext, CreateSubscription(subject: "Stored Subject"));
        var worker = CreateWorker(databaseName, queueMock.Object, generatorMock.Object);

        await InvokeProcessAsync(worker);

        var expectedRecipients = new[] { "test.user@atwell.com" };

        queueMock.Verify(
            x => x.QueueEmailAsync(
                "portal@atwell.com",
                "Generated Subject",
                "<p>Generated Body</p>",
                It.Is<List<string>>(recipients => recipients.SequenceEqual(expectedRecipients)),
                true,
                null,
                NotificationPriority.Normal,
                null),
            Times.Once);
    }

    [TestMethod]
    public async Task ProcessDueSubscriptionsAsync_OnSuccessfulSend_SetsNextExecutionUtc()
    {
        var queueMock = new Mock<INotificationQueueService>();
        queueMock
            .Setup(x => x.QueueEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<List<string>>(),
                It.IsAny<bool>(),
                It.IsAny<long?>(),
                It.IsAny<NotificationPriority>(),
                It.IsAny<List<int>?>()))
            .ReturnsAsync(123);

        var generatorMock = new Mock<ISubscriptionReportGenerator>();
        generatorMock.SetupGet(x => x.ModuleCode).Returns("NewProjects");
        generatorMock
            .Setup(x => x.GenerateReportAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<long>()))
            .ReturnsAsync(new SubscriptionReportResult
            {
                Subject = "Generated Subject",
                HtmlBody = "<p>Generated Body</p>",
                MatchingRecordCount = 1,
            });

        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        await SeedSubscriptionAsync(
            seedContext,
            CreateSubscription(scheduleConfigJson: """{"type":"weekly","daysOfWeek":[1],"hour":9,"minute":30}"""));
        var worker = CreateWorker(databaseName, queueMock.Object, generatorMock.Object);
        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await InvokeProcessAsync(worker);

        await using var assertContext = CreateDbContext(databaseName);
        var subscription = await assertContext.EmailSubscriptions.SingleAsync();

        Assert.AreEqual(0, subscription.ConsecutiveFailures);
        Assert.IsNull(subscription.LastErrorMessage);
        Assert.IsNotNull(subscription.LastExecutionUtc);
        Assert.IsNotNull(subscription.NextExecutionUtc);
        Assert.IsTrue(subscription.NextExecutionUtc > before);
    }

    [TestMethod]
    public async Task ProcessDueSubscriptionsAsync_WhenQueueingFails_SchedulesRetryInsteadOfNextRegularRun()
    {
        var queueMock = new Mock<INotificationQueueService>();
        queueMock
            .Setup(x => x.QueueEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<List<string>>(),
                It.IsAny<bool>(),
                It.IsAny<long?>(),
                It.IsAny<NotificationPriority>(),
                It.IsAny<List<int>?>()))
            .ThrowsAsync(new InvalidOperationException("Queue failed"));

        var generatorMock = new Mock<ISubscriptionReportGenerator>();
        generatorMock.SetupGet(x => x.ModuleCode).Returns("NewProjects");
        generatorMock
            .Setup(x => x.GenerateReportAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<long>()))
            .ReturnsAsync(new SubscriptionReportResult
            {
                Subject = "Generated Subject",
                HtmlBody = "<p>Generated Body</p>",
                MatchingRecordCount = 1,
            });

        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        await SeedSubscriptionAsync(
            seedContext,
            CreateSubscription(scheduleConfigJson: """{"type":"weekly","daysOfWeek":[1],"hour":9,"minute":30}"""));
        var worker = CreateWorker(databaseName, queueMock.Object, generatorMock.Object);
        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await InvokeProcessAsync(worker);

        await using var assertContext = CreateDbContext(databaseName);
        var subscription = await assertContext.EmailSubscriptions.SingleAsync();

        Assert.AreEqual(1, subscription.ConsecutiveFailures);
        Assert.AreEqual("Queue failed", subscription.LastErrorMessage);
        Assert.IsTrue(subscription.IsActive);
        Assert.IsNotNull(subscription.NextExecutionUtc);
        Assert.IsTrue(subscription.NextExecutionUtc > before);
        Assert.IsTrue(subscription.NextExecutionUtc < before + (long)TimeSpan.FromHours(2).TotalMilliseconds);
    }

    [TestMethod]
    public async Task ProcessDueSubscriptionsAsync_WhenStoredScheduleIsInvalid_DisablesSubscriptionWithoutRetryingEmail()
    {
        var queueMock = new Mock<INotificationQueueService>();
        queueMock
            .Setup(x => x.QueueEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<List<string>>(),
                It.IsAny<bool>(),
                It.IsAny<long?>(),
                It.IsAny<NotificationPriority>(),
                It.IsAny<List<int>?>()))
            .ReturnsAsync(123);

        var generatorMock = new Mock<ISubscriptionReportGenerator>();
        generatorMock.SetupGet(x => x.ModuleCode).Returns("NewProjects");
        generatorMock
            .Setup(x => x.GenerateReportAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<long>()))
            .ReturnsAsync(new SubscriptionReportResult
            {
                Subject = "Generated Subject",
                HtmlBody = "<p>Generated Body</p>",
                MatchingRecordCount = 1,
            });

        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        await SeedSubscriptionAsync(
            seedContext,
            CreateSubscription(scheduleConfigJson: """{"type":"weekly","hour":9,"minute":30}"""));
        var worker = CreateWorker(databaseName, queueMock.Object, generatorMock.Object);

        await InvokeProcessAsync(worker);
        await InvokeProcessAsync(worker);

        await using var assertContext = CreateDbContext(databaseName);
        var subscription = await assertContext.EmailSubscriptions.SingleAsync();

        Assert.AreEqual(1, subscription.ConsecutiveFailures);
        Assert.AreEqual("Unable to calculate next execution time for the stored schedule and timezone.", subscription.LastErrorMessage);
        Assert.IsFalse(subscription.IsActive);
        Assert.IsNull(subscription.NextExecutionUtc);
        Assert.IsNotNull(subscription.LastExecutionUtc);
        queueMock.Verify(
            x => x.QueueEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<List<string>>(),
                It.IsAny<bool>(),
                It.IsAny<long?>(),
                It.IsAny<NotificationPriority>(),
                It.IsAny<List<int>?>()),
            Times.Once);
    }

    [TestMethod]
    public async Task ProcessDueSubscriptionsAsync_WhenGeneratorMissing_RecordsFailureAndRetry()
    {
        var queueMock = new Mock<INotificationQueueService>();
        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        await SeedSubscriptionAsync(seedContext, CreateSubscription());
        var worker = CreateWorker(databaseName, queueMock.Object);
        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await InvokeProcessAsync(worker);

        await using var assertContext = CreateDbContext(databaseName);
        var subscription = await assertContext.EmailSubscriptions.SingleAsync();

        Assert.AreEqual(1, subscription.ConsecutiveFailures);
        StringAssert.Contains(subscription.LastErrorMessage, "No subscription report generator registered");
        Assert.IsTrue(subscription.IsActive);
        Assert.IsNotNull(subscription.NextExecutionUtc);
        Assert.IsTrue(subscription.NextExecutionUtc > before);
        Assert.IsTrue(subscription.NextExecutionUtc < before + (long)TimeSpan.FromHours(2).TotalMilliseconds);
        queueMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task ProcessDueSubscriptionsAsync_WhenReportGenerationThrows_RecordsFailureAndRetry()
    {
        var queueMock = new Mock<INotificationQueueService>();
        var generatorMock = new Mock<ISubscriptionReportGenerator>();
        generatorMock.SetupGet(x => x.ModuleCode).Returns("NewProjects");
        generatorMock
            .Setup(x => x.GenerateReportAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<long>()))
            .ThrowsAsync(new InvalidOperationException("Vision unavailable"));

        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        await SeedSubscriptionAsync(seedContext, CreateSubscription());
        var worker = CreateWorker(databaseName, queueMock.Object, generatorMock.Object);
        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        await InvokeProcessAsync(worker);

        await using var assertContext = CreateDbContext(databaseName);
        var subscription = await assertContext.EmailSubscriptions.SingleAsync();

        Assert.AreEqual(1, subscription.ConsecutiveFailures);
        Assert.AreEqual("Vision unavailable", subscription.LastErrorMessage);
        Assert.IsTrue(subscription.IsActive);
        Assert.IsNotNull(subscription.NextExecutionUtc);
        Assert.IsTrue(subscription.NextExecutionUtc > before);
        Assert.IsTrue(subscription.NextExecutionUtc < before + (long)TimeSpan.FromHours(2).TotalMilliseconds);
        queueMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task ProcessDueSubscriptionsAsync_RenewsClaimWhileReportIsRunning()
    {
        var generatorStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseGenerator = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var generatorMock = new Mock<ISubscriptionReportGenerator>();
        generatorMock.SetupGet(x => x.ModuleCode).Returns("NewProjects");
        generatorMock
            .Setup(x => x.GenerateReportAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<long>()))
            .Returns(async () =>
            {
                generatorStarted.TrySetResult();
                await releaseGenerator.Task;
                return new SubscriptionReportResult
                {
                    Subject = "Generated Subject",
                    HtmlBody = "<p>Generated Body</p>",
                    MatchingRecordCount = 0,
                };
            });

        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        await SeedSubscriptionAsync(seedContext, CreateSubscription());
        var worker = CreateWorker(
            databaseName,
            generator: generatorMock.Object,
            claimWindow: TimeSpan.FromMilliseconds(500),
            claimRenewalInterval: TimeSpan.FromMilliseconds(100));

        var processTask = InvokeProcessAsync(worker);
        await generatorStarted.Task;
        await Task.Delay(900);

        await using var interimContext = CreateDbContext(databaseName);
        var claimedSubscription = await interimContext.EmailSubscriptions.SingleAsync();
        releaseGenerator.TrySetResult();
        await processTask;

        Assert.IsNotNull(claimedSubscription.NextExecutionUtc);
        Assert.IsTrue(claimedSubscription.NextExecutionUtc > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    private static string CreateDatabaseName()
    {
        return $"{nameof(ScheduledEmailWorkerTests)}_{Guid.NewGuid():N}";
    }

    private static UnifiedPlatformDataContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new UnifiedPlatformDataContext(options);
    }

    private static ScheduledEmailWorker CreateWorker(
        string databaseName,
        INotificationQueueService? notificationQueueService = null,
        ISubscriptionReportGenerator? generator = null,
        TimeSpan? claimWindow = null,
        TimeSpan? claimRenewalInterval = null,
        TimeSpan? pollInterval = null)
    {
        var configService = new Mock<IConfigurationService>();
        configService.SetupGet(x => x.NotificationConfig).Returns(new NotificationConfig
        {
            SystemSenderEmail = "portal@atwell.com",
            InAppSenderIdentifier = "system",
            ClientAppUrl = "https://portal.atwell.com",
        });

        var services = new ServiceCollection();
        services.AddDbContext<UnifiedPlatformDataContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddScoped(_ => configService.Object);
        services.AddScoped(_ => notificationQueueService ?? Mock.Of<INotificationQueueService>());
        if (generator != null)
        {
            services.AddScoped(_ => generator);
        }

        var serviceProvider = services.BuildServiceProvider();
        var scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();

        return new ScheduledEmailWorker(
            scopeFactory,
            Mock.Of<ILogger<ScheduledEmailWorker>>(),
            claimWindow ?? TimeSpan.FromMinutes(5),
            claimRenewalInterval,
            pollInterval ?? TimeSpan.FromMinutes(1));
    }

    private static async Task SeedSubscriptionAsync(UnifiedPlatformDataContext dbContext, EmailSubscription subscription)
    {
        dbContext.EmailSubscriptions.Add(subscription);
        await dbContext.SaveChangesAsync();
    }

    private static EmailSubscription CreateSubscription(
        string subject = "Stored Subject",
        string scheduleConfigJson = """{"type":"daily","hour":8,"minute":0}""")
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new EmailSubscription
        {
            ModuleCode = "NewProjects",
            SubscriberUsername = "AHI\\test.user",
            SubscriberEmail = "test.user@atwell.com",
            SubscriberDisplayName = "Test User",
            Subject = subject,
            FilterConfigJson = """{"chargeType":"R"}""",
            ScheduleConfigJson = scheduleConfigJson,
            TimeZoneId = "Etc/UTC",
            RollingWindowDays = 1,
            IsActive = true,
            NextExecutionUtc = now - 1000,
            CreatedUtc = now,
            CreatedBy = "test",
            ModifiedUtc = now,
            ModifiedBy = "test",
            IsDeleted = false,
            ConsecutiveFailures = 0,
        };
    }

    private static async Task<List<int>> InvokeClaimAsync(ScheduledEmailWorker worker)
    {
        var method = typeof(ScheduledEmailWorker).GetMethod(
            "ClaimDueSubscriptionIdsAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method);

        var task = method.Invoke(worker, [CancellationToken.None]) as Task<List<int>>;
        Assert.IsNotNull(task);

        return await task;
    }

    private static async Task InvokeProcessAsync(ScheduledEmailWorker worker)
    {
        var method = typeof(ScheduledEmailWorker).GetMethod(
            "ProcessDueSubscriptionsAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method);

        var task = method.Invoke(worker, [CancellationToken.None]) as Task;
        Assert.IsNotNull(task);

        await task;
    }
}
