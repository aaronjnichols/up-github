using UnifiedPlatform.WebApi.Files.ViewModels;
using UnifiedPlatform.WebApi.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.PTO.Services
{
    public interface IRequestsService
    {
        Task<PTORequest?> GetRequestByIdAsync(int id);

        /// <summary>
        /// Retrieves all approved PTO requests that have not yet started or completed.
        /// </summary>
        Task<IEnumerable<PTORequest>> GetAllScheduledRequestsAsync();

        /// <summary>
        /// Retrieves approved, upcoming PTO for single Employee. Filters by Start Date for PTO that has not yet expired.
        /// </summary>
        /// <param name="empNo"></param>
        Task<IEnumerable<PTORequest>> GetApprovedUpcomingEmployeeRequestsAsync(string empNo);

        /// <summary>
        /// Retrieves pending, upcoming PTO for single Employee. Filters by Start Date for PTO that has not yet expired.
        /// </summary>
        /// <param name="empNo"></param>
        Task<IEnumerable<PTORequest>> GetPendingUpcomingEmployeeRequestsAsync(string empNo);


        /// <summary>
        /// Retrieves approved, upcoming PTO for multiple Employees. Filters by Start Date for PTO that has not yet expired. Excludes self requests.
        /// </summary>
        /// <param name="employees"></param>
        /// <returns></returns>
        Task<IEnumerable<PTORequest>> GetApprovedUpcomingEmployeesRequestsAsync(string[] employees);

        /// <summary>
        /// Retrieves pending, upcoming PTO for multiple Employees. Filters by Start Date for PTO that has not yet expired. Excludes self requests.
        /// </summary>
        /// <param name="employees"></param>
        /// <returns></returns>
        Task<IEnumerable<PTORequest>> GetPendingUpcomingEmployeesRequestsAsync(string[] employees);
        Task<IEnumerable<PTOHistory>> GetPTOUsedYTDAsync(string empNo);
        Task<IEnumerable<PTOHistory>> GetPTOUsedYTDsAsync(string[] employees);
        Task AddRequestAsync(PTORequest request);
        Task UpdateRequestAsync(PTORequest request, PTORequest oldRequest);
        Task ApproveRequestAsync(PTORequest request, string approvedBy, string approvedNotes);
        Task DenyRequestAsync(PTORequest request, string deletedBy, string deletedNotes);
        Task<bool> CanUserAccessRequestAsync(PTORequest request, string username);
        Task<bool> CanUserAccessRequestAsync(PTOHistory history, string username);
        Task AddAttachmentToRequestAsync(int ptoRequestId, int fileAttachmentId);
        Task RemoveAttachmentFromRequestAsync(int ptoRequestId, int fileAttachmentId);

        /// <summary>
        /// Get PTO request attachments by request id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        Task<IEnumerable<FileAttachmentViewModel>> GetAttachmentsByRequestIdAsync(int id);

        /// <summary>
        /// Get PTO request id by attachment id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        Task<int?> GetRequestByAttachmentIdAsync(int id);
        Task<IEnumerable<PTOHoliday>> GetHolidaysAsync();
        Task<HashSet<DateTime>> GetHolidaysAsDateTimeAsync();
        float CalculateWorkHours(DateTime startDate, DateTime endDate, HashSet<DateTime> holidays);
        DateTime RoundToNearestHalfHour(DateTime dateTime);
        Task AddEventToRequestAsync(string eventId, int ptoRequestId);
        Task RemoveEventFromRequestAsync(string eventId, int ptoRequestId);
        Task<string> GetEventIdByRequestIdAsync(int id);
    }
}
