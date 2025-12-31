using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public interface IProjectsService
    {
        Task<List<Project>> GetProjectsForProjectManager(string projectManager);
    }
}
