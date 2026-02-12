namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class DataPointViewModel
    {
        public int Id { get; set; }
        public int MetricId { get; set; }
        public int ValueTypeId { get; set; }
        public decimal? NumericValue { get; set; }
        public string? TextValue { get; set; }
        public long EntryDateUtc { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
