namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class TableColumnViewModel
    {
        public int Id { get; set; }
        public int TableId { get; set; }
        public string PropertyName { get; set; } = null!;
        public string HeaderName { get; set; } = null!;
        public string? ValueFormatter { get; set; }
        public int DisplayOrder { get; set; }
        public int? Width { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
