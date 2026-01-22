using UnifiedPlatform.Common.Results;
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

        public async Task<Result<bool>> SetCurrentEmployee(string employeeNumber)
        {
            if (string.IsNullOrWhiteSpace(employeeNumber))
                return Result.Failure<bool>(Error.Validation("Employee number is required."));

            if (_currentEmployee?.EmployeeNumber == employeeNumber)
                return Result.Success(true);

            var currentUsername = _currentUserService.GetCurrentUser();

            if (string.IsNullOrWhiteSpace(currentUsername) || currentUsername == _currentUserService.UnknownUserName)
                return Result.Failure<bool>(Error.Unauthorized("Current user is not authenticated."));

            var currentEmployeeResult = await _employeesService.GetEmployeeFromUsernameOrEmployeeNumber(currentUsername);

            if (currentEmployeeResult.IsFailure)
                return Result.Failure<bool>(currentEmployeeResult.Error);

            var currentEmployee = currentEmployeeResult.Value;

            if (currentEmployee.EmployeeNumber == employeeNumber)
            {
                _currentEmployee = currentEmployee;
                return Result.Success(true);
            }

            var employeeToSetResult = await _employeesService.GetEmployeeFromUsernameOrEmployeeNumber(employeeNumber);

            if (employeeToSetResult.IsFailure)
                return Result.Failure<bool>(employeeToSetResult.Error);

            var employeeToSet = employeeToSetResult.Value;

            var isAdminResult = await _employeesService.IsEmployeeAdmin(currentEmployee);

            if (isAdminResult.IsSuccess && isAdminResult.Value)
            {
                _currentEmployee = employeeToSet;
                return Result.Success(true);
            }

            var projectManagersResult = await _employeesService.GetProjectManagersUnderProjectManager(currentEmployee.EmployeeNumber);

            if (projectManagersResult.IsFailure)
                return Result.Failure<bool>(projectManagersResult.Error);

            if (projectManagersResult.Value.Any(pm => pm.EmployeeNumber == employeeNumber))
            {
                _currentEmployee = employeeToSet;
                return Result.Success(true);
            }

            return Result.Failure<bool>(Error.Forbidden("User does not have permission to access this employee context."));
        }

        public async Task<Result<List<Employee>>> GetProjectManagers()
        {
            var employeeResult = await GetCurrentEmployee();

            if (employeeResult.IsFailure)
                return Result.Failure<List<Employee>>(employeeResult.Error);

            return await _employeesService.GetProjectManagersUnderProjectManager(employeeResult.Value.EmployeeNumber);
        }

        private async Task<Result<Employee>> GetCurrentEmployee()
        {
            if (_currentEmployee is not null)
                return Result.Success(_currentEmployee);

            var currentUsername = _currentUserService.GetCurrentUser();

            if (string.IsNullOrWhiteSpace(currentUsername) || currentUsername == _currentUserService.UnknownUserName)
                return Result.Failure<Employee>(Error.Unauthorized("Current user is not authenticated."));

            var currentEmployeeResult = await _employeesService.GetEmployeeFromUsernameOrEmployeeNumber(currentUsername);

            if (currentEmployeeResult.IsFailure)
                return Result.Failure<Employee>(currentEmployeeResult.Error);

            _currentEmployee = currentEmployeeResult.Value;

            return Result.Success(_currentEmployee);
        }
    }
}
