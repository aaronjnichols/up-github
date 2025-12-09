using Microsoft.Graph.Models;

namespace UnifiedPlatform.Common.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string username, Message message, List<string> recipients);
    }
}
