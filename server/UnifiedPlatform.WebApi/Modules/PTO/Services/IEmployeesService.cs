using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO.Services
{
    public interface IEmployeesService
    {
        Task<IEnumerable<PTOEmployee>> GetEmployeesAsync();
        Task<PTOEmployee?> GetEmployeeByIdOrUsernameAsync(string idOrUsername);
        Task<IEnumerable<PTOEmployee>> GetEmployeesByIdAsync(List<string> employees);
        Task<bool> EmployeeIsDirectorAsync(string empNo);
        Task<IEnumerable<PTOEmployee>> GetDirectlySupervisedEmployeesAsync(string supNo);
        Task<IEnumerable<PTOEmployee>> GetEmployeesUnderSupervisorAsync(string supNo);
        Task<IEnumerable<PTODelegate>> GetDelegatesAsync();
        Task<IEnumerable<PTOEmployee>> GetDelegatesByIdAsync(int id);
        Task<IEnumerable<PTOEmployee>> GetDelegatesByIdForCalendarAsync(int id);
        Task AddDelegateAsync(PTODelegate dg);
        Task DeleteDelegateAsync(int id);
    }
}
