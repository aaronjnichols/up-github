using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface ITagService
    {
        Task<IEnumerable<TagViewModel>> GetMyTagsAsync();
        Task<IEnumerable<TagViewModel>> GetProjectTagsAsync(int projectId);
        Task<TagViewModel> CreateTagAsync(TagViewModel tag);
        Task<TagViewModel?> UpdateTagAsync(int id, TagViewModel tag);
        Task<bool> DeleteTagAsync(int id);
    }
}
