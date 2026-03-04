namespace UnifiedPlatform.Common.Models
{
    public class CalendarEvent
    {
        public required string Title { get; set; }
        public required DateTimeOffset StartDate { get; set; }
        public required DateTimeOffset EndDate { get; set; }
        public bool IsAllDay { get; set; }
        public string? Location { get; set; }
        public string? Description { get; set; }
        public List<string>? Attendees { get; set; }
        public CalendarEventShowAs ShowAs { get; set; }
    }

    public enum CalendarEventShowAs
    {
        Free,
        Tentative,
        Busy,
        OutOfOffice
    }
}
