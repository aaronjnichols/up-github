namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class TableColumnBindingModel
    {
        public int? Id { get; set; }
        public int? TableId { get; set; }
        public string PropertyName { get; set; } = null!;
        public string HeaderName { get; set; } = null!;
        public string? ValueFormatter { get; set; }
        public int DisplayOrder { get; set; }
        public int? Width { get; set; }
    }
}
