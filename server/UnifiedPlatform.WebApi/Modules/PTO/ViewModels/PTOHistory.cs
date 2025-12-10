using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UnifiedPlatform.WebApi.Modules.PTO.ViewModels
{
    public class PTOHistory
    {
        public required string Id { get; set; }
        public required string EmployeeNumber { get; set; }

        [MaxLength(50)]
        public required string FirstName { get; set; }
        [MaxLength(50)]
        public required string LastName { get; set; }
        public required string Email { get; set; }
        public float PTOStandard { get; set; }
        public float PTOOther { get; set; }
        public DateTime TransactionDate { get; set; }
        [NotMapped]
        public long TransactionDateUnix => new DateTimeOffset(TransactionDate, TimeSpan.Zero).ToUnixTimeMilliseconds();
        public required string TimesheetComment { get; set; }

        public string NameToString()
        {
            return string.Concat(FirstName, " ", LastName);
        }
    }
}

