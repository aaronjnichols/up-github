namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels
{
    public class ProjectViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public string CurrentUserRole { get; set; } = string.Empty;
        public int TaskCount { get; set; }
        public int CompletedTaskCount { get; set; }
        public bool IsArchived { get; set; }
        public bool SubTasksEnabled { get; set; }
        public bool SubTaskAssigneesEnabled { get; set; } = true;
        public List<ProjectMemberViewModel> Members { get; set; } = [];
        public List<TagViewModel> Tags { get; set; } = [];
        public int? SortOrder { get; set; }
    }

    public class ProjectMemberViewModel
    {
        public int? Id { get; set; }
        public UserInfoViewModel User { get; set; } = new();
        public string Role { get; set; } = "User";
        public long CreatedUtc { get; set; }
    }
}
