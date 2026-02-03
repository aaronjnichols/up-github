using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface IProjectTemplateService
    {
        Task<IEnumerable<ProjectTemplateViewModel>> GetTemplatesAsync();
        Task<ProjectTemplateViewModel?> GetTemplateByIdAsync(int id);
        Task<ProjectTemplateViewModel> CreateTemplateFromProjectAsync(int projectId, string templateName, string? description, List<int>? taskIds = null);
        Task<ProjectViewModel> CreateProjectFromTemplateAsync(int templateId, string newProjectName, string? newProjectDescription);
        Task<ProjectTemplateViewModel?> UpdateTemplateAsync(int id, UpdateTemplateRequest request);
        Task<bool> DeleteTemplateAsync(int id);
        Task<bool> AddMemberAsync(int templateId, ProjectTemplateMemberViewModel member);
        Task<bool> UpdateMemberRoleAsync(int templateId, string email, string role);
        Task<bool> RemoveMemberAsync(int templateId, string email);
    }
}
