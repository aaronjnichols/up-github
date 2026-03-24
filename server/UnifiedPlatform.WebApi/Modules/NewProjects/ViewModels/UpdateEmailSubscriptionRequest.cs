using System.Text.Json;

namespace UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels
{
    public class UpdateEmailSubscriptionRequest
    {
        public required string Subject { get; set; }

        public required JsonElement FilterConfig { get; set; }

        public required ScheduleConfig Schedule { get; set; }

        public required string TimeZoneId { get; set; }

        public required int RollingWindowDays { get; set; }

        public required bool IsActive { get; set; }
    }
}
