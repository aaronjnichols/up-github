using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.PTOSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO.Services
{
    public class RequestsService : IRequestsService
    {
        private readonly string biConnectionString;
        private readonly string visionConnectionString;
        private readonly IEmployeesService _employeesService;
        private readonly IClaimsService _claimsService;
        private readonly ICurrentUserService _currentUserService;
        private readonly UnifiedPlatformDataContext _unifiedPlatformDataContext;
        private readonly string ptoAdmin = "PTO_ADMIN";

        public RequestsService(
            IConfigurationService configurationService,
            IEmployeesService employeesService,
            IClaimsService claimsService,
            ICurrentUserService currentUserService,
            UnifiedPlatformDataContext unifiedPlatformDataContext
        )
        {
            biConnectionString = configurationService.BIConnectionString;
            visionConnectionString = configurationService.VisionConnectionString;
            _employeesService = employeesService;
            _claimsService = claimsService;
            _currentUserService = currentUserService;
            _unifiedPlatformDataContext = unifiedPlatformDataContext;
        }

        #region Requests
        public async Task<PTORequestViewModel?> GetRequestByIdAsync(int id)
        {
            PtoRequest? request = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            return request != null ? MapToPTORequestViewModel(request) : null;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequestViewModel>> GetAllScheduledRequestsAsync()
        {
            var requests = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => x.EndDate > DateTime.UtcNow && x.IsApproved)
                .ToListAsync();

            return requests.Select(x => MapToPTORequestViewModel(x)).ToList();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequestViewModel>> GetApprovedUpcomingEmployeeRequestsAsync(string empNo)
        {
            var requests = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => !x.IsDeleted
                    && x.StartDate >= DateTime.UtcNow
                    && x.EmployeeNumber == empNo
                    && x.IsApproved)
                .ToListAsync();

            return requests.Select(x => MapToPTORequestViewModel(x)).ToList();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequestViewModel>> GetPendingUpcomingEmployeeRequestsAsync(string empNo)
        {
            var requests = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => !x.IsDeleted
                    && x.StartDate >= DateTime.UtcNow
                    && x.EmployeeNumber == empNo
                    && !x.IsApproved)
                .ToListAsync();

            return requests.Select(x => MapToPTORequestViewModel(x)).ToList();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequestViewModel>> GetApprovedUpcomingEmployeesRequestsAsync(string[] employees)
        {
            var requests = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => !x.IsDeleted
                    && x.StartDate >= DateTime.UtcNow
                    && employees.Contains(x.EmployeeNumber)
                    && x.IsApproved)
                .ToListAsync();

            return requests.Select(x => MapToPTORequestViewModel(x)).ToList();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequestViewModel>> GetPendingUpcomingEmployeesRequestsAsync(string[] employees)
        {
            var requests = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => !x.IsDeleted
                    && x.StartDate >= DateTime.UtcNow
                    && employees.Contains(x.EmployeeNumber)
                    && !x.IsApproved)
                .ToListAsync();

            return requests.Select(r => MapToPTORequestViewModel(r)).ToList();
        }

        public async Task<IEnumerable<PTOHistory>> GetPTOUsedYTDAsync(string empNo)
        {
            string sql = """
                         SELECT [EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[Email]
                               ,[TransactionDate]
                               ,[TimesheetComment]
                               ,[PTOHourly]
                               ,[PTOSalary]
                               ,[PTOBereavementAndJury]
                               ,[PTOHoliday]
                               ,[PTOStandard]
                               ,[PTOOther]
                               ,[Id]
                         FROM PTOHistory
                         WHERE EmployeeNumber = @EmployeeNumber
                            AND TransactionDate >= DATEADD(YEAR, -1, GETDATE())
                            AND TransactionDate <= GETDATE()
                         """;

            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTOHistory> histList = await connection.QueryAsync<PTOHistory>(sql, new { EmployeeNumber = empNo });
                return histList;
            }
        }

        public async Task<IEnumerable<PTOHistory>> GetPTOUsedYTDsAsync(string[] employees)
        {
            List<string> empList = employees.ToList();
            string sql = """
                         SELECT [EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[Email]
                               ,[TransactionDate]
                               ,[TimesheetComment]
                               ,[PTOHourly]
                               ,[PTOSalary]
                               ,[PTOBereavementAndJury]
                               ,[PTOHoliday]
                               ,[PTOStandard]
                               ,[PTOOther]
                               ,[Id]
                         FROM PTOHistory
                         WHERE TransactionDate >= DATEADD(YEAR, -1, GETDATE())
                             AND TransactionDate <= GETDATE()
                             AND EmployeeNumber IN @Employees
                         """;

            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTOHistory> histList = await connection.QueryAsync<PTOHistory>(sql, new { Employees = empList });
                return histList;
            }
        }

        public async Task AddRequestAsync(PtoRequest request)
        {
            _unifiedPlatformDataContext.PtoRequests.Add(request);
            await _unifiedPlatformDataContext.SaveChangesAsync();
        }

        public async Task UpdateRequestAsync(PTORequestViewModel oldRequest, PTORequestViewModel newRequest)
        {
            if (!oldRequest.IsApproved && newRequest.IsApproved || !oldRequest.IsDeleted && newRequest.IsDeleted)
                return;

            var request = await _unifiedPlatformDataContext.PtoRequests
                .FirstOrDefaultAsync(r => r.Id == oldRequest.Id);

            if (request == null)
                return;

            request.StartDate = newRequest.StartDate;
            request.EndDate = newRequest.EndDate;
            request.TotalHours = newRequest.TotalHours;
            request.EmployeeNotes = newRequest.EmployeeNotes;
            request.ApprovedNotes = newRequest.ApprovedNotes;
            request.DeletedNotes = newRequest.DeletedNotes;
            request.IsApproved = newRequest.IsApproved;
            request.IsDeleted = newRequest.IsDeleted;

            _unifiedPlatformDataContext.PtoRequests.Update(request);
            await _unifiedPlatformDataContext.SaveChangesAsync();
        }

        public async Task ApproveRequestAsync(PTORequestViewModel request, string approvedBy, string approvedNotes)
        {
            var requestToApprove = await _unifiedPlatformDataContext.PtoRequests
                .FirstOrDefaultAsync(r => r.Id == request.Id);

            if (requestToApprove == null || requestToApprove.IsDeleted)
                return;

            requestToApprove.IsApproved = true;
            requestToApprove.ApprovedDate = DateTime.UtcNow;
            requestToApprove.ApprovedBy = approvedBy;
            requestToApprove.ApprovedNotes = approvedNotes;

            _unifiedPlatformDataContext.PtoRequests.Update(requestToApprove);
            await _unifiedPlatformDataContext.SaveChangesAsync();
        }

        public async Task DenyRequestAsync(PTORequestViewModel request, string deletedBy, string deletedNotes)
        {
            var ptoRequest = await _unifiedPlatformDataContext.PtoRequests
                .FirstOrDefaultAsync(r => r.Id == request.Id);

            if (ptoRequest == null || ptoRequest.IsDeleted) return;

            ptoRequest.IsDeleted = true;
            ptoRequest.DeletedDate = DateTime.UtcNow;
            ptoRequest.DeletedBy = deletedBy;
            ptoRequest.DeletedNotes = deletedNotes;

            _unifiedPlatformDataContext.PtoRequests.Update(ptoRequest);
            await _unifiedPlatformDataContext.SaveChangesAsync();
        }

        public async Task<bool> CanUserAccessRequestAsync(PTORequestViewModel request, string username)
        {
            var currentUser = await _employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUser == null) { return false; }

            bool isAdmin = await _claimsService.HasClaimAsync(username, ptoAdmin);
            if (isAdmin) return true;

            var supervisor = await _employeesService.GetEmployeeByIdOrUsernameAsync(request.SupervisorNumber);

            if (request.EmployeeNumber == currentUser.EmployeeNumber ||
                request.SupervisorNumber == currentUser.EmployeeNumber ||
                supervisor!.SupervisorNumber == currentUser.EmployeeNumber)
            {
                return true;
            }

            return false;
        }

        public async Task<bool> CanUserAccessRequestAsync(PTOHistory history, string username)
        {
            var currentUser = await _employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUser == null) { return false; }

            bool isAdmin = await _claimsService.HasClaimAsync(username, ptoAdmin);
            if (isAdmin) return true;

            var user = await _employeesService.GetEmployeeByIdOrUsernameAsync(history.EmployeeNumber);
            if (user == null) { return false; }

            var supervisor = await _employeesService.GetEmployeeByIdOrUsernameAsync(user.SupervisorNumber);

            if (history.EmployeeNumber == currentUser.EmployeeNumber ||
                user.SupervisorNumber == currentUser.EmployeeNumber ||
                supervisor!.SupervisorNumber == currentUser.EmployeeNumber)
            {
                return true;
            }

            return false;
        }
        #endregion Requests

        #region Attachments

        public async Task AddAttachmentToRequestAsync(int ptoRequestId, int fileAttachmentId)
        {
            var ptoRequest = await _unifiedPlatformDataContext.PtoRequests
                                                        .FirstAsync(x => x.Id == ptoRequestId);
            var fileAttachment = await _unifiedPlatformDataContext.FileAttachments
                                                        .FirstAsync(x => x.Id == fileAttachmentId);
            ptoRequest.FileAttachments.Add(fileAttachment);
            await _unifiedPlatformDataContext.SaveChangesAsync();
        }

        public async Task RemoveAttachmentFromRequestAsync(int ptoRequestId, int fileAttachmentId)
        {
            var ptoRequest = await _unifiedPlatformDataContext.PtoRequests
                                            .FirstAsync(x => x.Id == ptoRequestId);
            var fileAttachment = await _unifiedPlatformDataContext.FileAttachments
                                                        .FirstAsync(x => x.Id == fileAttachmentId);
            ptoRequest.FileAttachments.Remove(fileAttachment);
            await _unifiedPlatformDataContext.SaveChangesAsync();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<FileAttachmentViewModel>> GetAttachmentsByRequestIdAsync(int id)
        {
            var attachments = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => x.Id == id)
                .Include(x => x.FileAttachments)
                .SelectMany(x => x.FileAttachments)
                .Select(x => new FileAttachmentViewModel
                {
                    Id = x.Id,
                    UniqueId = x.UniqueId,
                    FileName = x.FileName,
                    ContentType = x.ContentType,
                    AzureUri = x.AzureUri
                })
                .ToListAsync();

            return attachments;
        }

        /// <inheritdoc/>
        public async Task<int?> GetRequestByAttachmentIdAsync(int id)
        {
            var ptoRequest = await _unifiedPlatformDataContext.FileAttachments
                .Where(x => x.Id == id)
                .SelectMany(x => x.Ptorequests)
                .FirstOrDefaultAsync();

            return ptoRequest?.Id;
        }

        public async Task<bool> CheckForAttachmentsAsync(int id)
        {
            return await _unifiedPlatformDataContext.FileAttachments.AnyAsync(x => x.Ptorequests.Any(r => r.Id == id));
        }

        #endregion Attachments

        #region Calendar

        public async Task<IEnumerable<PtoHoliday>> GetHolidaysAsync()
        {
            return await _unifiedPlatformDataContext.PtoHolidays.ToListAsync();
        }

        public async Task<HashSet<DateTime>> GetHolidaysAsDateTimeAsync()
        {
            IEnumerable<PtoHoliday> holidays = await GetHolidaysAsync();
            HashSet<DateTime> dtHolidays = new HashSet<DateTime>();

            foreach (PtoHoliday holiday in holidays)
            {
                dtHolidays.Add(new DateTime(holiday.Date.Year, holiday.Date.Month, holiday.Date.Day));
            }

            return dtHolidays;
        }

        public float CalculateWorkHours(DateTime startDate, DateTime endDate, HashSet<DateTime> holidays)
        {
            startDate = startDate.ToLocalTime();
            endDate = endDate.ToLocalTime();
            const int workStartHour = 8;
            const int workEndHour = 17;

            float totalHours = 0;
            DateTime current = startDate.Date;

            if (startDate.Minute != 0 && startDate.Minute != 30) { startDate = RoundToNearestHalfHour(startDate); }
            if (endDate.Minute != 0 && endDate.Minute != 30) { endDate = RoundToNearestHalfHour(startDate); }

            while (current <= endDate.Date)
            {
                if (current.DayOfWeek == DayOfWeek.Saturday || current.DayOfWeek == DayOfWeek.Sunday)
                {
                    current = current.AddDays(1);
                    continue;
                }

                if (holidays.Contains(current.Date))
                {
                    current = current.AddDays(1);
                    continue;
                }

                DateTime workStart = current.AddHours(workStartHour);
                DateTime workEnd = current.AddHours(workEndHour);

                if (current.Date == startDate.Date)
                { workStart = startDate > workStart ? startDate : workStart; }

                if (current.Date == endDate.Date)
                { workEnd = endDate < workEnd ? endDate : workEnd; }

                float hoursWorked = (float)(workEnd - workStart).TotalHours;
                if (hoursWorked > 0)
                { totalHours += hoursWorked; }

                if (current.Date < endDate.Date)
                { totalHours = totalHours - 1; }

                if (current.Date == endDate.Date && hoursWorked > 4.5)
                { totalHours = totalHours - 1; }

                current = current.AddDays(1);
            }

            return totalHours;
        }

        public DateTime RoundToNearestHalfHour(DateTime dateTime)
        {
            if (dateTime.Minute == 30) { return dateTime; }

            var mins = 60 - dateTime.Minute;
            if (dateTime.Minute > 30)
            {
                dateTime = dateTime.AddMinutes(mins);
            }
            else
            {
                dateTime = dateTime.AddHours(-1).AddMinutes(mins);
            }

            return dateTime;
        }

        public async Task AddEventToRequestAsync(string eventId, int ptoRequestId)
        {
            var calendarEvent = new PtoCalendarEvent
            {
                Id = eventId,
                PtorequestId = ptoRequestId
            };

            _unifiedPlatformDataContext.PtoCalendarEvents.Add(calendarEvent);
            await _unifiedPlatformDataContext.SaveChangesAsync();
        }

        public async Task RemoveEventFromRequestAsync(string eventId, int ptoRequestId)
        {
            var calendarEvent = await _unifiedPlatformDataContext.PtoCalendarEvents
                .FirstOrDefaultAsync(x => x.Id == eventId && x.PtorequestId == ptoRequestId);

            if (calendarEvent != null)
            {
                _unifiedPlatformDataContext.PtoCalendarEvents.Remove(calendarEvent);
                await _unifiedPlatformDataContext.SaveChangesAsync();
            }
        }

        public async Task<string> GetEventIdByRequestIdAsync(int id)
        {
            var eventId = await _unifiedPlatformDataContext.PtoCalendarEvents
                .Where(x => x.PtorequestId == id)
                .Select(x => x.Id)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(eventId))
            {
                throw new InvalidOperationException($"No calendar event found for PTO Request #{id}.");
            }

            return eventId;
        }

        #endregion Calendar

        #region Helpers

        private PTORequestViewModel MapToPTORequestViewModel(PtoRequest request)
        {
            return new PTORequestViewModel
            {
                Id = request.Id,
                EmployeeNumber = request.EmployeeNumber,
                FirstName = request.FirstName,
                LastName = request.LastName,
                SupervisorNumber = request.SupervisorNumber ?? "",
                SupervisorFirstName = request.SupervisorFirstName,
                SupervisorLastName = request.SupervisorLastName,
                RequestDate = request.RequestDate,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                TotalHours = (float)request.TotalHours,
                EmployeeNotes = request.EmployeeNotes,
                IsApproved = request.IsApproved,
                ApprovedBy = request.ApprovedBy ?? "",
                ApprovedDate = request.ApprovedDate ?? null,
                ApprovedNotes = request.ApprovedNotes ?? null,
                IsDeleted = request.IsDeleted,
                DeletedBy = request.DeletedBy ?? "",
                DeletedDate = request.DeletedDate ?? null,
                DeletedNotes = request.DeletedNotes ?? null
            };
        }

        private PtoRequest MapToPTORequest(PTORequestViewModel request)
        {
            return new PtoRequest
            {
                Id = request.Id,
                EmployeeNumber = request.EmployeeNumber,
                FirstName = request.FirstName,
                LastName = request.LastName,
                SupervisorNumber = request.SupervisorNumber ?? "",
                SupervisorFirstName = request.SupervisorFirstName,
                SupervisorLastName = request.SupervisorLastName,
                RequestDate = request.RequestDate,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                TotalHours = (float)request.TotalHours,
                EmployeeNotes = request.EmployeeNotes,
                IsApproved = request.IsApproved,
                ApprovedBy = request.ApprovedBy ?? null,
                ApprovedDate = request.ApprovedDate ?? null,
                IsDeleted = request.IsDeleted,
                DeletedBy = request.DeletedBy ?? null,
                DeletedDate = request.DeletedDate ?? null,
                DeletedNotes = request.DeletedNotes ?? null
            };
        }

        #endregion Helpers
    }
}
