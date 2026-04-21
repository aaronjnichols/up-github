using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public interface IMailboxConnectionService
{
    Task<MailboxConnectionViewModel?> GetConnectionAsync(int projectId);
    Task<MailboxConnectionViewModel> ConnectMailboxAsync(int projectId, ConnectMailboxRequest request);
    Task<MailboxPreviewResponse> PreviewMailboxAsync(int projectId, MailboxPreviewRequest request);
    Task<MailboxConnectionViewModel> UpdateMailboxAsync(int projectId, UpdateMailboxConnectionRequest request);
    Task DisconnectMailboxAsync(int projectId);
    Task<List<SharedMailboxSearchResult>> SearchSharedMailboxesAsync(int projectId, string searchTerm);
}
