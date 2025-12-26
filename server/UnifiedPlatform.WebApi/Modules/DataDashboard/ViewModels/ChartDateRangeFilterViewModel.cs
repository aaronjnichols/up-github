namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class ChartDateRangeFilterViewModel
    {
        public int Id { get; set; }
        public int ChartId { get; set; }
        public long? StartDateUtc { get; set; }
        public long? EndDateUtc { get; set; }
        public bool UseRelativeRange { get; set; }
        public int? RelativeDays { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
