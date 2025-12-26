namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class CategoryViewModel
    {
        public int Id { get; set; }
        public required string ApplicationCode { get; set; }
        public string Name { get; set; } = null!;
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
