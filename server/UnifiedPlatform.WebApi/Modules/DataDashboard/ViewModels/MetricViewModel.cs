namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class MetricViewModel
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string Name { get; set; } = null!;
        public string DataType { get; set; } = "Numeric";
        public int? UnitOfMeasureId { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;

        public List<TableViewModel> Tables { get; set; } = new();
    }
}
