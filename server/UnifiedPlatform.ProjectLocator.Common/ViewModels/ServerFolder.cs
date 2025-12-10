namespace UnifiedPlatform.ProjectLocator.Common.ViewModels
{
    public class ServerFolderBindingModel
    {
        public int? Id { get; set; }

        public int ServerId { get; set; }

        public int IndexServerId { get; set; }

        public required string AbsolutePath { get; set; }

        public required string IndexName { get; set; }

        public required string PathAlias { get; set; }

        public int MinutesBetweenScans { get; set; }

        public bool IsEnabled { get; set; }
    }

    public class ServerFolderViewModel : ServerFolderBindingModel
    {
        public long? LastScanStartedUtc { get; set; }

        public long? LastScanFinishedUtc { get; set; }

        public long CreatedUtc { get; set; }

        public string? CreatedBy { get; set; }

        public long ModifiedUtc { get; set; }

        public string? ModifiedBy { get; set; }

        public IndexServerViewModel? IndexServer { get; set; }
    }

    public class ServerFolderExpandedViewModel : ServerFolderViewModel
    {
        public ServerViewModel? Server { get; set; }
    }
}
