using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO.Services
{
    public interface IEmployeesService
    {
        Task<Result<IEnumerable<PTOEmployeesViewModel>>> GetEmployeesAsync();
        Task<Result<PTOEmployee>> GetEmployeeByIdOrUsernameAsync(string idOrUsername);
        Task<Result<IEnumerable<PTOEmployee>>> GetEmployeesByIdAsync(List<string> employees);
        Task<Result<bool>> EmployeeIsDirectorAsync(string empNo);
        Task<Result<IEnumerable<PTOEmployee>>> GetDirectlySupervisedEmployeesAsync(string supNo);
        Task<Result<IEnumerable<PTOEmployee>>> GetIndirectlySupervisedEmployeesAsync(string supNo);
        Task<Result<IEnumerable<PTOEmployee>>> GetEmployeesUnderSupervisorAsync(string supNo);
        Task<Result<IEnumerable<string>>> GetAssociationSupervisorNumbersAsync(string employeeNumber);
        Task<Result<IEnumerable<PTODelegate>>> GetDelegatesAsync();
        Task<Result<IEnumerable<PTOEmployee>>> GetDelegatesByIdAsync(int id);
        Task<Result<IEnumerable<PTOEmployee>>> GetDelegatesByIdForCalendarAsync(int id);
        Task<Result> AddDelegateAsync(PTODelegate dg);
        Task<Result> DeleteDelegateAsync(int id);
    }
}
