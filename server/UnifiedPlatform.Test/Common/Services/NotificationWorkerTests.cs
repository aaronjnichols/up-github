using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Service.Workers;

namespace UnifiedPlatform.Test.Common.Services;

[TestClass]
public class NotificationWorkerTests
{
    [TestMethod]
    public async Task FetchAndLockBatchAsync_ClaimsEligibleNotificationOnce()
    {
        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var notification = CreateNotification(
            status: "Pending",
            type: NotificationType.Email,
            scheduledSendTimeUtc: now - 1_000);
        seedContext.Notifications.Add(notification);
        await seedContext.SaveChangesAsync();
        var worker = CreateWorker();

        await using var claimContext = CreateDbContext(databaseName);
        var firstClaim = await InvokeFetchAndLockBatchAsync(worker, claimContext);
        await using var secondClaimContext = CreateDbContext(databaseName);
        var secondClaim = await InvokeFetchAndLockBatchAsync(worker, secondClaimContext);

        Assert.AreEqual(1, firstClaim.Count);
        Assert.AreEqual(notification.Id, firstClaim[0].Id);
        Assert.AreEqual("Processing", firstClaim[0].Status);
        Assert.IsTrue(firstClaim[0].LockedUntilUtc.HasValue);
        Assert.IsFalse(string.IsNullOrWhiteSpace(firstClaim[0].LockedBy));
        Assert.AreNotEqual("seed", firstClaim[0].ModifiedBy);
        Assert.IsTrue(firstClaim[0].ModifiedUtc >= now);
        Assert.AreEqual(0, secondClaim.Count);
    }

    [TestMethod]
    public async Task FetchAndLockBatchAsync_SkipsIneligibleNotifications()
    {
        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var eligible = CreateNotification(
            status: "Failed",
            type: NotificationType.Email,
            scheduledSendTimeUtc: now - 1_000,
            nextRetryTimeUtc: now - 500);
        var inApp = CreateNotification(
            status: "Pending",
            type: NotificationType.InApp,
            scheduledSendTimeUtc: now - 1_000);
        var future = CreateNotification(
            status: "Pending",
            type: NotificationType.Email,
            scheduledSendTimeUtc: now + 60_000);
        var locked = CreateNotification(
            status: "Pending",
            type: NotificationType.Email,
            scheduledSendTimeUtc: now - 1_000,
            lockedUntilUtc: now + 60_000);
        var nextRetryFuture = CreateNotification(
            status: "Failed",
            type: NotificationType.Email,
            scheduledSendTimeUtc: now - 1_000,
            nextRetryTimeUtc: now + 60_000);
        var abandoned = CreateNotification(
            status: "Abandoned",
            type: NotificationType.Email,
            scheduledSendTimeUtc: now - 1_000);
        seedContext.Notifications.AddRange(eligible, inApp, future, locked, nextRetryFuture, abandoned);
        await seedContext.SaveChangesAsync();
        var worker = CreateWorker();

        await using var claimContext = CreateDbContext(databaseName);
        var claimed = await InvokeFetchAndLockBatchAsync(worker, claimContext);

        Assert.AreEqual(1, claimed.Count);
        Assert.AreEqual(eligible.Id, claimed[0].Id);
    }

    [TestMethod]
    public async Task FetchAndLockBatchAsync_DoesNotReclaimStaleProcessingRows()
    {
        var databaseName = CreateDatabaseName();
        await using var seedContext = CreateDbContext(databaseName);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var staleProcessing = CreateNotification(
            status: "Processing",
            type: NotificationType.Email,
            scheduledSendTimeUtc: now - 1_000,
            lockedUntilUtc: now - 1_000);
        var eligible = CreateNotification(
            status: "Pending",
            type: NotificationType.Email,
            scheduledSendTimeUtc: now - 1_000);
        seedContext.Notifications.AddRange(staleProcessing, eligible);
        await seedContext.SaveChangesAsync();
        var worker = CreateWorker();

        await using var claimContext = CreateDbContext(databaseName);
        var claimed = await InvokeFetchAndLockBatchAsync(worker, claimContext);

        Assert.AreEqual(1, claimed.Count);
        Assert.AreEqual(eligible.Id, claimed[0].Id);
        Assert.AreNotEqual(staleProcessing.Id, claimed[0].Id);
    }

    private static string CreateDatabaseName()
    {
        return $"{nameof(NotificationWorkerTests)}_{Guid.NewGuid():N}";
    }

    private static UnifiedPlatformDataContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        return new UnifiedPlatformDataContext(options);
    }

    private static NotificationWorker CreateWorker()
    {
        return new NotificationWorker(
            Mock.Of<IServiceScopeFactory>(),
            Mock.Of<ILogger<NotificationWorker>>());
    }

    private static Notification CreateNotification(
        string status,
        string type,
        long scheduledSendTimeUtc,
        long? nextRetryTimeUtc = null,
        long? lockedUntilUtc = null)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new Notification
        {
            Type = type,
            SenderIdentifier = "portal@atwell.com",
            Recipient = "[\"portal@atwell.com\"]",
            Subject = "subject",
            Body = "body",
            IsHtml = false,
            Priority = 0,
            ScheduledSendTimeUtc = scheduledSendTimeUtc,
            Status = status,
            RetryCount = 0,
            NextRetryTimeUtc = nextRetryTimeUtc,
            LockedUntilUtc = lockedUntilUtc,
            CreatedUtc = now,
            CreatedBy = "test",
            ModifiedUtc = now - 10_000,
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }

    private static async Task<List<Notification>> InvokeFetchAndLockBatchAsync(
        NotificationWorker worker,
        UnifiedPlatformDataContext dataContext)
    {
        var method = typeof(NotificationWorker).GetMethod(
            "FetchAndLockBatchAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method);
        var invocation = method.Invoke(worker, [dataContext, CancellationToken.None]);
        Assert.IsNotNull(invocation);
        return await (Task<List<Notification>>)invocation;
    }
}
