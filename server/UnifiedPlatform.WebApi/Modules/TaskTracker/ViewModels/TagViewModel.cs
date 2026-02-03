namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels
{
    public class TagViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Color { get; set; }
        public UserInfoViewModel? Owner { get; set; }
        public int? ProjectId { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }
}
