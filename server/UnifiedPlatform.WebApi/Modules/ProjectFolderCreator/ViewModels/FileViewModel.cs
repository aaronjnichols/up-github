namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels
{
    public class FileViewModel
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public int StandardId { get; set; }
        public int? FolderId { get; set; }
    }

    public class CreateFileRequest
    {
        public required string Name { get; set; }
        public int StandardId { get; set; }
        public int? FolderId { get; set; }
    }

    public class UpdateFileRequest
    {
        public required string Name { get; set; }
        public int StandardId { get; set; }
        public int? FolderId { get; set; }
    }
}
