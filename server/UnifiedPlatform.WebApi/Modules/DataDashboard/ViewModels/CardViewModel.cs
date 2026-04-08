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
        public string? BackgroundColor { get; set; }
        public string? BorderStyle { get; set; }
        public string? BorderColor { get; set; }
        public bool ShowBorder { get; set; }
        public bool ShowAggregationStrategy { get; set; }
        public string? Prefix { get; set; }
        public string? Suffix { get; set; }
        public int ColumnSpan { get; set; }
        public int ColumnOffset { get; set; }
        public string? Content { get; set; }
        public string? MetricTextSize { get; set; }
        public string? MetricTextColor { get; set; }
        public string? MetricContentJustify { get; set; }
        public string? ContentVerticalAlign { get; set; }
        public bool RoundEnabled { get; set; }
        public string? RoundMode { get; set; }
        public int? RoundDecimalPlaces { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
