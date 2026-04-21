using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface IProjectService
    {
        Task<IEnumerable<ProjectViewModel>> GetMyProjectsAsync();
        Task<ProjectViewModel?> GetProjectByIdAsync(int id);
        Task<ProjectViewModel> CreateProjectAsync(ProjectViewModel project);
        Task EnsureProjectAdminAsync(int projectId);
        Task<ProjectViewModel?> UpdateProjectAsync(int id, ProjectViewModel project);
        Task<bool> DeleteProjectAsync(int id);
        Task<IEnumerable<TaskViewModel>> GetProjectTasksAsync(int projectId);
        Task AddMemberAsync(int projectId, ProjectMemberViewModel member);
        Task UpdateMemberRoleAsync(int projectId, string email, string role);
        Task RemoveMemberAsync(int projectId, string email);
        Task ReorderProjectsAsync(List<int> projectIds);
    }
}
