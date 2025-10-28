namespace UnifiedPlatform.WebApi.PTO.ViewModels
{
    public class PTOCalendar
    {
        public required IEnumerable<PTORequest> Requests { get; set; }
        public required IEnumerable<PTOHistory> Histories { get; set; }
        public required IEnumerable<PTOHoliday> Holidays { get; set; }
    }
}
