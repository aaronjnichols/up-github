namespace UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

public class WhiteboardMemberViewModel
{
    public int Id { get; set; }
    public string Role { get; set; } = "User";
    public UserInfoViewModel User { get; set; } = new();
}

public class UserInfoViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    public string? OfficeLocation { get; set; }
    public string? PhotoUrl { get; set; }
}
