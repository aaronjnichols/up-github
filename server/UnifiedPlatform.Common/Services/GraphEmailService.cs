using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    public class GraphEmailService : IEmailService
    {
        private readonly IUserService _userService;
        private readonly IGraphServiceClientWrapper _graphClientWrapper;
        private readonly IFileService _fileService;
        private readonly ILogger<GraphEmailService> _logger;

        public GraphEmailService(
            IUserService userService,
            IGraphServiceClientWrapper graphServiceClientWrapper,
            IFileService fileService,
            ILogger<GraphEmailService> logger
        )
        {
            _userService = userService;
            _graphClientWrapper = graphServiceClientWrapper;
            _fileService = fileService;
            _logger = logger;
        }

        public async Task SendEmailAsync(string username, Message message, List<string> recipients)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Username cannot be null or empty.", nameof(username));

            if (recipients == null || recipients.Count == 0)
                throw new ArgumentException("Recipients cannot be null or empty.", nameof(recipients));

            string? userId = await _userService.GetUserIdAsync(username);
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException($"UserId for '{username}' not found.");

            message.ToRecipients = [.. recipients.Select(email => new Recipient
            {
                EmailAddress = new EmailAddress
                {
                    Address = email
                }
            })];

            try
            {
                await _graphClientWrapper.SendEmailAsync(userId, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending email for user {Username}", username);
                throw;
            }
        }

        public async Task SendEmailAsync(
            string sender,
            string subject,
            string body,
            List<string> recipients,
            bool isHtml,
            List<FileAttachmentViewModel>? attachments = null)
        {
            var message = new Message
            {
                Subject = subject,
                Body = new ItemBody
                {
                    Content = body,
                    ContentType = isHtml ? BodyType.Html : BodyType.Text
                }
            };

            if (attachments?.Count > 0)
            {
                await _fileService.AttachFilesToEmailAsync("notifications", message, attachments);
            }

            await SendEmailAsync(sender, message, recipients);
        }
    }
}
