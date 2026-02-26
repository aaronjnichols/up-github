using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public interface ITaskListColumnService
{
    Task<List<TaskListColumnViewModel>> GetColumnsAsync(int projectId);
    Task<List<TaskListColumnViewModel>> GetPersonalColumnsAsync();
    Task<List<TaskListColumnViewModel>> GetTeamColumnsAsync();
    Task<Result<List<TaskListColumnViewModel>>> SaveColumnsAsync(int projectId, List<TaskListColumnViewModel> columns);
    Task<Result<List<TaskListColumnViewModel>>> SavePersonalColumnsAsync(List<TaskListColumnViewModel> columns);
    Task<Result<List<TaskListColumnViewModel>>> SaveTeamColumnsAsync(List<TaskListColumnViewModel> columns);
    Task<List<TaskListColumnViewModel>> ResetColumnsAsync(int projectId);
    Task<List<TaskListColumnViewModel>> ResetPersonalColumnsAsync();
    Task<List<TaskListColumnViewModel>> ResetTeamColumnsAsync();
}
