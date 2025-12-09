using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Files.ViewModels;
using UnifiedPlatform.WebApi.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.PTO.Services
{
    public class RequestsService : IRequestsService
    {
        private readonly string biConnectionString;
        private readonly string unifiedPlatformConnectionString;
        private readonly string visionConnectionString;
        private readonly IEmployeesService _employeesService;

        public RequestsService(IConfigurationService configurationService, IEmployeesService employeesService)
        {
            biConnectionString = configurationService.BIConnectionString;
            unifiedPlatformConnectionString = configurationService.UnifiedPlatformConnectionString;
            visionConnectionString = configurationService.VisionConnectionString;
            _employeesService = employeesService;
        }

        #region Requests
        public async Task<PTORequest?> GetRequestByIdAsync(int id)
        {
            string sql = """
                         SELECT [Id]
                               ,[EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[SupervisorNumber]
                               ,[SupervisorFirstName]
                               ,[SupervisorLastName]
                               ,[RequestDate]
                               ,[StartDate]
                               ,[EndDate]
                               ,[TotalHours]
                               ,[EmployeeNotes]
                               ,[IsApproved]
                               ,[ApprovedBy]
                               ,[ApprovedDate]
                               ,[ApprovedNotes]
                               ,[IsDeleted]
                               ,[DeletedDate]
                               ,[DeletedNotes]
                         FROM PTORequests.PTORequests WHERE Id = @Id
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                PTORequest? request = await connection.QueryFirstOrDefaultAsync<PTORequest>(sql, new { Id = id });
                return request;
            }
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequest>> GetAllScheduledRequestsAsync()
        {
            string sql = """
                         SELECT [Id]
                               ,[EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[SupervisorNumber]
                               ,[SupervisorFirstName]
                               ,[SupervisorLastName]
                               ,[RequestDate]
                               ,[StartDate]
                               ,[EndDate]
                               ,[TotalHours]
                               ,[EmployeeNotes]
                               ,[IsApproved]
                               ,[ApprovedBy]
                               ,[ApprovedDate]
                               ,[ApprovedNotes]
                               ,[IsDeleted]
                               ,[DeletedDate]
                               ,[DeletedNotes]
                         FROM PTORequests.PTORequests
                         WHERE EndDate > CAST(GETDATE() AS DATE)
                            AND IsApproved = 1
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql);
                return scheduledList;
            }
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequest>> GetApprovedUpcomingEmployeeRequestsAsync(string empNo)
        {
            string sql = """
                         SELECT [Id]
                               ,[EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[SupervisorNumber]
                               ,[SupervisorFirstName]
                               ,[SupervisorLastName]
                               ,[RequestDate]
                               ,[StartDate]
                               ,[EndDate]
                               ,[TotalHours]
                               ,[EmployeeNotes]
                               ,[IsApproved]
                               ,[ApprovedBy]
                               ,[ApprovedDate]
                               ,[ApprovedNotes]
                               ,[IsDeleted]
                               ,[DeletedDate]
                               ,[DeletedNotes]
                         FROM PTORequests.PTORequests
                         WHERE IsDeleted = 0
                            AND StartDate >= CAST(GETDATE() AS DATE)
                            AND EmployeeNumber = @EmployeeNumber AND IsApproved = 1
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql, new { EmployeeNumber = empNo });
                return scheduledList;
            }
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequest>> GetPendingUpcomingEmployeeRequestsAsync(string empNo)
        {
            string sql = """
                         SELECT [Id]
                               ,[EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[SupervisorNumber]
                               ,[SupervisorFirstName]
                               ,[SupervisorLastName]
                               ,[RequestDate]
                               ,[StartDate]
                               ,[EndDate]
                               ,[TotalHours]
                               ,[EmployeeNotes]
                               ,[IsApproved]
                               ,[ApprovedBy]
                               ,[ApprovedDate]
                               ,[ApprovedNotes]
                               ,[IsDeleted]
                               ,[DeletedDate]
                               ,[DeletedNotes]
                         FROM PTORequests.PTORequests
                         WHERE IsDeleted = 0
                            AND StartDate >= CAST(GETDATE() AS DATE)
                            AND EmployeeNumber = @EmployeeNumber
                            AND IsApproved = 0
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql, new { EmployeeNumber = empNo });
                return scheduledList;
            }
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequest>> GetApprovedUpcomingEmployeesRequestsAsync(string[] employees)
        {
            List<string> empList = employees.ToList();
            string sql = """
                         SELECT [Id]
                               ,[EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[SupervisorNumber]
                               ,[SupervisorFirstName]
                               ,[SupervisorLastName]
                               ,[RequestDate]
                               ,[StartDate]
                               ,[EndDate]
                               ,[TotalHours]
                               ,[EmployeeNotes]
                               ,[IsApproved]
                               ,[ApprovedBy]
                               ,[ApprovedDate]
                               ,[ApprovedNotes]
                               ,[IsDeleted]
                               ,[DeletedDate]
                               ,[DeletedNotes]
                         FROM PTORequests.PTORequests
                         WHERE IsDeleted = 0
                            AND StartDate >= CAST(GETDATE() AS DATE)
                            AND EmployeeNumber IN @Employees
                            AND IsApproved = 1
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql, new { Employees = employees.ToList() });
                return scheduledList;
            }
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PTORequest>> GetPendingUpcomingEmployeesRequestsAsync(string[] employees)
        {
            List<string> empList = employees.ToList();
            string sql = """
                         SELECT [Id]
                               ,[EmployeeNumber]
                               ,[FirstName]
                               ,[LastName]
                               ,[SupervisorNumber]
                               ,[SupervisorFirstName]
                               ,[SupervisorLastName]
                               ,[RequestDate]
                               ,[StartDate]
                               ,[EndDate]
                               ,[TotalHours]
                               ,[EmployeeNotes]
                               ,[IsApproved]
                               ,[ApprovedBy]
                               ,[ApprovedDate]
                               ,[ApprovedNotes]
                               ,[IsDeleted]
                               ,[DeletedDate]
                               ,[DeletedNotes]
                         FROM PTORequests.PTORequests
                         WHERE IsDeleted = 0
                           AND StartDate >= CAST(GETDATE() AS DATE)
                           AND EmployeeNumber IN @Employees
                           AND IsApproved = 0
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql, new { Employees = employees.ToList() });
                return scheduledList;
            }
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

        public async Task AddRequestAsync(PTORequest request)
        {
            string sql = """
                         INSERT INTO PTORequests.PTORequests
                             (EmployeeNumber, FirstName, LastName, SupervisorNumber, SupervisorFirstName, SupervisorLastName,
                             RequestDate, StartDate, EndDate, TotalHours, EmployeeNotes)
                         VALUES
                             (@EmployeeNumber, @FirstName, @LastName, @SupervisorNumber, @SupervisorFirstName, @SupervisorLastName,
                             @RequestDate, @StartDate, @EndDate, @TotalHours, @EmployeeNotes);
                         SELECT CAST(SCOPE_IDENTITY() as int)
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                request.Id = await connection.ExecuteScalarAsync<int>(sql, new
                {
                    EmployeeNumber = request.EmployeeNumber,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    SupervisorNumber = request.SupervisorNumber,
                    SupervisorFirstName = request.SupervisorFirstName,
                    SupervisorLastName = request.SupervisorLastName,
                    RequestDate = request.RequestDate,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    TotalHours = request.TotalHours,
                    EmployeeNotes = request.EmployeeNotes
                });
            }
        }

        public async Task UpdateRequestAsync(PTORequest oldRequest, PTORequest newRequest)
        {
            if (!oldRequest.IsApproved && newRequest.IsApproved || !oldRequest.IsDeleted && newRequest.IsDeleted)
            { return; }

            DateTime approvedDate = DateTime.UtcNow;
            string sql = """
                         UPDATE PTORequests.PTORequests
                         SET StartDate = @StartDate,
                             EndDate = @EndDate,
                             TotalHours = @TotalHours,
                             EmployeeNotes = @EmployeeNotes,
                             ApprovedNotes = @ApprovedNotes,
                             DeletedNotes = @DeletedNotes,
                             IsApproved = @IsApproved,
                             IsDeleted = @IsDeleted
                         WHERE Id = @Id
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                await connection.QueryAsync<PTORequest>(sql, new
                {
                    Id = newRequest.Id,
                    StartDate = newRequest.StartDate,
                    EndDate = newRequest.EndDate,
                    TotalHours = newRequest.TotalHours,
                    EmployeeNotes = newRequest.EmployeeNotes,
                    ApprovedNotes = newRequest.ApprovedNotes,
                    DeletedNotes = newRequest.DeletedNotes,
                    IsApproved = newRequest.IsApproved,
                    IsDeleted = newRequest.IsDeleted
                });
            }
        }

        public async Task ApproveRequestAsync(PTORequest request, string approvedBy, string approvedNotes)
        {
            if (request != null && !request.IsDeleted)
            {
                DateTime approvedDate = DateTime.UtcNow;
                request.ApprovedDate = approvedDate;
                request.ApprovedBy = approvedBy;
                request.ApprovedNotes = approvedNotes;
                string sql = """
                             UPDATE PTORequests.PTORequests
                             SET IsApproved = 1,
                                 ApprovedDate = @ApprovedDate,
                                 ApprovedBy = @ApprovedBy,
                                 ApprovedNotes = @ApprovedNotes
                             WHERE Id = @Id
                             """;

                using (var connection = new SqlConnection(unifiedPlatformConnectionString))
                {
                    await connection.OpenAsync();
                    await connection.ExecuteScalarAsync<PTORequest>(sql, new
                    {
                        Id = request.Id,
                        ApprovedDate = approvedDate,
                        ApprovedBy = approvedBy,
                        ApprovedNotes = approvedNotes
                    });
                }
            }
        }

        public async Task DenyRequestAsync(PTORequest request, string deletedBy, string deletedNotes)
        {
            if (request != null && !request.IsDeleted)
            {
                DateTime deletedDate = DateTime.UtcNow;
                request.DeletedDate = deletedDate;
                request.DeletedBy = deletedBy;
                request.DeletedNotes = deletedNotes;
                string sql = """
                             UPDATE PTORequests.PTORequests
                             SET IsDeleted = 1,
                                 DeletedDate = @DeletedDate,
                                 DeletedBy = @DeletedBy,
                                 DeletedNotes = @DeletedNotes
                             WHERE Id = @Id
                             """;

                using (var connection = new SqlConnection(unifiedPlatformConnectionString))
                {
                    await connection.OpenAsync();
                    await connection.QueryAsync<PTORequest>(sql, new
                    {
                        Id = request.Id,
                        DeletedDate = deletedDate,
                        DeletedBy = deletedBy,
                        DeletedNotes = deletedNotes
                    });
                }
            }
        }

        public async Task<bool> CanUserAccessRequestAsync(PTORequest request, string username)
        {
            var currentUser = await _employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (currentUser == null) { return false; }

            var isAdmin = await _employeesService.EmployeeIsAdminAsync(currentUser.EmployeeNumber);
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

            var isAdmin = await _employeesService.EmployeeIsAdminAsync(currentUser.EmployeeNumber);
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
            string sql = "INSERT INTO PTORequests.PTORequestFileAttachments (PTORequestId, FileAttachmentId) VALUES (@PTORequestId, @FileAttachmentId)";

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(sql, new { PTORequestId = ptoRequestId, FileAttachmentId = fileAttachmentId });
            }
        }

        public async Task RemoveAttachmentFromRequestAsync(int ptoRequestId, int fileAttachmentId)
        {
            string sql = """
                         DELETE FROM PTORequests.PTORequestFileAttachments
                         WHERE PTORequestId = @PTORequestId
                            AND FileAttachmentId = @FileAttachmentId
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(sql, new { PTORequestId = ptoRequestId, FileAttachmentId = fileAttachmentId });
            }
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<FileAttachmentViewModel>> GetAttachmentsByRequestIdAsync(int id)
        {
            bool hasAttachments = await CheckForAttachmentsAsync(id);
            if (!hasAttachments) { return Enumerable.Empty<FileAttachmentViewModel>(); }
            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                return await connection.QueryAsync<FileAttachmentViewModel>(
                 """
                 SELECT [PTORequestId]
                      ,[Id]
                      ,[UniqueId]
                      ,[FileName]
                      ,[ContentType]
                      ,[AzureUri]
                 FROM PTORequests.PTORequestFileAttachments
                      LEFT JOIN FileAttachments ON FileAttachmentId = FileAttachments.Id
                 WHERE PTORequestId = @PTORequestId
                 """,
                 new { PTORequestId = id });
            }
        }

        /// <inheritdoc/>
        public async Task<int?> GetRequestByAttachmentIdAsync(int id)
        {
            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                return await connection.QueryFirstOrDefaultAsync<int?>(
                    """
                    SELECT [PTORequestId]
                          ,[FileAttachmentId]
                    FROM PTORequests.PTORequestFileAttachments
                    WHERE FileAttachmentId = @FileAttachmentId
                    """,
                    new { FileAttachmentId = id });
            }
        }

        public async Task<bool> CheckForAttachmentsAsync(int id)
        {
            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                var result = await connection.QueryFirstOrDefaultAsync<int>(
                    """
                    SELECT COUNT(1)
                    FROM PTORequests.PTORequestFileAttachments
                    WHERE PTORequestId = @PTORequestId
                    """,
                    new { PTORequestId = id });
                return result > 0;
            }
        }

        #endregion Attachments

        #region Calendar

        public async Task<IEnumerable<PTOHoliday>> GetHolidaysAsync()
        {
            string sql = """
                         SELECT MAX([HolidayID]) as HolidayID
                               ,[HolidayDate]
                               ,MAX([Description]) as Description
                               ,MAX([Type]) as Type
                               ,MAX([Company]) as Company
                         FROM CFGHoliday
                         GROUP BY HolidayDate
                         """;
            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTOHoliday> adjList = await connection.QueryAsync<PTOHoliday>(sql);
                return adjList;
            }
        }

        public async Task<HashSet<DateTime>> GetHolidaysAsDateTimeAsync()
        {
            IEnumerable<PTOHoliday> holidays = await GetHolidaysAsync();
            HashSet<DateTime> dtHolidays = new HashSet<DateTime>();

            foreach (PTOHoliday holiday in holidays)
            {
                dtHolidays.Add(new DateTime(holiday.HolidayDate.Year, holiday.HolidayDate.Month, holiday.HolidayDate.Day));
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
            string sql = "INSERT INTO PTORequests.PTORequestCalendarEvents (Id, PTORequestId) VALUES (@Id, @PTORequestId)";

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(sql, new { Id = eventId, PTORequestId = ptoRequestId });
            }
        }

        public async Task RemoveEventFromRequestAsync(string eventId, int ptoRequestId)
        {
            string sql = """
                         DELETE FROM PTORequests.PTORequestCalendarEvents
                         WHERE Id = @Id
                            AND PTORequestId = @PTORequestId
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(sql, new { Id = eventId, PTORequestId = ptoRequestId });
            }
        }

        public async Task<string> GetEventIdByRequestIdAsync(int id)
        {
            await using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                string? eventId = await connection.QueryFirstOrDefaultAsync<string>(
                 """
                 SELECT Id
                 FROM PTORequests.PTORequestCalendarEvents
                 WHERE PTORequestId = @Id
                 """,
                 new { Id = id });

                if (string.IsNullOrWhiteSpace(eventId))
                {
                    throw new InvalidOperationException($"No calendar event found for PTO Request Id {id}.");
                }

                return eventId;
            }
        }

        #endregion Calendar
    }
}
