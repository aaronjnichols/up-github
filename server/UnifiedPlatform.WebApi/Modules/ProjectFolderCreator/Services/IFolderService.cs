using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public interface IFolderService
    {
        Task<ProjectFolderCreatorFolder?> GetByIdAsync(int id);
        Task<ProjectFolderCreatorFolder> CreateAsync(ProjectFolderCreatorFolder folder);
        Task<ProjectFolderCreatorFolder?> UpdateAsync(int id, ProjectFolderCreatorFolder folder);
        Task<bool> DeleteAsync(int id);
    }
}
