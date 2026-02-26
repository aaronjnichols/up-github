using Microsoft.AspNetCore.SignalR;
using UnifiedPlatform.WebApi.Hubs;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public class TaskTrackerNotificationService(IHubContext<MainHub> hubContext) : ITaskTrackerNotificationService
{
    private static string ProjectGroup(int projectId) => $"tasktracker-project-{projectId}";
    private IClientProxy TaskAudience(int? projectId, string triggeredBy) =>
        projectId.HasValue ? hubContext.Clients.Group(ProjectGroup(projectId.Value)) : hubContext.Clients.User(triggeredBy);

    public async Task NotifyTaskCreatedAsync(int? projectId, TaskViewModel task, string triggeredBy)
    {
        await TaskAudience(projectId, triggeredBy)
            .SendAsync("TaskTracker_TaskCreated", new { ProjectId = projectId, Task = task, TriggeredBy = triggeredBy });
    }

    public async Task NotifyTaskUpdatedAsync(int? projectId, TaskViewModel task, string triggeredBy)
    {
        await TaskAudience(projectId, triggeredBy)
            .SendAsync("TaskTracker_TaskUpdated", new { ProjectId = projectId, Task = task, TriggeredBy = triggeredBy });
    }

    public async Task NotifyTaskDeletedAsync(int? projectId, int taskId, string triggeredBy)
    {
        await TaskAudience(projectId, triggeredBy)
            .SendAsync("TaskTracker_TaskDeleted", new { ProjectId = projectId, TaskId = taskId, TriggeredBy = triggeredBy });
    }

    public async Task NotifyProjectUpdatedAsync(ProjectViewModel project, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(project.Id))
            .SendAsync("TaskTracker_ProjectUpdated", new { Project = project, TriggeredBy = triggeredBy });
    }

    public async Task NotifyProjectDeletedAsync(int projectId, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_ProjectDeleted", new { ProjectId = projectId, TriggeredBy = triggeredBy });
    }

    public async Task NotifyProjectCreatedAsync(ProjectViewModel project, string triggeredBy)
    {
        await hubContext.Clients.User(triggeredBy)
            .SendAsync("TaskTracker_ProjectAccessGranted", new { Project = project, TriggeredBy = triggeredBy });
    }

    public async Task NotifyProjectMemberAddedAsync(int projectId, ProjectViewModel updatedProject, string? addedUserSignalRId, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_ProjectMemberAdded", new { ProjectId = projectId, Project = updatedProject, TriggeredBy = triggeredBy });

        if (!string.IsNullOrEmpty(addedUserSignalRId))
        {
            await hubContext.Clients.User(addedUserSignalRId)
                .SendAsync("TaskTracker_ProjectAccessGranted", new { Project = updatedProject, TriggeredBy = triggeredBy });
        }
    }

    public async Task NotifyProjectMemberRemovedAsync(int projectId, ProjectViewModel updatedProject, string? removedUserSignalRId, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_ProjectMemberRemoved", new { ProjectId = projectId, Project = updatedProject, TriggeredBy = triggeredBy });

        if (!string.IsNullOrEmpty(removedUserSignalRId))
        {
            await hubContext.Clients.User(removedUserSignalRId)
                .SendAsync("TaskTracker_ProjectAccessRevoked", new { ProjectId = projectId, TriggeredBy = triggeredBy });
        }
    }

    public async Task NotifyProjectMemberRoleUpdatedAsync(int projectId, ProjectViewModel updatedProject, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_ProjectMemberRoleUpdated", new { ProjectId = projectId, Project = updatedProject, TriggeredBy = triggeredBy });
    }

    public async Task NotifyTagCreatedAsync(int projectId, TagViewModel tag, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_TagCreated", new { ProjectId = projectId, Tag = tag, TriggeredBy = triggeredBy });
    }

    public async Task NotifyTagUpdatedAsync(int projectId, TagViewModel tag, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_TagUpdated", new { ProjectId = projectId, Tag = tag, TriggeredBy = triggeredBy });
    }

    public async Task NotifyTagDeletedAsync(int projectId, int tagId, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_TagDeleted", new { ProjectId = projectId, TagId = tagId, TriggeredBy = triggeredBy });
    }

    public async Task NotifyCustomFieldCreatedAsync(int projectId, CustomFieldDefinitionViewModel field, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_CustomFieldCreated", new { ProjectId = projectId, CustomField = field, TriggeredBy = triggeredBy });
    }

    public async Task NotifyCustomFieldUpdatedAsync(int projectId, CustomFieldDefinitionViewModel field, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_CustomFieldUpdated", new { ProjectId = projectId, CustomField = field, TriggeredBy = triggeredBy });
    }

    public async Task NotifyCustomFieldDeletedAsync(int projectId, int fieldId, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_CustomFieldDeleted", new { ProjectId = projectId, CustomFieldId = fieldId, TriggeredBy = triggeredBy });
    }

    public async Task NotifyCustomFieldOptionAddedAsync(int projectId, int fieldId, CustomFieldOptionViewModel option, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_CustomFieldOptionAdded", new { ProjectId = projectId, CustomFieldId = fieldId, Option = option, TriggeredBy = triggeredBy });
    }

    public async Task NotifyCustomFieldOptionDeletedAsync(int projectId, int fieldId, int optionId, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_CustomFieldOptionDeleted", new { ProjectId = projectId, CustomFieldId = fieldId, OptionId = optionId, TriggeredBy = triggeredBy });
    }

    public async Task NotifyColumnsUpdatedAsync(int projectId, List<TaskListColumnViewModel> columns, string triggeredBy)
    {
        await hubContext.Clients.Group(ProjectGroup(projectId))
            .SendAsync("TaskTracker_ColumnsUpdated", new { ProjectId = projectId, Columns = columns, TriggeredBy = triggeredBy });
    }

    public async Task NotifyCommentCreatedAsync(int? projectId, int taskId, TaskCommentViewModel comment, string triggeredBy)
    {
        await TaskAudience(projectId, triggeredBy)
            .SendAsync("TaskTracker_CommentCreated", new { ProjectId = projectId, TaskId = taskId, Comment = comment, TriggeredBy = triggeredBy });
    }

    public async Task NotifyCommentUpdatedAsync(int? projectId, int taskId, TaskCommentViewModel comment, string triggeredBy)
    {
        await TaskAudience(projectId, triggeredBy)
            .SendAsync("TaskTracker_CommentUpdated", new { ProjectId = projectId, TaskId = taskId, Comment = comment, TriggeredBy = triggeredBy });
    }

    public async Task NotifyCommentDeletedAsync(int? projectId, int taskId, TaskCommentViewModel comment, string triggeredBy)
    {
        await TaskAudience(projectId, triggeredBy)
            .SendAsync("TaskTracker_CommentDeleted", new { ProjectId = projectId, TaskId = taskId, Comment = comment, TriggeredBy = triggeredBy });
    }
}
