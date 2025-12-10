namespace UnifiedPlatform.ProjectLocator.Common.ViewModels
{
    public class ServerBindingModel
    {
        public int? Id { get; set; }

        public required string Name { get; set; }

        public required string Description { get; set; } = string.Empty;
    }

    public class ServerViewModel
    {
        public int Id { get; set; }

        public required string Name { get; set; }

        public required string Description { get; set; } = string.Empty;

        public long CreatedUtc { get; set; }

        public required string CreatedBy { get; set; }

        public long ModifiedUtc { get; set; }

        public required string ModifiedBy { get; set; }

        public List<ServerFolderViewModel> ServerFolders { get; set; } = new List<ServerFolderViewModel>();
    }
}
