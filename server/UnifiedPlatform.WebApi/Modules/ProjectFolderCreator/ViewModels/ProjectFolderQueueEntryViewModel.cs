namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels
{
    public class ProjectFolderQueueEntryViewModel
    {
        public int Id { get; set; }

        public int StandardId { get; set; }

        public string OfficeName { get; set; } = null!;

        public string ServerName { get; set; } = null!;

        public string BaseDirectory { get; set; } = null!;

        public string ProjectNumber { get; set; } = null!;

        public string ProjectName { get; set; } = null!;

        public string? ParentFolderName { get; set; }

        public string? ScriptPath { get; set; }

        public bool IsCompleted { get; set; }

        public bool IsErrored { get; set; }

        public long CreatedUtc { get; set; }

        public string CreatedBy { get; set; } = null!;

        public long ModifiedUtc { get; set; }

        public string ModifiedBy { get; set; } = null!;
    }
}
