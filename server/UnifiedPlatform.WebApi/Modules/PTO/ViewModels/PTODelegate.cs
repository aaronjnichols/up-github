using System.ComponentModel.DataAnnotations.Schema;

namespace UnifiedPlatform.WebApi.Modules.PTO.ViewModels
{
    public class PTODelegate
    {
        public int Id { get; set; }
        public required string EmployeeNumber { get; set; }
        public required string SupervisorNumber { get; set; }
        [Obsolete("Use CreatedDateMs instead. This property exists for backward compatibility with existing database records.")]
        public DateTime CreatedDate { get; set; }
        public long? CreatedDateMs { get; set; }
        public required string CreatedBy { get; set; }
        public bool IsCalendar { get; set; } // delegated supervisor access to view calendar
        public bool IsNotified { get; set; } // delegated supervisor in notifications

        [NotMapped]
        public string? EmployeeName { get; set; }
        [NotMapped]
        public string? SupervisorName { get; set; }
    }
}
