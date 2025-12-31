using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Security
{
    public class UserContext : IUserContext
    {
        private readonly IEmployeesService _employeesService;
        private readonly ICurrentUserService _currentUserService;

        private Employee? _currentEmployee;

        public UserContext(
            IEmployeesService employeesService,
            ICurrentUserService currentUserService
        )
        {
            _employeesService = employeesService;
            _currentUserService = currentUserService;
        }

        public async Task<bool> SetCurrentEmployee(string employeeNumber)
        {
            if (string.IsNullOrWhiteSpace(employeeNumber))
                return false;

            if (_currentEmployee?.EmployeeNumber == employeeNumber)
                return true;

            var currentUsername = _currentUserService.GetCurrentUser();

            if (string.IsNullOrWhiteSpace(currentUsername) || currentUsername == _currentUserService.UnknownUserName)
                return false;

            var currentEmployee = await _employeesService.GetEmployeeFromUsernameOrEmployeeNumber(currentUsername);

            if (currentEmployee == null)
                return false;

            if (currentEmployee.EmployeeNumber == employeeNumber)
            {
                _currentEmployee = currentEmployee;
                return true;
            }

            var employeeToSet = await _employeesService.GetEmployeeFromUsernameOrEmployeeNumber(employeeNumber);

            if (employeeToSet == null)
                return false;

            var isAdmin = await _employeesService.IsEmployeeAdmin(currentEmployee);

            if (isAdmin)
            {
                _currentEmployee = employeeToSet;
                return true;
            }

            var projectManagers = await _employeesService.GetProjectManagersUnderProjectManager(currentEmployee);

            if (projectManagers.Any(pm => pm.EmployeeNumber == employeeNumber))
            {
                _currentEmployee = employeeToSet;
                return true;
            }

            return false;
        }

        public async Task<List<Employee>> GetProjectManagers()
        {
            var results = new List<Employee>();
            var employee = await GetCurrentEmployee();

            if (employee == null)
                return results;

            return await _employeesService.GetProjectManagersUnderProjectManager(employee);
        }

        private async Task<Employee?> GetCurrentEmployee()
        {
            if (_currentEmployee != null)
                return _currentEmployee;

            var currentUsername = _currentUserService.GetCurrentUser();

            if (string.IsNullOrWhiteSpace(currentUsername) || currentUsername == _currentUserService.UnknownUserName)
                return null;

            _currentEmployee = await _employeesService.GetEmployeeFromUsernameOrEmployeeNumber(currentUsername);

            return _currentEmployee;
        }

    }
}
