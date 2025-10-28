using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UnifiedPlatform.WebApi.PTO.ViewModels
{
    public class PTORequest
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
        public DateTime RequestDate { get; set; }
        [NotMapped]
        public long RequestDateUnix => new DateTimeOffset(RequestDate, TimeSpan.Zero).ToUnixTimeMilliseconds();
        public DateTime StartDate { get; set; }
        [NotMapped]
        public long StartDateUnix => new DateTimeOffset(StartDate, TimeSpan.Zero).ToUnixTimeMilliseconds();
        public DateTime EndDate { get; set; }
        [NotMapped]
        public long EndDateUnix => new DateTimeOffset(EndDate, TimeSpan.Zero).ToUnixTimeMilliseconds();
        public float TotalHours { get; set; }
        public string? EmployeeNotes { get; set; }
        public bool IsApproved { get; set; }

        [MaxLength(50)]
        public required string ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        [NotMapped]
        public long? ApprovedDateUnix => ApprovedDate.HasValue ? new DateTimeOffset(ApprovedDate.Value, TimeSpan.Zero).ToUnixTimeMilliseconds() : null;
        public string? ApprovedNotes { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedDate { get; set; }
        [NotMapped]
        public long? DeletedDateUnix => DeletedDate.HasValue ? new DateTimeOffset(DeletedDate.Value, TimeSpan.Zero).ToUnixTimeMilliseconds() : null;
        public string? DeletedNotes { get; set; }

        public string? FileName { get; set; }
        public byte[]? FileData { get; set; }
        public string? FileType { get; set; }
        [NotMapped]
        public IFormFile? Attachment { get; set; }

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
