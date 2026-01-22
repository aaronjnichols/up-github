using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public interface IProjectsService
    {
        Task<Result<List<Project>>> GetProjectsForProjectManager(string projectManager);
    }
}
