namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class CardTypeViewModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
        public bool IsMetric { get; set; }
        public string? Content { get; set; }
    }
}
