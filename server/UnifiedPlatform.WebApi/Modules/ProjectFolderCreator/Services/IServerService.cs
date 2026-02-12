using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public interface IServerService
    {
        Task<IEnumerable<ProjectFolderCreatorServer>> GetAllAsync();
        Task<ProjectFolderCreatorServer?> GetByIdAsync(int id);
        Task<IEnumerable<ProjectFolderCreatorServer>> GetByOfficeIdAsync(int officeId);
        Task<ProjectFolderCreatorServer> CreateAsync(ProjectFolderCreatorServer server);
        Task<ProjectFolderCreatorServer?> UpdateAsync(int id, ProjectFolderCreatorServer server);
        Task<bool> DeleteAsync(int id);
        Task<bool> AddStandardToServerAsync(int serverId, int standardId);
        Task<bool> RemoveStandardFromServerAsync(int serverId, int standardId);
        Task<IEnumerable<string>> GetDirectoriesAsync(int serverId);
        Task<bool> CreateDirectoryAsync(int serverId, string directoryName);
        Task<bool> ValidateScriptPathAsync(string scriptPath);
    }
}
