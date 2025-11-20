using UnifiedPlatform.WebApi.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.PTO.Services
{
    public interface IEmployeesService
    {
        Task<IEnumerable<PTOEmployee>> GetEmployeesAsync();
        Task<PTOEmployee?> GetEmployeeByIdOrUsernameAsync(string idOrUsername);
        Task<IEnumerable<PTOEmployee>> GetEmployeesByIdAsync(List<string> employees);
        Task<bool> EmployeeIsAdminAsync(string empNo);
        Task<bool> EmployeeIsAdminAsstAsync(string empNo);
        Task<bool> EmployeeIsDirectorAsync(string empNo);
        Task<IEnumerable<PTOEmployee>> GetDirectlySupervisedEmployeesAsync(string supNo);
        Task<IEnumerable<PTOEmployee>> GetEmployeesUnderSupervisorAsync(string supNo);
        Task AddAdmin(string empNo);
        Task DeleteAdmin(string empNo);
        Task<IEnumerable<PTODelegate>> GetDelegatesAsync();
        Task<IEnumerable<PTOEmployee>> GetDelegatesByIdAsync(int id);
        Task<IEnumerable<PTOEmployee>> GetDelegatesByIdForCalendarAsync(int id);
        Task AddDelegateAsync(PTODelegate dg);
        Task DeleteDelegateAsync(int id);
    }
}
