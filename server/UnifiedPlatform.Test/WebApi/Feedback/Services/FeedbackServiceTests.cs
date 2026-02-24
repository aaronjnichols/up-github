using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.WebApi.Modules.Feedback.Services;
using UnifiedPlatform.WebApi.Modules.Feedback.ViewModels;

namespace UnifiedPlatform.Test.WebApi.Feedback.Services
{
    [TestClass]
    public class FeedbackServiceTests
    {
        private static UnifiedPlatformDataContext CreateDbContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        [TestMethod]
        public async Task SubmitFeedback_SavesFeedbackAndSendsEmail()
        {
            await using var dbContext = CreateDbContext(nameof(SubmitFeedback_SavesFeedbackAndSendsEmail));
            var emailService = new Mock<IEmailService>();
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<FeedbackService>>();
            configuration.Setup(x => x["EmailConfig:AdminEmail"]).Returns("portal@atwell.com");
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");

            var service = new FeedbackService(
                dbContext,
                emailService.Object,
                configuration.Object,
                logger.Object);
            var submission = new FeedbackSubmission
            {
                Route = "/observatory",
                Feedback = "This feature is very helpful."
            };

            await service.SubmitFeedback(submission, "AHI\\test.user");

            var savedFeedback = await dbContext.FeedbackEntries.SingleAsync();
            Assert.AreEqual("/observatory", savedFeedback.Route);
            Assert.AreEqual("This feature is very helpful.", savedFeedback.FeedbackText);

            emailService.Verify(
                x => x.SendEmailAsync(
                    "AHI\\test.user",
                    It.Is<Message>(message =>
                        message.Subject == "Portal Feedback Received From AHI\\test.user"
                        && message.Body != null
                        && message.Body.ContentType == BodyType.Html
                        && message.Body.Content != null
                        && message.Body.Content.Contains("<b>Feedback Submitted By:</b> AHI\\test.user<br />")
                        && message.Body.Content.Contains("<b>Module Route Code:</b> /observatory<br />")
                        && message.Body.Content.Contains("<b>Message:</b> This feature is very helpful.<br />")),
                    It.Is<List<string>>(recipients =>
                        recipients.Count == 1 && recipients[0] == "portal@atwell.com")),
                Times.Once);
        }

        [TestMethod]
        public async Task SubmitFeedback_WhenRouteAndUserMissing_UsesUnknownValues()
        {
            await using var dbContext = CreateDbContext(nameof(SubmitFeedback_WhenRouteAndUserMissing_UsesUnknownValues));
            var emailService = new Mock<IEmailService>();
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<FeedbackService>>();
            configuration.Setup(x => x["EmailConfig:AdminEmail"]).Returns("portal@atwell.com");
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");

            var service = new FeedbackService(
                dbContext,
                emailService.Object,
                configuration.Object,
                logger.Object);
            var submission = new FeedbackSubmission
            {
                Feedback = "Needs improvement."
            };

            await service.SubmitFeedback(submission, null);

            var savedFeedback = await dbContext.FeedbackEntries.SingleAsync();
            Assert.AreEqual("Unknown", savedFeedback.Route);
            Assert.AreEqual("Needs improvement.", savedFeedback.FeedbackText);

            emailService.Verify(
                x => x.SendEmailAsync(
                    "Unauthenticated user",
                    It.Is<Message>(message =>
                        message.Subject == "Portal Feedback Received From Unauthenticated user"
                        && message.Body != null
                        && message.Body.ContentType == BodyType.Html
                        && message.Body.Content != null
                        && message.Body.Content.Contains("<b>Feedback Submitted By:</b> Unauthenticated user<br />")
                        && message.Body.Content.Contains("<b>Module Route Code:</b> Unknown<br />")
                        && message.Body.Content.Contains("<b>Message:</b> Needs improvement.<br />")),
                    It.Is<List<string>>(recipients =>
                        recipients.Count == 1 && recipients[0] == "portal@atwell.com")),
                Times.Once);
        }

        [TestMethod]
        public async Task SubmitFeedback_WhenEmailSendFails_StillSavesFeedback()
        {
            await using var dbContext = CreateDbContext(nameof(SubmitFeedback_WhenEmailSendFails_StillSavesFeedback));
            var emailService = new Mock<IEmailService>();
            var configuration = new Mock<IConfiguration>();
            var logger = new Mock<ILogger<FeedbackService>>();
            configuration.Setup(x => x["EmailConfig:AdminEmail"]).Returns("portal@atwell.com");
            configuration.Setup(x => x["Notifications:SystemSenderEmail"]).Returns("portal@atwell.com");
            emailService
                .Setup(x => x.SendEmailAsync(
                    It.IsAny<string>(),
                    It.IsAny<Message>(),
                    It.IsAny<List<string>>()))
                .ThrowsAsync(new InvalidOperationException("Failed to send"));

            var service = new FeedbackService(
                dbContext,
                emailService.Object,
                configuration.Object,
                logger.Object);
            var submission = new FeedbackSubmission
            {
                Route = "/observatory",
                Feedback = "Email failure should not fail save."
            };

            await service.SubmitFeedback(submission, "AHI\\test.user");

            var savedFeedback = await dbContext.FeedbackEntries.SingleAsync();
            Assert.AreEqual("/observatory", savedFeedback.Route);
            Assert.AreEqual("Email failure should not fail save.", savedFeedback.FeedbackText);
        }
    }
}
