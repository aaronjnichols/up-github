namespace UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

public class WhiteboardElementViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public double Rotation { get; set; }
    public ElementStyleViewModel? Style { get; set; }
    public ElementDataViewModel? Data { get; set; }
    public int ZIndex { get; set; }
}
