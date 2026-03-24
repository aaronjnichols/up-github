using System.Text.Json;

namespace UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels
{
    public class EmailSubscriptionViewModel
    {
        public required int Id { get; set; }
        public required string ModuleCode { get; set; }
        public required string Subject { get; set; }
        public required JsonElement FilterConfig { get; set; }
        public required string FilterConfigJson { get; set; }
        public required string SubscriberDisplayName { get; set; }
        public required bool IsActive { get; set; }
        public required int RollingWindowDays { get; set; }
        public required string TimeZoneId { get; set; }
        public required ScheduleConfig Schedule { get; set; }
        public long? LastExecutionUtc { get; set; }
        public long? NextExecutionUtc { get; set; }
        public string? LastErrorMessage { get; set; }
        public required int ConsecutiveFailures { get; set; }
        public required long CreatedUtc { get; set; }
        public required long ModifiedUtc { get; set; }
    }
}
