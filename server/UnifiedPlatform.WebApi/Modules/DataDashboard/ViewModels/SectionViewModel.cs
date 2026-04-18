namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class SectionViewModel
    {
        public int Id { get; set; }
        public int DashboardId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Content { get; set; }
        public int DisplayOrder { get; set; }
        public int ColumnCount { get; set; }
        public int ColumnSpan { get; set; }
        public int ColumnOffset { get; set; }
        public bool IsCollapsible { get; set; }
        public bool IsCollapsedByDefault { get; set; }
        public bool ConstrainDateOptionsToDashboardRange { get; set; }
        public string? BackgroundColor { get; set; }
        public string? BorderStyle { get; set; }
        public string? BorderColor { get; set; }
        public bool ShowBorder { get; set; }
        public string? TitleJustify { get; set; }
        public string? TitleSize { get; set; }
        public string? DescriptionJustify { get; set; }
        public string? DescriptionSize { get; set; }
        public string? TextColor { get; set; }
        public string? Padding { get; set; }
        public bool IsActive { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;

        public List<TableViewModel> Tables { get; set; } = new();
    }
}
