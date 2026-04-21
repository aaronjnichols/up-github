using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

public class CommentService(
    UnifiedPlatformDataContext context,
    ICurrentUserService currentUserService,
    IEntraUserService entraUserService) : ICommentService
{
    public async Task<TaskCommentViewModel?> GetCommentByIdAsync(int commentId)
    {
        var comment = await context.TaskTrackerTaskComments
            .Include(c => c.AuthorEntraUser)
            .Include(c => c.DeletedByEntraUser)
            .FirstOrDefaultAsync(c => c.Id == commentId);

        return comment == null ? null : MapToViewModel(comment);
    }

    public async Task<List<TaskCommentViewModel>> GetCommentsAsync(int taskId)
    {
        var comments = await context.TaskTrackerTaskComments
            .Include(c => c.AuthorEntraUser)
            .Include(c => c.DeletedByEntraUser)
            .Where(c => c.TaskId == taskId)
            .OrderBy(c => c.CreatedUtc)
            .ToListAsync();

        return comments.Select(MapToViewModel).ToList();
    }

    public async Task<TaskCommentViewModel> CreateCommentAsync(int taskId, CreateCommentRequest request)
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();
        var currentUser = currentUserService.GetCurrentUser() ?? "Unknown";
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var comment = new TaskTrackerTaskComment
        {
            TaskId = taskId,
            AuthorEntraUserId = entraUserId,
            Content = request.Content,
            CreatedUtc = now,
            CreatedBy = currentUser,
            ModifiedUtc = now,
            ModifiedBy = currentUser,
            IsDeleted = false
        };

        context.TaskTrackerTaskComments.Add(comment);
        await context.SaveChangesAsync();

        // Reload to get navigation properties
        await context.Entry(comment).Reference(c => c.AuthorEntraUser).LoadAsync();

        return MapToViewModel(comment);
    }

    public async Task<TaskCommentViewModel?> UpdateCommentAsync(int commentId, UpdateCommentRequest request)
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();
        var comment = await context.TaskTrackerTaskComments
            .Include(c => c.AuthorEntraUser)
            .FirstOrDefaultAsync(c => c.Id == commentId && !c.IsDeleted);

        if (comment == null || comment.AuthorEntraUserId != entraUserId)
        {
            return null;
        }

        comment.Content = request.Content;
        comment.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        comment.ModifiedBy = currentUserService.GetCurrentUser() ?? "Unknown";

        await context.SaveChangesAsync();

        return MapToViewModel(comment);
    }

    public async Task<TaskCommentViewModel?> DeleteCommentAsync(int commentId)
    {
        var entraUserId = await GetCurrentEntraUserIdAsync();
        var comment = await context.TaskTrackerTaskComments
            .Include(c => c.AuthorEntraUser)
            .FirstOrDefaultAsync(c => c.Id == commentId && !c.IsDeleted);

        if (comment == null || comment.AuthorEntraUserId != entraUserId)
        {
            return null;
        }

        comment.IsDeleted = true;
        comment.DeletedByEntraUserId = entraUserId;
        comment.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        comment.ModifiedBy = currentUserService.GetCurrentUser() ?? "Unknown";

        await context.SaveChangesAsync();

        // Reload to get DeletedByEntraUser
        await context.Entry(comment).Reference(c => c.DeletedByEntraUser).LoadAsync();

        return MapToViewModel(comment);
    }

    private async Task<int> GetCurrentEntraUserIdAsync()
    {
        var username = currentUserService.GetCurrentUser();
        var userId = currentUserService.GetCurrentUserId();

        // This is a simplified version of what TaskService does
        var entraUser = await entraUserService.GetOrCreateUserAsync(userId, username, username);
        return entraUser.Id;
    }

    private TaskCommentViewModel MapToViewModel(TaskTrackerTaskComment comment)
    {
        return new TaskCommentViewModel
        {
            Id = comment.Id,
            TaskId = comment.TaskId,
            Content = comment.IsDeleted ? string.Empty : comment.Content,
            CreatedAtUtc = comment.CreatedUtc,
            ModifiedAtUtc = comment.ModifiedUtc == comment.CreatedUtc ? null : comment.ModifiedUtc,
            IsDeleted = comment.IsDeleted,
            DeletedByDisplayName = comment.DeletedByEntraUser?.DisplayName,
            Attachments = new List<FileAttachmentViewModel>(),
            Author = new UserInfoViewModel
            {
                Id = comment.AuthorEntraUser.EntraId,
                DisplayName = comment.AuthorEntraUser.DisplayName,
                Email = comment.AuthorEntraUser.Email
            }
        };
    }
}
