using System.Net;
using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.Feedback.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Feedback.Services
{
    public class FeedbackService : IFeedbackService
    {
        private readonly string feedbackNotificationAddress;
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly IEmailService _emailService;
        private readonly ILogger<FeedbackService> _logger;

        public FeedbackService(
            UnifiedPlatformDataContext dbContext,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<FeedbackService> logger)
        {
            _dbContext = dbContext;
            _emailService = emailService;
            feedbackNotificationAddress = configuration["EmailConfig:AdminEmail"]!;
            _logger = logger;
        }

        public async Task SubmitFeedback(FeedbackSubmission feedback, string? userName)
        {
            _dbContext.FeedbackEntries.Add(new FeedbackEntry
            {
                Route = feedback.Route ?? "Unknown",
                FeedbackText = feedback.Feedback
            });
            await _dbContext.SaveChangesAsync();

            if (string.IsNullOrWhiteSpace(userName))
            {
                userName = "Unauthenticated user";
            }

            var emailMessage = CreateFeedbackEmailMessage(feedback, userName);
            try
            {
                await _emailService.SendEmailAsync(
                    userName,
                    emailMessage,
                    [feedbackNotificationAddress]);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send feedback notification email.");
            }
        }

        private Message CreateFeedbackEmailMessage(FeedbackSubmission feedback, string userName)
        {
            var message = new Message();
            message.Subject = $"Portal Feedback Received From {userName}";

            var safeUserName = WebUtility.HtmlEncode(userName);
            var safeRoute = WebUtility.HtmlEncode(feedback.Route ?? "Unknown");
            var safeFeedback = WebUtility.HtmlEncode(feedback.Feedback);

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $$"""
                          <b>Feedback Submitted By:</b> {{safeUserName}}<br />
                          <b>Module Route Code:</b> {{safeRoute}}<br />
                          <b>Message:</b> {{safeFeedback}}<br />
                          """
            };

            return message;
        }
    }
}
