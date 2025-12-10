using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public interface IFileService
    {
        Task<ProjectFolderCreatorFile?> GetByIdAsync(int id);
        Task<IEnumerable<ProjectFolderCreatorFile>> GetByFolderIdAsync(int folderId);
        Task<ProjectFolderCreatorFile> CreateAsync(ProjectFolderCreatorFile file);
        Task<bool> DeleteAsync(int id);
    }
}
