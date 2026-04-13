using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public interface ICommentService
{
    Task<TaskCommentViewModel?> GetCommentByIdAsync(int commentId);
    Task<List<TaskCommentViewModel>> GetCommentsAsync(int taskId);
    Task<TaskCommentViewModel> CreateCommentAsync(int taskId, CreateCommentRequest request);
    Task<TaskCommentViewModel?> UpdateCommentAsync(int commentId, UpdateCommentRequest request);
    Task<TaskCommentViewModel?> DeleteCommentAsync(int commentId);
}
