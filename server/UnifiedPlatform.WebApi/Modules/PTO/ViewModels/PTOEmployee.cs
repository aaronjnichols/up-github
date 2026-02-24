using System.ComponentModel.DataAnnotations.Schema;

namespace UnifiedPlatform.WebApi.Modules.PTO.ViewModels
{
    public class PTOEmployeesViewModel
    {
        public required string EmployeeNumber { get; set; }
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
    }

    public class PTOEmployee : PTOEmployeesViewModel
    {
        public required string Email { get; set; }
        public required string SupervisorNumber { get; set; }
        public required string SupervisorFirstName { get; set; }
        public required string SupervisorLastName { get; set; }
        public required string Status { get; set; }
        public required string Office { get; set; }
        public float PTOAccrualRate { get; set; }
        public float PTOBalance { get; set; }
        public float YTDPTOTaken { get; set; }
        public float YTDPTOStandard { get; set; }
        public float YTDPTOOther { get; set; }
        public float YTDHolidaysTaken { get; set; }
        public float PTOTaken3Months { get; set; }
        public float UtilizationTarget { get; set; }
        public float UtilizationActual { get; set; }
        public float UtilizationDelta { get; set; }
        public float PTOPercentOfStandard { get; set; }

        [NotMapped]
        public float PTOScheduled { get; set; }
        [NotMapped]
        public float PTOUsedAndScheduled => PTOScheduled + YTDPTOTaken;

        public class PTOEmployeeIdsRequestViewModel
        {
            public required string[] Ids { get; set; } = [];
            public string Scope { get; set; } = "self";
        }

        public string NameToString()
        {
            return string.Concat(FirstName, " ", LastName);
        }
    }
}
