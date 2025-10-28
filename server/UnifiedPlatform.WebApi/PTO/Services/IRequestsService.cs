using UnifiedPlatform.WebApi.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.PTO.Services
{
    public interface IRequestsService
    {
        Task<PTORequest> GetRequestByIdAsync(int id);
        Task<IEnumerable<PTORequest>> GetAllScheduledRequestsAsync();
        Task<PTORequest> GetLastRequestByEmployeeAsync(string empNo);
        Task<IEnumerable<PTORequest>> GetApprovedUpcomingEmployeeRequestsAsync(string empNo);
        Task<IEnumerable<PTORequest>> GetPendingUpcomingEmployeeRequestsAsync(string empNo);
        Task<IEnumerable<PTORequest>> GetApprovedUpcomingEmployeesRequestsAsync(string[] employees);
        Task<IEnumerable<PTORequest>> GetPendingUpcomingEmployeesRequestsAsync(string[] employees);
        Task<IEnumerable<PTOHistory>> GetPTOUsedYTDAsync(string empNo);
        Task<IEnumerable<PTOHistory>> GetPTOUsedYTDsAsync(string[] employees);
        Task AddRequestAsync(PTORequest request);
        Task UpdateRequestAsync(PTORequest request, PTORequest oldRequest);
        Task ApproveRequestAsync(PTORequest request, string approvedBy, string approvedNotes);
        Task DenyRequestAsync(PTORequest request, string deletedNotes);
        Task DeleteRequestAsync(int id);
        Task<IEnumerable<PTOHoliday>> GetHolidaysAsync();
        Task<HashSet<DateTime>> GetHolidaysAsDateTimeAsync();
        float CalculateWorkHours(DateTime startDate, DateTime endDate, HashSet<DateTime> holidays);
        DateTime RoundToNearestHalfHour(DateTime dateTime);
        byte[] GenerateICSFile(PTORequest request, string email);
    }
}
