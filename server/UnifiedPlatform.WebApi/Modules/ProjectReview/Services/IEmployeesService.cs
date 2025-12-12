using UnifiedPlatform.WebApi.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.ProjectReview.Services
{
    public interface IEmployeesService
    {
        Task<Employee?> GetEmployeeFromUsernameOrEmployeeNumber(string usernameOrEmployeeNumber);
        Task<List<Employee>> GetProjectManagersUnderProjectManager(Employee employee);
        Task<bool> IsEmployeeAdmin(Employee employee);
    }
}
