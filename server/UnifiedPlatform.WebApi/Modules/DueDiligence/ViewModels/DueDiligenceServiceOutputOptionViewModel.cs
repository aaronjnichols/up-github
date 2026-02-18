namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceServiceOutputOptionViewModel
    {
        public int Id { get; set; }
        public int ServiceOutputId { get; set; }
        public required string TypeCode { get; set; }
        public required string Code { get; set; }
        public required string Name { get; set; }
        public required string DefaultValue { get; set; }
        public bool IsActive { get; set; }
        public long CreatedUtc { get; set; }
        public required string CreatedBy { get; set; }
        public long ModifiedUtc { get; set; }
        public required string ModifiedBy { get; set; }
    }
}
