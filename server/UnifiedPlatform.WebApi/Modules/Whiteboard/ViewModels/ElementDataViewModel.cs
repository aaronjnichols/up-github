namespace UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

public class ElementDataViewModel
{
    public List<PointViewModel>? Points { get; set; }
    public string? Text { get; set; }
    public string? Src { get; set; }
    public AnchorDataViewModel? StartAnchor { get; set; }
    public AnchorDataViewModel? EndAnchor { get; set; }
    public List<PointViewModel>? Elbows { get; set; }
}
