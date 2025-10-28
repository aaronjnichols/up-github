using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.WebApi.PTO.ViewModels;
using UnifiedPlatform.WebApi.Services;

namespace UnifiedPlatform.WebApi.PTO.Services
{
    public class RequestsService : IRequestsService
    {
        private readonly string visionConnectionString;
        private readonly string biConnectionString;

        public RequestsService(IConnectionStringsService connectionStringsService)
        {
            visionConnectionString = connectionStringsService.VisionConnectionString;
            biConnectionString = connectionStringsService.BIConnectionString;
        }

        public async Task<PTORequest> GetRequestByIdAsync(int id)
        {
            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                string sql = @"SELECT [Id]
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
                                      ,[FileName]
                                      ,[FileData]
                                      ,[FileType]
                                FROM PTORequests WHERE Id = @Id";
                PTORequest request = (await connection.QueryAsync<PTORequest>(sql, new { Id = id })).First();
                return request;
            }
        }

        /// <summary>
        /// Retrieve latest PTO request from Employee by Id
        /// </summary>
        /// <param name="empNo"></param>
        public async Task<PTORequest> GetLastRequestByEmployeeAsync(string empNo)
        {
            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                string sql = @"SELECT [Id]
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
                                      ,[FileName]
                                      ,[FileData]
                                      ,[FileType]
                                FROM PTORequests
                                WHERE EmployeeNumber = @EmployeeNumber ORDER BY Id DESC";
                PTORequest request = (await connection.QueryAsync<PTORequest>(sql, new { EmployeeNumber = empNo })).First();
                return request;
            }
        }

        /// <summary>
        /// Retrieves all approved PTO requests that have not yet started or completed.
        /// </summary>
        public async Task<IEnumerable<PTORequest>> GetAllScheduledRequestsAsync()
        {
            string sql = @"SELECT [Id]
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
                                 ,[FileName]
                                 ,[FileData]
                                 ,[FileType]
                           FROM PTORequests
                           WHERE EndDate > CAST(GETDATE() AS DATE)
                                AND IsApproved = 1";
            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql);
                return scheduledList;
            }
        }

        /// <summary>
        /// Retrieves approved, upcoming PTO for single Employee. Filters by Start Date for PTO that has not yet expired.
        /// </summary>
        /// <param name="empNo"></param>
        public async Task<IEnumerable<PTORequest>> GetApprovedUpcomingEmployeeRequestsAsync(string empNo)
        {
            string sql = @"SELECT [Id]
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
                                ,[FileName]
                                ,[FileData]
                                ,[FileType]
                           FROM PTORequests
                           WHERE IsDeleted = 0
                                AND StartDate >= CAST(GETDATE() AS DATE)
                                AND EmployeeNumber = @EmployeeNumber AND IsApproved = 1";

            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql, new { EmployeeNumber = empNo });
                return scheduledList;
            }
        }

        /// <summary>
        /// Retrieves pending, upcoming PTO for single Employee. Filters by Start Date for PTO that has not yet expired.
        /// </summary>
        /// <param name="empNo"></param>
        public async Task<IEnumerable<PTORequest>> GetPendingUpcomingEmployeeRequestsAsync(string empNo)
        {
            string sql = @"SELECT [Id]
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
                                 ,[FileName]
                                 ,[FileData]
                                 ,[FileType]
                           FROM PTORequests
                           WHERE IsDeleted = 0
                               AND StartDate >= CAST(GETDATE() AS DATE)
                               AND EmployeeNumber = @EmployeeNumber
                               AND IsApproved = 0";

            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql, new { EmployeeNumber = empNo });
                return scheduledList;
            }
        }

        /// <summary>
        /// Retrieves approved, upcoming PTO for multiple Employees. Filters by Start Date for PTO that has not yet expired. Excludes self requests.
        /// </summary>
        /// <param name="employees"></param>
        /// <returns></returns>
        public async Task<IEnumerable<PTORequest>> GetApprovedUpcomingEmployeesRequestsAsync(string[] employees)
        {
            List<string> empList = employees.ToList();
            string sql = @"SELECT [Id]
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
                                ,[FileName]
                                ,[FileData]
                                ,[FileType]
                          FROM PTORequests
                          WHERE IsDeleted = 0
                            AND StartDate >= CAST(GETDATE() AS DATE)
                            AND EmployeeNumber IN @Employees
                            AND IsApproved = 1";

            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql, new { Employees = employees.ToList() });
                return scheduledList;
            }
        }

        /// <summary>
        /// Retrieves pending, upcoming PTO for multiple Employees. Filters by Start Date for PTO that has not yet expired. Excludes self requests.
        /// </summary>
        /// <param name="employees"></param>
        /// <returns></returns>
        public async Task<IEnumerable<PTORequest>> GetPendingUpcomingEmployeesRequestsAsync(string[] employees)
        {
            List<string> empList = employees.ToList();
            string sql = @"SELECT [Id]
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
                                ,[FileName]
                                ,[FileData]
                                ,[FileType]
                          FROM PTORequests
                          WHERE IsDeleted = 0
                            AND StartDate >= CAST(GETDATE() AS DATE)
                            AND EmployeeNumber IN @Employees
                            AND IsApproved = 0";

            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTORequest> scheduledList = await connection.QueryAsync<PTORequest>(sql, new { Employees = employees.ToList() });
                return scheduledList;
            }
        }

        public async Task<IEnumerable<PTOHistory>> GetPTOUsedYTDAsync(string empNo)
        {
            string sql = @"SELECT [EmployeeNumber]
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
                                AND TransactionDate <= GETDATE()";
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
            string sql = @"SELECT [EmployeeNumber]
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
                                AND EmployeeNumber IN @Employees";

            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTOHistory> histList = await connection.QueryAsync<PTOHistory>(sql, new { Employees = empList });
                return histList;
            }
        }

        public async Task AddRequestAsync(PTORequest request)
        {
            string sql = @"
INSERT INTO PTORequests 
    (EmployeeNumber, FirstName, LastName, SupervisorNumber, SupervisorFirstName, SupervisorLastName, 
    RequestDate, StartDate, EndDate, TotalHours, EmployeeNotes, FileName, FileData, FileType) 
VALUES 
    (@EmployeeNumber, @FirstName, @LastName, @SupervisorNumber, @SupervisorFirstName, @SupervisorLastName, 
    @RequestDate, @StartDate, @EndDate, @TotalHours, @EmployeeNotes, @FileName, @FileData, @FileType)";

            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                await connection.QueryAsync<PTORequest>(sql, new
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
                    EmployeeNotes = request.EmployeeNotes,
                    FileName = request.FileName,
                    FileData = request.FileData,
                    FileType = request.FileType
                });
            }
        }

        public async Task UpdateRequestAsync(PTORequest oldRequest, PTORequest newRequest)
        {
            if (!oldRequest.IsApproved && newRequest.IsApproved || !oldRequest.IsDeleted && newRequest.IsDeleted)
            { return; }

            DateTime approvedDate = DateTime.UtcNow;
            string sql = @"UPDATE PTORequests 
                               SET StartDate = @StartDate,
                                   EndDate = @EndDate,
                                   TotalHours = @TotalHours,
                                   EmployeeNotes = @EmployeeNotes,
                                   ApprovedNotes = @ApprovedNotes,
                                   DeletedNotes = @DeletedNotes,
                                   IsApproved = @IsApproved,
                                   IsDeleted = @IsDeleted
                                   --FileName = @FileName,
                                   --FileData = @FileData,
                                   --FileType = @FileType
                               WHERE Id = @Id";

            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                await connection.QueryAsync<PTORequest>(sql, new {
                    Id = newRequest.Id,
                    StartDate = newRequest.StartDate,
                    EndDate = newRequest.EndDate,
                    TotalHours = newRequest.TotalHours,
                    EmployeeNotes = newRequest.EmployeeNotes,
                    ApprovedNotes = newRequest.ApprovedNotes,
                    DeletedNotes = newRequest.DeletedNotes,
                    IsApproved = newRequest.IsApproved,
                    IsDeleted = newRequest.IsDeleted
                    //FileName = newRequest.FileName,
                    //FileData = newRequest.FileData,
                    //FileType = newRequest.FileType
                });
            }
        }

        public async Task ApproveRequestAsync(PTORequest request, string approvedBy, string approvedNotes)
        {
            if (request != null && !request.IsDeleted)
            {
                DateTime approvedDate = DateTime.UtcNow;
                string sql = "UPDATE PTORequests SET IsApproved = 1, ApprovedDate = @ApprovedDate, ApprovedBy = @ApprovedBy, ApprovedNotes = @ApprovedNotes WHERE Id = @Id"; // update all fields

                using (var connection = new SqlConnection(visionConnectionString))
                {
                    await connection.OpenAsync();
                    await connection.QueryAsync<PTORequest>(sql, new { Id = request.Id, ApprovedDate = approvedDate, ApprovedBy = approvedBy, ApprovedNotes = approvedNotes });
                }
            }
        }

        public async Task DenyRequestAsync(PTORequest request, string deletedNotes)
        {
            if (request != null && !request.IsDeleted)
            {
                DateTime deletedDate = DateTime.UtcNow;
                string sql = "UPDATE PTORequests SET IsDeleted = 1, DeletedDate = @DeletedDate, DeletedNotes = @DeletedNotes WHERE Id = @Id";

                using (var connection = new SqlConnection(visionConnectionString))
                {
                    await connection.OpenAsync();
                    await connection.QueryAsync<PTORequest>(sql, new { Id = request.Id, DeletedDate = deletedDate, DeletedNotes = deletedNotes });
                }
            }
        }

        public async Task DeleteRequestAsync(int id)
        {
            PTORequest request = await GetRequestByIdAsync(id);
            if (request != null && !request.IsDeleted)
            {
                DateTime deletedDate = DateTime.UtcNow;
                string sql = "DELETE FROM PTORequests WHERE Id = @Id";

                using (var connection = new SqlConnection(visionConnectionString))
                {
                    await connection.OpenAsync();
                    await connection.QueryAsync<PTORequest>(sql, new { Id = request.Id, DeletedDate = deletedDate });
                }
            }
        }

        public async Task<IEnumerable<PTOHoliday>> GetHolidaysAsync()
        {
            string sql = @"SELECT
                               MAX([HolidayID]) as HolidayID
                              ,[HolidayDate]
                              ,MAX([Description]) as Description
                              ,MAX([Type]) as Type
                              ,MAX([Company]) as Company
                           FROM [Vision].[dbo].[CFGHoliday]
                           GROUP BY HolidayDate";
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

        public byte[] GenerateICSFile(PTORequest request, string email)
        {
            StringBuilder icsContent = new StringBuilder();
            icsContent.AppendLine("BEGIN:VCALENDAR");
            icsContent.AppendLine("VERSION:2.0");
            icsContent.AppendLine("PRODID:-//Atwell//PTOScheduler//EN");
            icsContent.AppendLine("CALSCALE:GREGORIAN");
            icsContent.AppendLine("METHOD:PUBLISH");
            icsContent.AppendLine("BEGIN:VEVENT");
            icsContent.AppendLine($"UID:{Guid.NewGuid()}");
            icsContent.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmssZ}");
            icsContent.AppendLine($"DTSTART:{request.StartDate:yyyyMMddTHHmmssZ}");
            icsContent.AppendLine($"DTEND:{request.EndDate:yyyyMMddTHHmmssZ}");
            icsContent.AppendLine($"SUMMARY:PTO - {request.NameToString()}");
            icsContent.AppendLine($"DESCRIPTION:{request.EmployeeNotes}");
            icsContent.AppendLine($"ORGANIZER:mailto:{email}");
            icsContent.AppendLine("TRANSP:OPAQUE");
            icsContent.AppendLine("STATUS:CONFIRMED");
            icsContent.AppendLine("CLASS:PUBLIC");

            icsContent.AppendLine("BEGIN:VALARM");
            icsContent.AppendLine("TRIGGER:PT1D");
            icsContent.AppendLine("ACTION:DISPLAY");
            icsContent.AppendLine("DESCRIPTION:PTO Reminder");
            icsContent.AppendLine("END:VALARM");

            icsContent.AppendLine("END:VEVENT");
            icsContent.AppendLine("END:VCALENDAR");

            return Encoding.UTF8.GetBytes(icsContent.ToString());
        }
    }
}
