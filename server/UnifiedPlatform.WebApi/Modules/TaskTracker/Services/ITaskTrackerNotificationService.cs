using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public interface ITaskTrackerNotificationService
{
    Task NotifyTaskCreatedAsync(int? projectId, TaskViewModel task, string triggeredBy);
    Task NotifyTaskUpdatedAsync(int? projectId, TaskViewModel task, string triggeredBy);
    Task NotifyTaskDeletedAsync(int? projectId, int taskId, string triggeredBy);
    Task NotifyProjectUpdatedAsync(ProjectViewModel project, string triggeredBy);
    Task NotifyProjectDeletedAsync(int projectId, string triggeredBy);
    Task NotifyProjectCreatedAsync(ProjectViewModel project, string triggeredBy);
    Task NotifyProjectMemberAddedAsync(int projectId, ProjectViewModel updatedProject, string? addedUserSignalRId, string triggeredBy);
    Task NotifyProjectMemberRemovedAsync(int projectId, ProjectViewModel updatedProject, string? removedUserSignalRId, string triggeredBy);
    Task NotifyProjectMemberRoleUpdatedAsync(int projectId, ProjectViewModel updatedProject, string triggeredBy);
    Task NotifyTagCreatedAsync(int projectId, TagViewModel tag, string triggeredBy);
    Task NotifyTagUpdatedAsync(int projectId, TagViewModel tag, string triggeredBy);
    Task NotifyTagDeletedAsync(int projectId, int tagId, string triggeredBy);
    Task NotifyCustomFieldCreatedAsync(int projectId, CustomFieldDefinitionViewModel field, string triggeredBy);
    Task NotifyCustomFieldUpdatedAsync(int projectId, CustomFieldDefinitionViewModel field, string triggeredBy);
    Task NotifyCustomFieldDeletedAsync(int projectId, int fieldId, string triggeredBy);
    Task NotifyCustomFieldOptionAddedAsync(int projectId, int fieldId, CustomFieldOptionViewModel option, string triggeredBy);
    Task NotifyCustomFieldOptionDeletedAsync(int projectId, int fieldId, int optionId, string triggeredBy);
    Task NotifyColumnsUpdatedAsync(int projectId, List<TaskListColumnViewModel> columns, string triggeredBy);
    Task NotifyCommentCreatedAsync(int? projectId, int taskId, TaskCommentViewModel comment, string triggeredBy);
    Task NotifyCommentUpdatedAsync(int? projectId, int taskId, TaskCommentViewModel comment, string triggeredBy);
    Task NotifyCommentDeletedAsync(int? projectId, int taskId, TaskCommentViewModel comment, string triggeredBy);
}
