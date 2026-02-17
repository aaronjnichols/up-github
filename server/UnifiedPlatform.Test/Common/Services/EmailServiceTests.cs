using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test
{
    [TestClass]
    public class EmailServiceTests
    {
        private Mock<IUserService> _userServiceMock = null!;
        private Mock<IGraphServiceClientWrapper> _graphClientWrapperMock = null!;
        private Mock<IFileService> _fileServiceMock = null!;
        private Mock<ILogger<GraphEmailService>> _loggerMock = null!;

        [TestInitialize]
        public void Setup()
        {
            _userServiceMock = new Mock<IUserService>();
            _graphClientWrapperMock = new Mock<IGraphServiceClientWrapper>();
            _fileServiceMock = new Mock<IFileService>();
            _loggerMock = new Mock<ILogger<GraphEmailService>>();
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

            _userServiceMock
                .Setup(x => x.GetUserIdAsync(username))
                .ReturnsAsync(userId);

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

            _userServiceMock
                .Setup(x => x.GetUserIdAsync(username))
                .ReturnsAsync(userId);

            _graphClientWrapperMock
                .Setup(x => x.SendEmailAsync(userId, It.IsAny<Message>()))
                .Returns(Task.CompletedTask);

            await emailService.SendEmailAsync(username, message, recipients);

            _graphClientWrapperMock.Verify(x => x.SendEmailAsync(userId, It.IsAny<Message>()), Times.Once);
        }

        [TestMethod]
        public async Task SendEmailAsync_WithUserNotFound_ThrowsInvalidOperationException()
        {
            var emailService = GetEmailService();
            var username = "nonexistentuser";
            var message = new Message { Subject = "Test" };
            var recipients = new List<string> { "recipient@example.com" };

            _userServiceMock
                .Setup(x => x.GetUserIdAsync(username))
                .ReturnsAsync((string?)null);

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () =>
            {
                await emailService.SendEmailAsync(username, message, recipients);
            });
        }

        [TestMethod]
        public async Task SendEmailAsync_WhenGraphClientFails_ThrowsAndLogsError()
        {
            var emailService = GetEmailService();
            var username = "testuser";
            var userId = "user-123";
            var message = new Message { Subject = "Test" };
            var recipients = new List<string> { "recipient@example.com" };
            var exception = new Exception("Graph API failure");

            _userServiceMock
                .Setup(x => x.GetUserIdAsync(username))
                .ReturnsAsync(userId);

            _graphClientWrapperMock
                .Setup(x => x.SendEmailAsync(userId, It.IsAny<Message>()))
                .ThrowsAsync(exception);

            var caughtException = await Assert.ThrowsAsync<Exception>(async () =>
            {
                await emailService.SendEmailAsync(username, message, recipients);
            });

            Assert.AreEqual(exception.Message, caughtException.Message);

            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => true),
                    exception,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [TestMethod]
        public async Task SendEmailAsync_Overload2_WithValidParameters_CompletesSuccessfully()
        {
            var emailService = GetEmailService();
            var sender = "testuser";
            var userId = "user-123";
            var subject = "Test Subject";
            var body = "Test Body";
            var recipients = new List<string> { "recipient@example.com" };

            _userServiceMock
                .Setup(x => x.GetUserIdAsync(sender))
                .ReturnsAsync(userId);

            _graphClientWrapperMock
                .Setup(x => x.SendEmailAsync(userId, It.IsAny<Message>()))
                .Returns(Task.CompletedTask);

            await emailService.SendEmailAsync(sender, subject, body, recipients, isHtml: true);

            _graphClientWrapperMock.Verify(x => x.SendEmailAsync(userId, It.Is<Message>(m =>
                m.Subject == subject &&
                m.Body!.Content == body &&
                m.Body.ContentType == BodyType.Html)), Times.Once);
        }

        [TestMethod]
        public async Task SendEmailAsync_Overload2_WithTextBody_SetsCorrectContentType()
        {
            var emailService = GetEmailService();
            var sender = "testuser";
            var userId = "user-123";
            var recipients = new List<string> { "recipient@example.com" };

            _userServiceMock
                .Setup(x => x.GetUserIdAsync(sender))
                .ReturnsAsync(userId);

            await emailService.SendEmailAsync(sender, "Subject", "Body", recipients, isHtml: false);

            _graphClientWrapperMock.Verify(x => x.SendEmailAsync(userId, It.Is<Message>(m =>
                m.Body!.ContentType == BodyType.Text)), Times.Once);
        }

        [TestMethod]
        public async Task SendEmailAsync_Overload2_WithAttachments_CallsFileServiceAndCompletesSuccessfully()
        {
            var emailService = GetEmailService();
            var sender = "testuser";
            var userId = "user-123";
            var recipients = new List<string> { "recipient@example.com" };
            var attachments = new List<FileAttachmentViewModel>
            {
                new() { UniqueId = Guid.NewGuid(), FileName = "test.txt", ContentType = "text/plain" }
            };

            _userServiceMock
                .Setup(x => x.GetUserIdAsync(sender))
                .ReturnsAsync(userId);

            _fileServiceMock
                .Setup(x => x.AttachFilesToEmailAsync(It.IsAny<string>(), It.IsAny<Message>(), attachments))
                .ReturnsAsync(new Message());

            await emailService.SendEmailAsync(sender, "Subject", "Body", recipients, isHtml: true, attachments);

            _fileServiceMock.Verify(x => x.AttachFilesToEmailAsync("notifications", It.IsAny<Message>(), attachments), Times.Once);
            _graphClientWrapperMock.Verify(x => x.SendEmailAsync(userId, It.IsAny<Message>()), Times.Once);
        }

        private IEmailService GetEmailService()
        {
            return new GraphEmailService(_userServiceMock.Object, _graphClientWrapperMock.Object, _fileServiceMock.Object, _loggerMock.Object);
        }
    }
}
