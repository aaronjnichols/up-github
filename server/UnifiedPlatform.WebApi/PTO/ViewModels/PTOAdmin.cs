namespace UnifiedPlatform.WebApi.PTO.ViewModels
{
    public class PTOAdmin
    {
        public int Id { get; set; }
        public required string EmployeeNumber { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsAdminAsst { get; set; }
    }
}
