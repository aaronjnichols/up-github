namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class DateOptionViewModel
    {
        public int Id { get; set; }
        public int DashboardId { get; set; }
        public int? SectionId { get; set; }
        public string Label { get; set; } = null!;
        public string DateRangeType { get; set; } = null!;
        public string? RelativeCode { get; set; }
        public int? Year { get; set; }
        public int? Month { get; set; }
        public int? Quarter { get; set; }
        public DateOnly? CustomStartDate { get; set; }
        public DateOnly? CustomEndDate { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsDefault { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
