namespace UnifiedPlatform.ProjectLocator.Common.ViewModels
{
    public class IndexServerBindingModel
    {
        public int? Id { get; set; }
        public required string Name { get; set; }

        public string Description { get; set; } = string.Empty;

        public required string Url { get; set; }
        public required bool IsEnabled { get; set; }
    }

    public class IndexServerViewModel
    {
        public int Id { get; set; }

        public required string Name { get; set; }

        public required string Description { get; set; } = string.Empty;

        public required string Url { get; set; }

        public long CreatedUtc { get; set; }

        public required string CreatedBy { get; set; }

        public long ModifiedUtc { get; set; }

        public required string ModifiedBy { get; set; }
        public required bool IsEnabled { get; set; }
    }

    public class IndexServerExpandedViewModel : IndexServerViewModel
    {
        public IEnumerable<ServerFolderExpandedViewModel> ServerFolders { get; set; } = new List<ServerFolderExpandedViewModel>();
    }
}
