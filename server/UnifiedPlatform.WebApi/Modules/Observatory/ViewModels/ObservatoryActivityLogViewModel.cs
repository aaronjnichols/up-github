namespace UnifiedPlatform.WebApi.Modules.Observatory.ViewModels;

public class ObservatoryActivityLogViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string ModuleCode { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public long Started { get; set; }
    public long LastSeen { get; set; }
    public long? Ended { get; set; }
    public string? EndReason { get; set; }
    public int InteractionCount { get; set; }
}
