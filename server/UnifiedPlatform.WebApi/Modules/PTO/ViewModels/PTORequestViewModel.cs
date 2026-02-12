using System.ComponentModel.DataAnnotations;

namespace UnifiedPlatform.WebApi.Modules.PTO.ViewModels
{
    public class PTORequestViewModel
    {
        public int Id { get; set; }
        public required string EmployeeNumber { get; set; }

        [MaxLength(50)]
        public required string FirstName { get; set; }
        [MaxLength(50)]
        public required string LastName { get; set; }
        public required string SupervisorNumber { get; set; }

        [MaxLength(50)]
        public required string SupervisorFirstName { get; set; }
        [MaxLength(50)]
        public required string SupervisorLastName { get; set; }
        public long RequestDate { get; set; }
        public long StartDate { get; set; }
        public long EndDate { get; set; }
        public float TotalHours { get; set; }
        public string? EmployeeNotes { get; set; }
        public bool IsApproved { get; set; }

        [MaxLength(50)]
        public required string ApprovedBy { get; set; }
        public long? ApprovedDate { get; set; }
        public string? ApprovedNotes { get; set; }
        public bool IsDeleted { get; set; }
        public required string DeletedBy { get; set; }
        public long? DeletedDate { get; set; }
        public string? DeletedNotes { get; set; }

        public string NameToString()
        {
            return string.Concat(FirstName, " ", LastName);
        }

        public string SupervisorNameToString()
        {
            return string.Concat(SupervisorFirstName, " ", SupervisorLastName);
        }
    }
}
