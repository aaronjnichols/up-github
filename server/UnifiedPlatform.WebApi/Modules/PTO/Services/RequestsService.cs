using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TimeZoneConverter;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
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
        private readonly IEmployeesService _employeesService;
        private readonly IClaimsService _claimsService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IGraphServiceClientWrapper _graphServiceClientWrapper;
        private readonly UnifiedPlatformDataContext _unifiedPlatformDataContext;
        private readonly IMemoryCache _memoryCache;
        private readonly string ptoAdmin = "PTO_ADMIN";
        private const string FallbackTimeZone = "Eastern Standard Time";

        public RequestsService(
            IConfigurationService configurationService,
            IEmployeesService employeesService,
            IClaimsService claimsService,
            ICurrentUserService currentUserService,
            IGraphServiceClientWrapper graphServiceClientWrapper,
            UnifiedPlatformDataContext unifiedPlatformDataContext,
            IMemoryCache memoryCache
        )
        {
            biConnectionString = configurationService.BIConnectionString;
            _employeesService = employeesService;
            _claimsService = claimsService;
            _currentUserService = currentUserService;
            _graphServiceClientWrapper = graphServiceClientWrapper;
            _unifiedPlatformDataContext = unifiedPlatformDataContext;
            _memoryCache = memoryCache;
        }

        #region Requests

        public async Task<Result<PTORequestViewModel>> GetRequestByIdAsync(int id)
        {
            string cacheKey = $"PTO_REQUEST_{id}";

            var request = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            if (request is null)
                return Error.NotFound("PTO Request", id);

            var requestViewModel = MapToPTORequestViewModel(request);

            return requestViewModel;
        }

        /// <inheritdoc/>
        public async Task<Result<IEnumerable<PTORequestViewModel>>> GetAllUpcomingEmployeesRequestsAsync(string[] employees)
        {
            string employeeKey = string.Join("_", employees.OrderBy(e => e));

            var nowUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var requests = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => x.StartDate > nowUtc
                         && !x.IsDeleted
                         && employees.Contains(x.EmployeeNumber))
                .OrderBy(x => x.StartDate)
                .ToListAsync();

            var requestViewModels = requests.Select(MapToPTORequestViewModel).ToList();

            return requestViewModels;
        }

        /// <inheritdoc/>
        public async Task<Result<IEnumerable<PTORequestViewModel>>> GetApprovedUpcomingEmployeesRequestsAsync(string[] employees)
        {
            if (employees is null || employees.Length == 0)
                return Error.Validation("At least one employee number is required.");

            string employeeKey = string.Join("_", employees.OrderBy(e => e));

            var nowUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var requests = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => !x.IsDeleted
                    && x.StartDate >= nowUtc
                    && employees.Contains(x.EmployeeNumber)
                    && x.IsApproved)
                .OrderBy(x => x.StartDate)
                .ThenBy(x => x.LastName)
                .ToListAsync();

            var requestViewModels = requests.Select(MapToPTORequestViewModel).ToList();

            return requestViewModels;
        }

        /// <inheritdoc/>
        public async Task<Result<IEnumerable<PTORequestViewModel>>> GetPendingUpcomingEmployeesRequestsAsync(string[] employees)
        {
            if (employees is null || employees.Length == 0)
                return Error.Validation("At least one employee number is required.");

            string employeeKey = string.Join("_", employees.OrderBy(e => e));

            var nowUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var requests = await _unifiedPlatformDataContext.PtoRequests
                .Where(x => !x.IsDeleted
                    && x.StartDate >= nowUtc
                    && employees.Contains(x.EmployeeNumber)
                    && !x.IsApproved)
                .OrderBy(x => x.StartDate)
                .ThenBy(x => x.LastName)
                .ToListAsync();

            var requestViewModels = requests.Select(MapToPTORequestViewModel).ToList();

            return requestViewModels;
        }

        public async Task<Result<IEnumerable<PTOHistory>>> GetPTOUsedYTDsAsync(string[] employees)
        {
            if (employees is null || employees.Length == 0)
                return Error.Validation("At least one employee number is required.");

            string employeeKey = string.Join("_", employees.OrderBy(e => e));
            string cacheKey = $"PTO_HISTORY_YTD_MULTI_{employeeKey}";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PTOHistory>? cachedHistory) && cachedHistory is not null)
            {
                return cachedHistory.ToList();
            }

            string sql = """
                         SELECT [EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[Email]
                               ,DATEDIFF_BIG(MILLISECOND, '1970-01-01 00:00:00', [TransactionDate]) AS [TransactionDate]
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
                         ORDER BY TransactionDate DESC, LastName
                         """;

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            var histList = await connection.QueryAsync<PTOHistory>(sql, new { Employees = employees.ToList() });
            var histListResult = histList.ToList();

            _memoryCache.Set(cacheKey, histListResult, TimeSpan.FromMinutes(30));

            return histListResult;
        }

        public async Task<Result<PtoRequest>> AddRequestAsync(PtoRequest request)
        {
            if (request is null)
                return Error.Validation("Request cannot be null.");

            _unifiedPlatformDataContext.PtoRequests.Add(request);
            await _unifiedPlatformDataContext.SaveChangesAsync();

            InvalidateRequestCaches(request.EmployeeNumber);

            return request;
        }

        public async Task<Result> UpdateRequestAsync(PTORequestViewModel oldRequest, PTORequestViewModel newRequest)
        {
            if (oldRequest is null || newRequest is null)
                return Error.Validation("Both old and new request must be provided.");

            if (!oldRequest.IsApproved && newRequest.IsApproved)
                return Error.Validation("Cannot approve request through update. Use ApproveRequestAsync instead.");

            if (!oldRequest.IsDeleted && newRequest.IsDeleted)
                return Error.Validation("Cannot delete request through update. Use DenyRequestAsync instead.");

            var request = await _unifiedPlatformDataContext.PtoRequests
                .FirstOrDefaultAsync(r => r.Id == oldRequest.Id);

            if (request is null)
                return Error.NotFound("PTO Request", oldRequest.Id);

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

            InvalidateRequestCaches(request.EmployeeNumber);

            return Result.Success();
        }

        public async Task<Result> ApproveRequestAsync(PTORequestViewModel request, string approvedBy, string approvedNotes)
        {
            if (request is null)
                return Error.Validation("Request cannot be null.");

            if (string.IsNullOrWhiteSpace(approvedBy))
                return Error.Validation("Approver must be specified.");

            var requestToApprove = await _unifiedPlatformDataContext.PtoRequests
                .FirstOrDefaultAsync(r => r.Id == request.Id);

            if (requestToApprove is null)
                return Error.NotFound("PTO Request", request.Id);

            if (requestToApprove.IsDeleted)
                return Error.Conflict("Cannot approve a deleted request.");

            if (requestToApprove.IsApproved)
                return Error.Conflict("Request is already approved.");

            requestToApprove.IsApproved = true;
            requestToApprove.ApprovedDate = request.ApprovedDate ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            requestToApprove.ApprovedBy = approvedBy;
            requestToApprove.ApprovedNotes = approvedNotes;

            _unifiedPlatformDataContext.PtoRequests.Update(requestToApprove);
            await _unifiedPlatformDataContext.SaveChangesAsync();

            InvalidateRequestCaches(requestToApprove.EmployeeNumber);

            return Result.Success();
        }

        public async Task<Result> DenyRequestAsync(PTORequestViewModel request, string deletedBy, string deletedNotes)
        {
            if (request is null)
                return Error.Validation("Request cannot be null.");

            if (string.IsNullOrWhiteSpace(deletedBy))
                return Error.Validation("Denier must be specified.");

            var ptoRequest = await _unifiedPlatformDataContext.PtoRequests
                .FirstOrDefaultAsync(r => r.Id == request.Id);

            if (ptoRequest is null)
                return Error.NotFound("PTO Request", request.Id);

            if (ptoRequest.IsDeleted)
                return Error.Conflict("Request is already denied/deleted.");

            ptoRequest.IsDeleted = true;
            ptoRequest.DeletedDate = request.DeletedDate ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            ptoRequest.DeletedBy = deletedBy;
            ptoRequest.DeletedNotes = deletedNotes;

            _unifiedPlatformDataContext.PtoRequests.Update(ptoRequest);
            await _unifiedPlatformDataContext.SaveChangesAsync();

            InvalidateRequestCaches(ptoRequest.EmployeeNumber);

            return Result.Success();
        }

        public async Task<Result<bool>> CanUserAccessRequestAsync(PTORequestViewModel request, string username)
        {
            if (request is null)
                return Error.Validation("Request cannot be null.");

            if (string.IsNullOrWhiteSpace(username))
                return Error.Validation("Username is required.");

            if (await _claimsService.HasClaimAsync(username, ptoAdmin))
                return true;

            var currentUserResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return Error.NotFound("User", username);

            var currentUser = currentUserResult.Value;

            var supervisorResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(request.SupervisorNumber);
            if (supervisorResult.IsFailure)
                return false;

            var supervisor = supervisorResult.Value;

            var delegateResult = await _employeesService.GetDelegatesAsync();
            var assignedDelegates = delegateResult.Value.Where(x => x.SupervisorNumber == currentUser.EmployeeNumber
                                                                 && x.EmployeeNumber == request.EmployeeNumber);
            var associatedEmployeesResult = await _employeesService.GetAssociationSupervisorNumbersAsync(currentUser.EmployeeNumber);
            var hasAssociatedAccess = associatedEmployeesResult.IsSuccess && associatedEmployeesResult.Value.Any(x =>
                string.Equals(x.Trim(), request.EmployeeNumber, StringComparison.OrdinalIgnoreCase));

            bool hasAccess = request.EmployeeNumber == currentUser.EmployeeNumber ||
                             request.SupervisorNumber == currentUser.EmployeeNumber ||
                             supervisor.SupervisorNumber == currentUser.EmployeeNumber ||
                             assignedDelegates.Any() ||
                             hasAssociatedAccess;

            return hasAccess;
        }

        public async Task<Result<bool>> CanUserAccessTeamRequestAsync(PTORequestViewModel request, string username)
        {
            if (request is null)
                return Error.Validation("Request cannot be null.");

            if (string.IsNullOrWhiteSpace(username))
                return Error.Validation("Username is required.");

            if (await _claimsService.HasClaimAsync(username, ptoAdmin))
                return true;

            var currentUserResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return Error.NotFound("User", username);

            var currentUser = currentUserResult.Value;

            var superviseeResult = await _employeesService.GetIndirectlySupervisedEmployeesAsync(request.SupervisorNumber);
            if (superviseeResult.IsSuccess)
            {
                var supervisees = superviseeResult.Value;
                if (supervisees.Any(x => x.EmployeeNumber == currentUser.EmployeeNumber))
                    return true;
            }

            return false;
        }

        public async Task<Result<bool>> CanDirectorAccessEmployeesAsync(IEnumerable<string> employeeNumbers, string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return Error.Validation("Username is required.");

            var requestedEmployees = employeeNumbers
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (requestedEmployees.Length == 0)
                return Error.Validation("At least one employee number is required.");

            if (await _claimsService.HasClaimAsync(username, ptoAdmin))
                return true;

            var currentUserResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return Error.NotFound("User", username);

            var directorResult = await _employeesService.EmployeeIsDirectorAsync(currentUserResult.Value.EmployeeNumber);
            if (directorResult.IsFailure || !directorResult.Value)
                return false;

            var downstreamEmployeesResult = await _employeesService.GetEmployeesUnderSupervisorAsync(currentUserResult.Value.EmployeeNumber);
            if (downstreamEmployeesResult.IsFailure)
                return false;

            var downstreamEmployees = downstreamEmployeesResult.Value
                .Select(x => x.EmployeeNumber)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return requestedEmployees.Any(x => downstreamEmployees.Contains(x));
        }

        public async Task<Result<bool>> CanUserAccessHistoryAsync(PTOHistory history, string username)
        {
            if (history is null)
                return Error.Validation("History cannot be null.");

            if (string.IsNullOrWhiteSpace(username))
                return Error.Validation("Username is required.");

            if (await _claimsService.HasClaimAsync(username, ptoAdmin))
                return true;

            var currentUserResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return Error.NotFound("User", username);

            var currentUser = currentUserResult.Value;

            var userResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(history.EmployeeNumber);
            if (userResult.IsFailure)
                return false;

            var user = userResult.Value;

            var supervisorResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(user.SupervisorNumber);
            if (supervisorResult.IsFailure)
                return false;

            var supervisor = supervisorResult.Value;

            var delegateResult = await _employeesService.GetDelegatesAsync();
            var assignedDelegates = delegateResult.Value.Where(x => x.SupervisorNumber == currentUser.EmployeeNumber
                                                                 && x.EmployeeNumber == history.EmployeeNumber);
            var associatedEmployeesResult = await _employeesService.GetAssociationSupervisorNumbersAsync(currentUser.EmployeeNumber);
            var hasAssociatedAccess = associatedEmployeesResult.IsSuccess && associatedEmployeesResult.Value.Any(x =>
                string.Equals(x.Trim(), history.EmployeeNumber, StringComparison.OrdinalIgnoreCase));

            bool hasAccess = history.EmployeeNumber == currentUser.EmployeeNumber ||
                             user.SupervisorNumber == currentUser.EmployeeNumber ||
                             supervisor.SupervisorNumber == currentUser.EmployeeNumber ||
                             assignedDelegates.Any() ||
                             hasAssociatedAccess;

            return hasAccess;
        }

        public async Task<Result<bool>> CanUserAccessTeamHistoryAsync(PTOHistory history, string username)
        {
            if (history is null)
                return Error.Validation("History cannot be null.");

            if (string.IsNullOrWhiteSpace(username))
                return Error.Validation("Username is required.");

            if (await _claimsService.HasClaimAsync(username, ptoAdmin))
                return true;

            var currentUserResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUserResult.IsFailure)
                return Error.NotFound("User", username);

            var currentUser = currentUserResult.Value;

            var userResult = await _employeesService.GetEmployeeByIdOrUsernameAsync(history.EmployeeNumber);
            if (userResult.IsFailure)
                return false;

            var user = userResult.Value;

            var superviseeResult = await _employeesService.GetIndirectlySupervisedEmployeesAsync(user.SupervisorNumber);
            if (superviseeResult.IsFailure)
                return false;

            var supervisees = superviseeResult.Value;
            if (supervisees.Any(x => x.EmployeeNumber == currentUser.EmployeeNumber))
                return true;

            return false;
        }

        #endregion Requests

        #region Attachments

        public async Task<Result> AddAttachmentToRequestAsync(int ptoRequestId, int fileAttachmentId)
        {
            var ptoRequest = await _unifiedPlatformDataContext.PtoRequests
                .Include(x => x.FileAttachments)
                .FirstOrDefaultAsync(x => x.Id == ptoRequestId);

            if (ptoRequest is null)
                return Error.NotFound("PTO Request", ptoRequestId);

            var fileAttachment = await _unifiedPlatformDataContext.FileAttachments
                .FirstOrDefaultAsync(x => x.Id == fileAttachmentId);

            if (fileAttachment is null)
                return Error.NotFound("File Attachment", fileAttachmentId);

            ptoRequest.FileAttachments.Add(fileAttachment);
            await _unifiedPlatformDataContext.SaveChangesAsync();
            return Result.Success();
        }

        public async Task<Result> RemoveAttachmentFromRequestAsync(int ptoRequestId, int fileAttachmentId)
        {
            var ptoRequest = await _unifiedPlatformDataContext.PtoRequests
                .Include(x => x.FileAttachments)
                .FirstOrDefaultAsync(x => x.Id == ptoRequestId);

            if (ptoRequest is null)
                return Error.NotFound("PTO Request", ptoRequestId);

            var fileAttachment = await _unifiedPlatformDataContext.FileAttachments
                .FirstOrDefaultAsync(x => x.Id == fileAttachmentId);

            if (fileAttachment is null)
                return Error.NotFound("File Attachment", fileAttachmentId);

            ptoRequest.FileAttachments.Remove(fileAttachment);
            await _unifiedPlatformDataContext.SaveChangesAsync();
            return Result.Success();
        }

        /// <inheritdoc/>
        public async Task<Result<IEnumerable<FileAttachmentViewModel>>> GetAttachmentsByRequestIdAsync(int id)
        {
            var requestExists = await _unifiedPlatformDataContext.PtoRequests.AnyAsync(x => x.Id == id);
            if (!requestExists)
                return Error.NotFound("PTO Request", id);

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
        public async Task<Result<int>> GetRequestByAttachmentIdAsync(int id)
        {
            var ptoRequest = await _unifiedPlatformDataContext.FileAttachments
                .Where(x => x.Id == id)
                .SelectMany(x => x.Ptorequests)
                .FirstOrDefaultAsync();

            return ptoRequest is not null
                ? ptoRequest.Id
                : Error.NotFound("PTO Request for Attachment", id);
        }

        public async Task<Result<bool>> CheckForAttachmentsAsync(int id)
        {
            var requestExists = await _unifiedPlatformDataContext.PtoRequests.AnyAsync(x => x.Id == id);
            if (!requestExists)
                return Error.NotFound("PTO Request", id);

            var hasAttachments = await _unifiedPlatformDataContext.FileAttachments
                .AnyAsync(x => x.Ptorequests.Any(r => r.Id == id));

            return hasAttachments;
        }

        #endregion Attachments

        #region Calendar

        public async Task<Result<IEnumerable<PtoHoliday>>> GetHolidaysAsync()
        {
            string cacheKey = "PTO_HOLIDAYS";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PtoHoliday>? cachedHolidays) && cachedHolidays is not null)
            {
                return cachedHolidays.ToList();
            }

            var holidays = await _unifiedPlatformDataContext.PtoHolidays.ToListAsync();

            _memoryCache.Set(cacheKey, holidays, TimeSpan.FromHours(24));

            return holidays;
        }

        public async Task<Result<HashSet<DateTime>>> GetHolidaysAsDateTimeAsync()
        {
            var holidaysResult = await GetHolidaysAsync();

            return holidaysResult.Match(
                onSuccess: holidays =>
                {
                    var dtHolidays = holidays
                        .Select(h => DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime.Date)
                        .ToHashSet();
                    return Result<HashSet<DateTime>>.Success(dtHolidays);
                },
                onFailure: error => Result<HashSet<DateTime>>.Failure(error));
        }

        public async Task<Result> AddEventToRequestAsync(string eventId, int ptoRequestId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
                return Error.Validation("Event ID is required.");

            var requestExists = await _unifiedPlatformDataContext.PtoRequests.AnyAsync(x => x.Id == ptoRequestId);
            if (!requestExists)
                return Error.NotFound("PTO Request", ptoRequestId);

            var calendarEvent = new PtoCalendarEvent
            {
                Id = eventId,
                PtorequestId = ptoRequestId
            };

            _unifiedPlatformDataContext.PtoCalendarEvents.Add(calendarEvent);
            await _unifiedPlatformDataContext.SaveChangesAsync();
            return Result.Success();
        }

        public async Task<Result> RemoveEventFromRequestAsync(string eventId, int ptoRequestId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
                return Error.Validation("Event ID is required.");

            var calendarEvent = await _unifiedPlatformDataContext.PtoCalendarEvents
                .FirstOrDefaultAsync(x => x.Id == eventId && x.PtorequestId == ptoRequestId);

            if (calendarEvent is null)
                return Error.NotFound("Calendar Event", eventId);

            _unifiedPlatformDataContext.PtoCalendarEvents.Remove(calendarEvent);
            await _unifiedPlatformDataContext.SaveChangesAsync();
            return Result.Success();
        }

        public async Task<Result<string>> GetEventIdByRequestIdAsync(int id)
        {
            var eventId = await _unifiedPlatformDataContext.PtoCalendarEvents
                .Where(x => x.PtorequestId == id)
                .Select(x => x.Id)
                .FirstOrDefaultAsync();

            return !string.IsNullOrWhiteSpace(eventId)
                ? eventId
                : Error.NotFound("Calendar Event for PTO Request", id);
        }

        #endregion Calendar

        #region Helpers

        private static PTORequestViewModel MapToPTORequestViewModel(PtoRequest request)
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

        private static PtoRequest MapToPTORequest(PTORequestViewModel request)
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

        private void InvalidateRequestCaches(string employeeNumber)
        {
            _memoryCache.Remove($"PTO_HISTORY_YTD_{employeeNumber}");
            _memoryCache.Remove($"PTO_APPROVED_REQUESTS_{employeeNumber}");
            _memoryCache.Remove($"PTO_PENDING_REQUESTS_{employeeNumber}");
        }

        public async Task<Result<float>> CalculateWorkHoursAsync(long startDateUnixMs, long endDateUnixMs, HashSet<DateTime> holidays)
        {
            if (holidays is null)
                return Error.Validation("Holidays set cannot be null.");

            if (endDateUnixMs < startDateUnixMs)
                return Error.Validation("End date must be after start date.");

            var username = _currentUserService.GetCurrentUser();
            var userTimeZoneId = await _graphServiceClientWrapper.ResolveCurrentUserTimeZoneIdByUsernameAsync(username, FallbackTimeZone);
            var userTimeZone = TZConvert.GetTimeZoneInfo(userTimeZoneId);
            var startDate = TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(startDateUnixMs), userTimeZone).DateTime;
            var endDate = TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(endDateUnixMs), userTimeZone).DateTime;

            const int workStartHour = 8;
            const int workEndHour = 17;

            float totalHours = 0;
            DateTime current = startDate.Date;

            if (startDate.Minute != 0 && startDate.Minute != 30) { startDate = RoundToNearestHalfHourInternal(startDate); }
            if (endDate.Minute != 0 && endDate.Minute != 30) { endDate = RoundToNearestHalfHourInternal(endDate); }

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

        public long RoundToNearestHalfHour(long dateTimeUnixMs)
        {
            var dateTime = DateTimeOffset.FromUnixTimeMilliseconds(dateTimeUnixMs).DateTime;
            var rounded = RoundToNearestHalfHourInternal(dateTime);
            return new DateTimeOffset(rounded, TimeSpan.Zero).ToUnixTimeMilliseconds();
        }

        private DateTime RoundToNearestHalfHourInternal(DateTime dateTime)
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

        bool IRequestsService.IsEventAllDay(DateTimeOffset startDate, DateTimeOffset endDate) => IsEventAllDay(startDate, endDate);

        public static bool IsEventAllDay(DateTimeOffset startDate, DateTimeOffset endDate)
        {
            if (endDate <= startDate)
                return false;

            if ((endDate - startDate) < TimeSpan.FromHours(9))
                return false;

            if (startDate.ToLocalTime().Date != endDate.ToLocalTime().Date)
                return false;

            return true;
        }

        #endregion Helpers
    }
}
