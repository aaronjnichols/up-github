namespace UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels
{
    public class Employee
    {
        public required string EmployeeNumber { get; set; }
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string Company { get; set; }
        public required string Email { get; set; }
        public required string SupervisorEmployeeNumber { get; set; }
        public required string SupervisorFirstName { get; set; }
        public required string SupervisorLastName { get; set; }
    }
}
