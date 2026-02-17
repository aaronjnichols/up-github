using UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Whiteboard.Services
{
    public interface IUserSearchService
    {
        Task<IEnumerable<UserSearchResultViewModel>> SearchUsersAsync(string query, int maxResults = 10);
    }
}
