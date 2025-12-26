namespace UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels
{
    public class ValueTypeViewModel
    {
        public int Id { get; set; }
        public string TypeCode { get; set; } = null!;
        public string TypeName { get; set; } = null!;
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = null!;
    }
}
