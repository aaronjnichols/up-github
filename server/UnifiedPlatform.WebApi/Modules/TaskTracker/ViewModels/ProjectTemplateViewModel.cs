namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels
{
    public class ProjectTemplateViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = null!;
        public string CurrentUserRole { get; set; } = "User";
        public List<ProjectTemplateMemberViewModel> Members { get; set; } = new();
        public List<ProjectTemplateTaskViewModel> Tasks { get; set; } = new();
        public List<CustomFieldDefinitionViewModel> CustomFields { get; set; } = new();
        public List<TaskListColumnViewModel> Columns { get; set; } = new();
        public List<StatusDefinitionViewModel> Statuses { get; set; } = new();
    }

    public class ProjectTemplateMemberViewModel
    {
        public int Id { get; set; }
        public UserInfoViewModel User { get; set; } = null!;
        public string Role { get; set; } = "User";
        public long CreatedUtc { get; set; }
    }

    public class ProjectTemplateTaskViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public string Priority { get; set; } = null!;
        public string Status { get; set; } = null!;
        public int? RelativeDueDateDays { get; set; }
        public List<string> Tags { get; set; } = new();
        public List<TaskCustomFieldValueViewModel> CustomFieldValues { get; set; } = new();
    }

    public class CreateTemplateRequest
    {
        public int ProjectId { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public List<int>? TaskIds { get; set; }
    }

    public class UpdateTemplateRequest
    {
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public List<CustomFieldDefinitionViewModel>? CustomFields { get; set; }
        public List<TaskListColumnViewModel>? Columns { get; set; }
        public List<StatusDefinitionViewModel>? Statuses { get; set; }
    }
}
