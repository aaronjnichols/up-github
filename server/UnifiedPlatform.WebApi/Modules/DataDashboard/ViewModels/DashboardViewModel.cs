namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class DashboardViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public required string ApplicationCode { get; set; }
        public string? Description { get; set; }
        public bool IsPublic { get; set; }
        public int DisplayOrder { get; set; }
        public int ColumnCount { get; set; }
        public bool ShowDateRangePicker { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
        public List<SectionViewModel> Sections { get; set; } = new();
        public List<TableViewModel> Tables { get; set; } = new();
    }

}
