using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string username, Message message, List<string> recipients);

        Task SendEmailAsync(
            string sender,
            string subject,
            string body,
            List<string> recipients,
            bool isHtml,
            List<FileAttachmentViewModel>? attachments = null);
    }
}
