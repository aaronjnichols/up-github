using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public interface IEmployeesService
    {
        Task<Result<Employee>> GetEmployeeFromUsernameOrEmployeeNumber(string usernameOrEmployeeNumber);
        Task<Result<List<Employee>>> GetProjectManagersUnderProjectManager(string employeeNumber);
        Task<Result<List<Employee>>> GetEmployeesUnderProjectManager(string employeeNumber);
        Task<Result<bool>> IsEmployeeAdmin(Employee employee);
    }
}
