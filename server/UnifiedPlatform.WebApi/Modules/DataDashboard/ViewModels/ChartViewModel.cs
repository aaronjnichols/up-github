namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class ChartViewModel
    {
        public int Id { get; set; }
        public int DashboardId { get; set; }
        public int ChartTypeId { get; set; }
        public int? SectionId { get; set; }
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public int RefreshIntervalSeconds { get; set; }
        public bool IsActive { get; set; }
        public int ColumnSpan { get; set; }
        public int ColumnOffset { get; set; }
        public string? Content { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
        public string? ConfigurationJson { get; set; }
    }
}
