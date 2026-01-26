using Microsoft.Extensions.Caching.Memory;
using Microsoft.Graph.Models;
using Moq;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test;

[TestClass]
public class EmailServiceTests
{
    private Mock<IConfigurationService> _configurationServiceMock = null!;
    private Mock<IGraphServiceClientWrapper> _graphClientWrapperMock = null!;
    private Mock<IFileService> _fileServiceMock = null!;
    private MemoryCache _memoryCache = null!;

    [TestInitialize]
    public void Setup()
    {
        _configurationServiceMock = new Mock<IConfigurationService>();
        _graphClientWrapperMock = new Mock<IGraphServiceClientWrapper>();
        _fileServiceMock = new Mock<IFileService>();
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
    }

    [TestMethod]
    public async Task SendEmailAsync_WithNullUsername_ThrowsException()
    {
        var emailService = GetEmailService();
        var message = new Message { Subject = "Test" };
        var recipients = new List<string> { "recipient@example.com" };

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await emailService.SendEmailAsync(null!, message, recipients);
        });
    }

    [TestMethod]
    public async Task SendEmailAsync_WithNullRecipients_ThrowsException()
    {
        var emailService = GetEmailService();
        var message = new Message { Subject = "Test" };

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await emailService.SendEmailAsync("testuser", message, null!);
        });
    }

    [TestMethod]
    public async Task SendEmailAsync_WithEmptyRecipients_ThrowsException()
    {
        var emailService = GetEmailService();
        var message = new Message { Subject = "Test" };

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await emailService.SendEmailAsync("testuser", message, new List<string>());
        });
    }

    [TestMethod]
    public async Task SendEmailAsync_WithValidParameters_CompletesSuccessfully()
    {
        var emailService = GetEmailService();
        var username = "testuser";
        var userId = "user-123";
        var message = new Message
        {
            Subject = "Test Email",
            Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = "<p>Test content</p>"
            }
        };
        var recipients = new List<string> { "recipient@example.com" };

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        _graphClientWrapperMock
            .Setup(x => x.SendEmailAsync(userId, It.IsAny<Message>()))
            .Returns(Task.CompletedTask);

        await emailService.SendEmailAsync(username, message, recipients);

        _graphClientWrapperMock.Verify(x => x.SendEmailAsync(userId, It.IsAny<Message>()), Times.Once);
    }

    [TestMethod]
    public async Task SendEmailAsync_WithMultipleRecipients_CompletesSuccessfully()
    {
        var emailService = GetEmailService();
        var username = "testuser";
        var userId = "user-123";
        var message = new Message { Subject = "Test Email" };
        var recipients = new List<string>
        {
            "recipient1@example.com",
            "recipient2@example.com",
            "recipient3@example.com"
        };

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        _graphClientWrapperMock
            .Setup(x => x.SendEmailAsync(userId, It.IsAny<Message>()))
            .Returns(Task.CompletedTask);

        await emailService.SendEmailAsync(username, message, recipients);

        _graphClientWrapperMock.Verify(x => x.SendEmailAsync(userId, It.IsAny<Message>()), Times.Once);
    }

    private IEmailService GetEmailService()
    {
        return new GraphService(_configurationServiceMock.Object, _memoryCache, _fileServiceMock.Object, _graphClientWrapperMock.Object);
    }
}
