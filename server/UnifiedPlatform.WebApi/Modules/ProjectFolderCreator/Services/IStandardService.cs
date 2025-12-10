using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public interface IStandardService
    {
        Task<IEnumerable<ProjectFolderCreatorStandard>> GetAllAsync();
        Task<ProjectFolderCreatorStandard?> GetByIdAsync(int id);
        Task<ProjectFolderCreatorStandard> CreateAsync(ProjectFolderCreatorStandard standard);
        Task<ProjectFolderCreatorStandard?> UpdateAsync(int id, ProjectFolderCreatorStandard standard);
        Task<bool> DeleteAsync(int id);
        Task<bool> ResetAsync(int id);
    }
}
