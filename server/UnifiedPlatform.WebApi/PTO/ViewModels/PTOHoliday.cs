using System.ComponentModel.DataAnnotations;

namespace UnifiedPlatform.WebApi.PTO.ViewModels
{
    public class PTOHoliday
    {
        public required string HolidayID { get; set; }

        [MaxLength(50)]
        public required string Description { get; set; }
        public DateTime HolidayDate { get; set; }
        public required string Type { get; set; }
        public required string Company { get; set; }
    }
}
