namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels
{
    public class StandardViewModel
    {
        public int Id { get; set; }
        public required string Name { get; set; }
    }

    public class StandardDetailViewModel
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public List<FileViewModel> Files { get; set; } = new();
        public List<FolderViewModel> Folders { get; set; } = new();
        public List<ServerViewModel> Servers { get; set; } = new();
    }

    public class CreateStandardRequest
    {
        public required string Name { get; set; }
    }

    public class UpdateStandardRequest
    {
        public required string Name { get; set; }
    }
}
