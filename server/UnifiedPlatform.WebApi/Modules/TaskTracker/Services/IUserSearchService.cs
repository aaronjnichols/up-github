using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface IUserSearchService
    {
        Task<IEnumerable<UserSearchResultViewModel>> SearchUsersAsync(string query, int maxResults = 10);
    }
}
