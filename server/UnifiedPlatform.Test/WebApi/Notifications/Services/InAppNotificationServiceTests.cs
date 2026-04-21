using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.Notifications.Services;
using UnifiedPlatform.WebApi.Modules.Notifications.ViewModels;
using HubNotificationService = UnifiedPlatform.WebApi.Services.INotificationService;
using HubNotificationType = UnifiedPlatform.WebApi.Services.NotificationType;

namespace UnifiedPlatform.Test.WebApi.Notifications.Services;

[TestClass]
public class InAppNotificationServiceTests
{
    private UnifiedPlatformDataContext _dbContext = null!;
    private NotificationService _service = null!;
    private Mock<INotificationQueueService> _mockQueueService = null!;
    private Mock<IConfigurationService> _mockConfigurationService = null!;
    private Mock<IEntraUserService> _mockEntraUserService = null!;
    private Mock<HubNotificationService> _mockHubNotificationService = null!;
    private Mock<ILogger<NotificationService>> _mockLogger = null!;

    [TestInitialize]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new UnifiedPlatformDataContext(options);
        _mockQueueService = new Mock<INotificationQueueService>();
        _mockConfigurationService = new Mock<IConfigurationService>();
        _mockConfigurationService.Setup(c => c.NotificationConfig).Returns(new UnifiedPlatform.Common.Configuration.NotificationConfig
        {
            ClientAppUrl = "https://app.atwell.com",
            SystemSenderEmail = "system@atwell.com",
            InAppSenderIdentifier = "system"
        });
        _mockEntraUserService = new Mock<IEntraUserService>();
        _mockHubNotificationService = new Mock<HubNotificationService>();
        _mockLogger = new Mock<ILogger<NotificationService>>();
        _service = new NotificationService(
            _dbContext,
            _mockQueueService.Object,
            _mockConfigurationService.Object,
            _mockEntraUserService.Object,
            _mockHubNotificationService.Object,
            _mockLogger.Object);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _dbContext.Dispose();
    }

    [TestMethod]
    public async Task GetPendingNotificationsAsync_ReturnsOnlyForCurrentUser()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var user1 = "DOMAIN\\user1";
        var user2 = "DOMAIN\\user2";

        _dbContext.Notifications.Add(CreateNotification(user1, "User1 Notification", now));
        _dbContext.Notifications.Add(CreateNotification(user2, "User2 Notification", now));
        await _dbContext.SaveChangesAsync();

        var result = await _service.GetPendingInAppNotificationsAsync(user1);

        Assert.HasCount(1, result);
        Assert.AreEqual("User1 Notification", result[0].Title);
    }

    [TestMethod]
    public async Task GetPendingNotificationsAsync_MarksAsSent()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var username = "DOMAIN\\testuser";

        _dbContext.Notifications.Add(CreateNotification(username, "Test Notification", now));
        await _dbContext.SaveChangesAsync();

        await _service.GetPendingInAppNotificationsAsync(username);

        var notification = await _dbContext.Notifications.FirstAsync();
        Assert.AreEqual("Sent", notification.Status);
        Assert.IsNotNull(notification.SentTimeUtc);
    }

    [TestMethod]
    public async Task GetPendingNotificationsAsync_DoesNotReturnAlreadySentNotifications()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var username = "DOMAIN\\testuser";

        var notification = CreateNotification(username, "Test Notification", now);
        notification.Status = "Sent";
        notification.SentTimeUtc = now;
        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync();

        var result = await _service.GetPendingInAppNotificationsAsync(username);

        Assert.IsEmpty(result);
    }

    [TestMethod]
    public async Task GetPendingNotificationsAsync_DoesNotReturnFutureScheduledNotifications()
    {
        var futureTime = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeMilliseconds();
        var username = "DOMAIN\\testuser";

        _dbContext.Notifications.Add(CreateNotification(username, "Future Notification", futureTime));
        await _dbContext.SaveChangesAsync();

        var result = await _service.GetPendingInAppNotificationsAsync(username);

        Assert.IsEmpty(result);
    }

    [TestMethod]
    public async Task GetPendingNotificationsAsync_ReturnsCorrectToastType()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var username = "DOMAIN\\testuser";

        var notification = CreateNotification(username, "Warning", now);
        notification.Metadata = JsonSerializer.Serialize(new { toastType = "warning" });
        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync();

        var result = await _service.GetPendingInAppNotificationsAsync(username);

        Assert.HasCount(1, result);
        Assert.AreEqual("warning", result[0].ToastType);
    }

    [TestMethod]
    public async Task MarkAsReadAsync_SetsReadTimeUtc()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var username = "DOMAIN\\testuser";

        var notification = CreateNotification(username, "Test", now);
        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync();

        await _service.MarkAsReadAsync(notification.Id, username);

        var updated = await _dbContext.Notifications.FirstAsync();
        Assert.IsNotNull(updated.ReadTimeUtc);
    }

    [TestMethod]
    public async Task MarkAsReadAsync_DoesNotUpdateOtherUsersNotification()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var user1 = "DOMAIN\\user1";
        var user2 = "DOMAIN\\user2";

        var notification = CreateNotification(user1, "User1 Notification", now);
        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync();

        await _service.MarkAsReadAsync(notification.Id, user2);

        var updated = await _dbContext.Notifications.FirstAsync();
        Assert.IsNull(updated.ReadTimeUtc);
    }

    [TestMethod]
    public async Task GetUserNotificationsBetweenDatesAsync_ReturnsOnlyForUserAndRange()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var start = now - 10000;
        var end = now + 10000;
        var user1 = "DOMAIN\\user1";
        var user2 = "DOMAIN\\user2";

        // In range for user1
        _dbContext.Notifications.Add(CreateNotification(user1, "User1 In Range", now));

        // In range for user2
        _dbContext.Notifications.Add(CreateNotification(user2, "User2 In Range", now));

        await _dbContext.SaveChangesAsync();

        var result1 = await _service.GetUserNotificationsBetweenDatesAsync(user1, start, end);
        Assert.HasCount(1, result1);
        Assert.AreEqual("User1 In Range", result1[0].Subject);

        var result2 = await _service.GetUserNotificationsBetweenDatesAsync(user2, start, end);
        Assert.HasCount(1, result2);
    }

    [TestMethod]
    public async Task GetUnreadInAppNotificationCountAsync_ReturnsCorrectCount()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var username = "DOMAIN\\testuser";

        // Unread
        _dbContext.Notifications.Add(CreateNotification(username, "Unread 1", now));
        _dbContext.Notifications.Add(CreateNotification(username, "Unread 2", now));

        // Read
        var readNotification = CreateNotification(username, "Read", now);
        readNotification.ReadTimeUtc = now;
        _dbContext.Notifications.Add(readNotification);

        // Different user
        _dbContext.Notifications.Add(CreateNotification("other", "Other", now));

        await _dbContext.SaveChangesAsync();

        var count = await _service.GetUnreadInAppNotificationCountAsync(username);

        Assert.AreEqual(2, count);
    }

    [TestMethod]
    public async Task CreateNotificationAsync_WhenInAppAndDueNow_SendsHubEvent()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new CreateNotificationRequest
        {
            Title = "InApp Title",
            Body = "InApp Body",
            Recipient = "DOMAIN\\testuser",
            Channel = NotificationType.InApp,
            Type = InAppNotificationType.Warning,
            ScheduledTimeUtc = now
        };

        await _service.CreateNotificationAsync(request);

        _mockQueueService.Verify(x => x.QueueInAppAsync(
            "InApp Title",
            "InApp Body",
            "DOMAIN\\testuser",
            InAppNotificationType.Warning,
            now,
            NotificationPriority.Normal), Times.Once);
        _mockHubNotificationService.Verify(x => x.SendToUserAsync(
            "DOMAIN\\testuser",
            "InApp Title",
            "InApp Body",
            HubNotificationType.Warning), Times.Once);
    }

    [TestMethod]
    public async Task CreateNotificationAsync_WhenInAppAndScheduledInFuture_DoesNotSendHubEvent()
    {
        var future = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeMilliseconds();
        var request = new CreateNotificationRequest
        {
            Title = "Future InApp",
            Body = "Future Body",
            Recipient = "DOMAIN\\testuser",
            Channel = NotificationType.InApp,
            Type = InAppNotificationType.Info,
            ScheduledTimeUtc = future
        };

        await _service.CreateNotificationAsync(request);

        _mockQueueService.Verify(x => x.QueueInAppAsync(
            "Future InApp",
            "Future Body",
            "DOMAIN\\testuser",
            InAppNotificationType.Info,
            future,
            NotificationPriority.Normal), Times.Once);
        _mockHubNotificationService.Verify(x => x.SendToUserAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<HubNotificationType>()), Times.Never);
    }

    private static Notification CreateNotification(string recipientUsername, string title, long scheduledTime)
    {
        return new Notification
        {
            Type = NotificationType.InApp,
            SenderIdentifier = "system",
            Subject = title,
            Body = "Test body",
            Recipient = recipientUsername,
            Metadata = JsonSerializer.Serialize(new { toastType = "info" }),
            ScheduledSendTimeUtc = scheduledTime,
            Priority = 0,
            Status = "Pending",
            RetryCount = 0,
            CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CreatedBy = "test",
            ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ModifiedBy = "test",
            IsDeleted = false
        };
    }
}
