namespace UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels
{
    public class FlattenedOrgCode
    {
        public required string Code { get; set; }
        public string? ParentCode { get; set; }
        public required string FullCode { get; set; }
        public required string Name { get; set; }
        public required string FullName { get; set; }
        public required int Level { get; set; }
        public required string LevelLabel { get; set; }
        public required string Status { get; set; }
    }
}
