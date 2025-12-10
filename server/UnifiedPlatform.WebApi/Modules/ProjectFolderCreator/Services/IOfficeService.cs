using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public interface IOfficeService
    {
        Task<IEnumerable<ProjectFolderCreatorOffice>> GetAllAsync();
        Task<ProjectFolderCreatorOffice?> GetByIdAsync(int id);
        Task<ProjectFolderCreatorOffice> CreateAsync(ProjectFolderCreatorOffice office);
        Task<ProjectFolderCreatorOffice?> UpdateAsync(int id, ProjectFolderCreatorOffice office);
        Task<bool> DeleteAsync(int id);
    }
}
