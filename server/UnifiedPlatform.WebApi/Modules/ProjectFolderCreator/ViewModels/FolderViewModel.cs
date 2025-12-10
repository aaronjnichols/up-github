namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels
{
    public class FolderViewModel
    {
        public int Id { get; set; }
        public int StandardId { get; set; }
        public int? ParentFolderId { get; set; }
        public required string Name { get; set; }
    }

    public class FolderDetailViewModel
    {
        public int Id { get; set; }
        public int StandardId { get; set; }
        public required string StandardName { get; set; }
        public int? ParentFolderId { get; set; }
        public string? ParentFolderName { get; set; }
        public required string Name { get; set; }
        public List<FolderViewModel> ChildFolders { get; set; } = new();
        public List<FileViewModel> Files { get; set; } = new();
    }

    public class CreateFolderRequest
    {
        public int StandardId { get; set; }
        public int? ParentFolderId { get; set; }
        public required string Name { get; set; }
    }

    public class UpdateFolderRequest
    {
        public int? ParentFolderId { get; set; }
        public required string Name { get; set; }
    }
}
