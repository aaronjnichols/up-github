using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface ITaskService
    {
        Task<IEnumerable<TaskViewModel>> GetMyTasksAsync();
        Task<TaskViewModel?> GetTaskByIdAsync(int id);
        Task<TaskViewModel> CreateTaskAsync(TaskViewModel task);
        Task<TaskViewModel?> UpdateTaskAsync(int id, TaskViewModel task);
        Task<bool> DeleteTaskAsync(int id);
        Task<TaskViewModel?> CompleteTaskAsync(int id);
        Task<TaskViewModel?> UncompleteTaskAsync(int id);
        Task<IEnumerable<TaskHistoryViewModel>> GetTaskHistoryAsync(int taskId);
        Task AddAssigneesAsync(int taskId, IEnumerable<TaskAssigneeViewModel> assignees);
        Task RemoveAssigneeAsync(int taskId, string email);
        Task<TaskListWithMetadataViewModel> GetTasksWithMetadataAsync(int projectId);
        Task<TeamTasksWithMetadataViewModel> GetMyTeamTasksAsync();
        Task<TaskViewModel?> ReorderTaskAsync(int taskId, int orderIndex);
        Task<List<TaskViewModel>> ReorderTasksAsync(List<TaskOrderItem> taskOrders);
    }
}
