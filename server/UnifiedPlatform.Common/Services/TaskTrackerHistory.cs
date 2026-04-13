using UnifiedPlatform.Models;
using UnifiedPlatform.Models.TaskTrackerSchema;

namespace UnifiedPlatform.Common.Services;

public static class TaskTrackerHistory
{
    public static class ChangeTypes
    {
        public const string AddAssignee = "AddAssignee";
        public const string AddAttachment = "AddAttachment";
        public const string AddTag = "AddTag";
        public const string Completed = "Completed";
        public const string Created = "Created";
        public const string Deleted = "Deleted";
        public const string RemoveAttachment = "RemoveAttachment";
        public const string RemoveAssignee = "RemoveAssignee";
        public const string RemoveTag = "RemoveTag";
        public const string Reordered = "Reordered";
        public const string SetCustomField = "SetCustomField";
        public const string SetProperty = "SetProperty";
        public const string Uncompleted = "Uncompleted";
    }

    public static class Fields
    {
        public const string Description = "Description";
        public const string DueDate = "DueDate";
        public const string OrderIndex = "OrderIndex";
        public const string ParentTaskId = "ParentTaskId";
        public const string Priority = "Priority";
        public const string ProjectId = "ProjectId";
        public const string Requestor = "Requestor";
        public const string Source = "Source";
        public const string Status = "Status";
        public const string Title = "Title";
    }

    public static class Sources
    {
        public const string MailboxImport = "MailboxImport";
        public const string TemplateApply = "TemplateApply";
    }

    public static void AddEntry(
        UnifiedPlatformDataContext context,
        int taskId,
        int changedByEntraUserId,
        string changeType,
        string? field = null,
        string? oldValue = null,
        string? newValue = null,
        long? changedAtUtc = null)
    {
        context.TaskTrackerTaskHistories.Add(new TaskTrackerTaskHistory
        {
            TaskId = taskId,
            ChangeType = changeType,
            Field = field,
            OldValue = oldValue,
            NewValue = newValue,
            ChangedByEntraUserId = changedByEntraUserId,
            ChangedAtUtc = changedAtUtc ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        });
    }

    public static string CreateSourceValue(string sourceType, string? detail = null)
    {
        return string.IsNullOrWhiteSpace(detail) ? sourceType : $"{sourceType}:{detail}";
    }
}
