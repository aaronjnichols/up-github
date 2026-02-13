namespace UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

public class WhiteboardBoardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ElementsJson { get; set; } = "[]";
    public string ViewportJson { get; set; } = "{}";
    public string CreatedBy { get; set; } = string.Empty;
    public long CreatedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public bool IsDeleted { get; set; }
    public byte[]? RowVersion { get; set; }
    public bool IsOwner { get; set; }
    public string CurrentUserRole { get; set; } = string.Empty;
    public UserInfoViewModel? Owner { get; set; }
    public List<WhiteboardMemberViewModel> Members { get; set; } = new();
}
