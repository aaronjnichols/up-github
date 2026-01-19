namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceServiceViewModel
    {
        public int Id { get; set; }
        public required string Code { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public bool IsActive { get; set; }
        public long CreatedUtc { get; set; }
        public required string CreatedBy { get; set; }
        public long ModifiedUtc { get; set; }
        public required string ModifiedBy { get; set; }
        public DueDiligenceServiceOptionViewModel[] Options { get; set; } = [];
        public DueDiligenceServiceOutputViewModel[] Outputs { get; set; } = [];
        public DueDiligenceServiceOutputOptionViewModel[] OutputOptions { get; set; } = [];
    }
}
