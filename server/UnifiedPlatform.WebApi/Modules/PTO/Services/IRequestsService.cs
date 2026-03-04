using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models.PTOSchema;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO.Services
{
    public interface IRequestsService
    {
        Task<Result<PTORequestViewModel>> GetRequestByIdAsync(int id);

        /// <summary>
        /// Retrieves all approved PTO requests that have not yet started or completed.
        /// </summary>
        Task<Result<IEnumerable<PTORequestViewModel>>> GetAllUpcomingEmployeesRequestsAsync(string[] employees);

        /// <summary>
        /// Retrieves approved, upcoming PTO for one or more employees. Filters by Start Date for PTO that has not yet expired.
        /// </summary>
        /// <param name="employees"></param>
        /// <returns></returns>
        Task<Result<IEnumerable<PTORequestViewModel>>> GetApprovedUpcomingEmployeesRequestsAsync(string[] employees);

        /// <summary>
        /// Retrieves pending, upcoming PTO for one or more employees. Filters by Start Date for PTO that has not yet expired.
        /// </summary>
        /// <param name="employees"></param>
        /// <returns></returns>
        Task<Result<IEnumerable<PTORequestViewModel>>> GetPendingUpcomingEmployeesRequestsAsync(string[] employees);
        Task<Result<IEnumerable<PTOHistory>>> GetPTOUsedYTDsAsync(string[] employees);
        Task<Result<PtoRequest>> AddRequestAsync(PtoRequest request);
        Task<Result> UpdateRequestAsync(PTORequestViewModel oldRequest, PTORequestViewModel newRequest);
        Task<Result> ApproveRequestAsync(PTORequestViewModel request, string approvedBy, string approvedNotes);
        Task<Result> DenyRequestAsync(PTORequestViewModel request, string deletedBy, string deletedNotes);
        Task<Result<bool>> CanUserAccessRequestAsync(PTORequestViewModel request, string username);
        Task<Result<bool>> CanUserAccessTeamRequestAsync(PTORequestViewModel request, string username);
        Task<Result<bool>> CanDirectorAccessEmployeesAsync(IEnumerable<string> employeeNumbers, string username);
        Task<Result<bool>> CanUserAccessHistoryAsync(PTOHistory history, string username);
        Task<Result<bool>> CanUserAccessTeamHistoryAsync(PTOHistory history, string username);
        Task<Result> AddAttachmentToRequestAsync(int ptoRequestId, int fileAttachmentId);
        Task<Result> RemoveAttachmentFromRequestAsync(int ptoRequestId, int fileAttachmentId);

        /// <summary>
        /// Get PTO request attachments by request id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        Task<Result<IEnumerable<FileAttachmentViewModel>>> GetAttachmentsByRequestIdAsync(int id);

        /// <summary>
        /// Get PTO request id by attachment id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        Task<Result<int>> GetRequestByAttachmentIdAsync(int id);

        Task<Result<bool>> CheckForAttachmentsAsync(int id);
        Task<Result<IEnumerable<PtoHoliday>>> GetHolidaysAsync();
        Task<Result<HashSet<DateTime>>> GetHolidaysAsDateTimeAsync();
        Task<Result<float>> CalculateWorkHoursAsync(long startDateUnixMs, long endDateUnixMs, HashSet<DateTime> holidays);
        long RoundToNearestHalfHour(long dateTimeUnixMs);
        Task<Result> AddEventToRequestAsync(string eventId, int ptoRequestId);
        Task<Result> RemoveEventFromRequestAsync(string eventId, int ptoRequestId);
        Task<Result<string>> GetEventIdByRequestIdAsync(int id);

        /// <summary>
        /// Determines if the start and end dates are the same day
        /// </summary>
        /// <param name="startDate">The Start Date</param>
        /// <param name="endDate">The End Date</param>
        bool IsEventAllDay(DateTimeOffset startDate, DateTimeOffset endDate);
    }
}
