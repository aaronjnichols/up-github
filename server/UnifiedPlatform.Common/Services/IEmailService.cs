using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    /// <summary>
    /// Interface for the email service.
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Sends an email using a Microsoft Graph Message object.
        /// </summary>
        /// <param name="username">The username (UPN) of the sender.</param>
        /// <param name="message">The Microsoft Graph Message object.</param>
        /// <param name="recipients">The list of email addresses for recipients.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        Task SendEmailAsync(string username, Message message, List<string> recipients);

        /// <summary>
        /// Sends an email with the specified details.
        /// </summary>
        /// <param name="sender">The email address of the sender.</param>
        /// <param name="subject">The subject of the email.</param>
        /// <param name="body">The body of the email.</param>
        /// <param name="recipients">The list of email addresses for recipients.</param>
        /// <param name="isHtml">A boolean indicating whether the body is HTML.</param>
        /// <param name="attachments">An optional list of file attachments.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        Task SendEmailAsync(
            string sender,
            string subject,
            string body,
            List<string> recipients,
            bool isHtml,
            List<FileAttachmentViewModel>? attachments = null);
    }
}
