namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels
{
    public class CreateProjectFolderRequest
    {
        public int ServerId { get; set; }
        public int StandardId { get; set; }
        public required string ProjectNumber { get; set; }
        public string? ProjectName { get; set; }
        public string? ParentFolderName { get; set; }
    }
}
