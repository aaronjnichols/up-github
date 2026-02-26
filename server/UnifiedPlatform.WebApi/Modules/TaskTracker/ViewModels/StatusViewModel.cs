namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

public class StatusDefinitionViewModel
{
    public int Id { get; set; }
    public int? ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string Color { get; set; } = null!;
    public int SortOrder { get; set; }
    public bool IsSystem { get; set; }
}

public class CreateStatusRequest
{
    public int? ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string Color { get; set; } = null!;
}

public class UpdateStatusRequest
{
    public string Name { get; set; } = null!;
    public string Color { get; set; } = null!;
}

public class ReorderStatusesRequest
{
    public List<int> StatusIds { get; set; } = new();
}
