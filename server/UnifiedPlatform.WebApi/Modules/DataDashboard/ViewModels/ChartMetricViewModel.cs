namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class ChartMetricViewModel
    {
        public int Id { get; set; }
        public int ChartId { get; set; }
        public int MetricId { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsVisibleByDefault { get; set; }
        public string? Color { get; set; }
        public string? ChartType { get; set; }
        public string? YAxisId { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
