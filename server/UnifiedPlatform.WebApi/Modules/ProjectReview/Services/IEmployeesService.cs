using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public interface IEmployeesService
    {
        Task<Employee?> GetEmployeeFromUsernameOrEmployeeNumber(string usernameOrEmployeeNumber);
        Task<List<Employee>> GetProjectManagersUnderProjectManager(Employee employee);
        Task<List<Employee>> GetEmployeesUnderProjectManager(string employeeNumber);
        Task<bool> IsEmployeeAdmin(Employee employee);
    }
}
