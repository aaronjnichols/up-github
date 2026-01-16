namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class CardViewModel
    {
        public int Id { get; set; }
        public int DashboardId { get; set; }
        public int CardTypeId { get; set; }
        public int? MetricId { get; set; }
        public int? SectionId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
        public string? MetricColor { get; set; }
        public string? MetricSize { get; set; }
        public string? BackgroundColor { get; set; }
        public string? BorderStyle { get; set; }
        public string? BorderColor { get; set; }
        public bool ShowBorder { get; set; }
        public bool ShowAggregationStrategy { get; set; }
        public string? TitleJustify { get; set; }
        public string? TitleColor { get; set; }
        public string? TitleSize { get; set; }
        public string? DescriptionJustify { get; set; }
        public string? DescriptionColor { get; set; }
        public string? DescriptionSize { get; set; }
        public string? MetricJustify { get; set; }
        public int ColumnSpan { get; set; }
        public string? Content { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
