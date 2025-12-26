namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class ChartAggregationViewModel
    {
        public int Id { get; set; }
        public int ChartId { get; set; }
        public string AggregationType { get; set; } = null!;
        public string? GroupByInterval { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
