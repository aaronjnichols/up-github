namespace UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels
{
    public class ScheduleConfig
    {
        public required string Type { get; set; }

        public int[]? DaysOfWeek { get; set; }

        public int? DayOfMonth { get; set; }

        public required int Hour { get; set; }

        public required int Minute { get; set; }
    }
}
