namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

public class TaskListColumnViewModel
{
    public string ColumnKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string ColumnType { get; set; } = "System";
    public bool IsVisible { get; set; }
    public int SortOrder { get; set; }
}

public class SaveTaskListColumnsRequest
{
    public List<TaskListColumnViewModel> Columns { get; set; } = [];
}

public class TaskListColumnsResponse
{
    public List<TaskListColumnViewModel> Columns { get; set; } = [];
}
