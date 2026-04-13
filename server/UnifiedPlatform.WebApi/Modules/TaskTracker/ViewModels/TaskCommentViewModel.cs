using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

public class TaskCommentViewModel
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public UserInfoViewModel Author { get; set; } = new();
    public string Content { get; set; } = string.Empty;
    public long CreatedAtUtc { get; set; }
    public long? ModifiedAtUtc { get; set; }
    public bool IsDeleted { get; set; }
    public string? DeletedByDisplayName { get; set; }
    public List<FileAttachmentViewModel> Attachments { get; set; } = [];
}

public class CreateCommentRequest
{
    public string Content { get; set; } = string.Empty;
}

public class UpdateCommentRequest
{
    public string Content { get; set; } = string.Empty;
}
