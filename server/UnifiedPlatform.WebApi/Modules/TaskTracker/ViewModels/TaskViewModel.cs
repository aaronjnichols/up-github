using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels
{
    public class TaskViewModel
    {
        public int Id { get; set; }
        public int? ProjectId { get; set; }
        public string? ProjectName { get; set; }
        public UserInfoViewModel Owner { get; set; } = new();
        public UserInfoViewModel? Requestor { get; set; }
        public string? RequestorEmail { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? DueDate { get; set; }
        public string Priority { get; set; } = "Medium";
        public string Status { get; set; } = "To Do";
        public DateTime? CompletedAt { get; set; }
        public string? CompletedBy { get; set; }
        public List<TaskAssigneeViewModel> Assignees { get; set; } = [];
        public List<TagViewModel> Tags { get; set; } = [];
        public List<TaskCustomFieldValueViewModel> CustomFieldValues { get; set; } = [];
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public List<TaskHistoryViewModel> History { get; set; } = [];
        public List<FileAttachmentViewModel> Attachments { get; set; } = [];
        public int? OrderIndex { get; set; }
        public int? ParentTaskId { get; set; }
        public string? ParentTaskTitle { get; set; }
        public List<SubTaskSummaryViewModel> SubTasks { get; set; } = [];
    }

    public class SubTaskSummaryViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = "Medium";
        public DateTime? DueDate { get; set; }
        public List<TaskAssigneeViewModel> Assignees { get; set; } = [];
        public DateTime? CompletedAt { get; set; }
        public int? OrderIndex { get; set; }
    }

    public class TaskAssigneeViewModel
    {
        public int Id { get; set; }
        public UserInfoViewModel User { get; set; } = new();
        public long CreatedUtc { get; set; }
    }

    public class TaskHistoryViewModel
    {
        public int Id { get; set; }
        public string ChangeType { get; set; } = string.Empty;
        public string? Field { get; set; }
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public UserInfoViewModel ChangedBy { get; set; } = new();
        public long ChangedAtUtc { get; set; }
    }

    public class TaskListWithMetadataViewModel
    {
        public List<TaskListColumnViewModel> VisibleColumns { get; set; } = [];
        public List<TaskViewModel> Tasks { get; set; } = [];
    }

    public class TeamTasksWithMetadataViewModel
    {
        public List<TaskListColumnViewModel> VisibleColumns { get; set; } = [];
        public List<TaskViewModel> Tasks { get; set; } = [];
        public List<TeamMemberViewModel> TeamMembers { get; set; } = [];
    }

    public class ReorderTaskRequest
    {
        public int OrderIndex { get; set; }
    }

    public class ReorderTasksRequest
    {
        public List<TaskOrderItem> TaskOrders { get; set; } = [];
        public int? MovedTaskId { get; set; }
    }

    public class TaskOrderItem
    {
        public int TaskId { get; set; }
        public int OrderIndex { get; set; }
    }
}
