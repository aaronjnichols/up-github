namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class TableBindingModel
    {
        public int? Id { get; set; }
        public int DashboardId { get; set; }
        public int? SectionId { get; set; }
        public int? MetricId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
        public int ColumnSpan { get; set; }
        public int ColumnOffset { get; set; }
        public string? BackgroundColor { get; set; }
        public string? BorderStyle { get; set; }
        public string? BorderColor { get; set; }
        public bool ShowBorder { get; set; }
        public string? Content { get; set; }

        // Include columns for bulk create/update
        public List<TableColumnBindingModel> Columns { get; set; } = new();
    }
}
