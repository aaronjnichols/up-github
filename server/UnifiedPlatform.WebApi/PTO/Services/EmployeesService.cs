using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.WebApi.PTO.ViewModels;
using UnifiedPlatform.WebApi.Services;

namespace UnifiedPlatform.WebApi.PTO.Services
{
    public class EmployeesService : IEmployeesService
    {
        private readonly string visionConnectionString;
        private readonly string biConnectionString;

        public EmployeesService(IConnectionStringsService connectionStringsService)
        {
            visionConnectionString = connectionStringsService.VisionConnectionString;
            biConnectionString = connectionStringsService.BIConnectionString;
        }

        public async Task<IEnumerable<PTOEmployee>> GetEmployeesAsync()
        {
            string sql = "SELECT * FROM PTOEmployees ORDER BY LastName, FirstName";
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTOEmployee> empList = await connection.QueryAsync<PTOEmployee>(sql);
                return empList;
            }
        }

        public async Task<PTOEmployee?> GetEmployeeByIdOrUsernameAsync(string idOrUsername)
        {
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                string sql = $"SELECT * FROM PTOEmployees WHERE Email LIKE @Username + '@%' OR EmployeeNumber = @Username";
                PTOEmployee? emp = await connection.QueryFirstOrDefaultAsync<PTOEmployee>(sql, new { Username = idOrUsername });
                return emp;
            }
        }

        public async Task<IEnumerable<PTOEmployee>> GetEmployeesByIdAsync(List<string> employees)
        {
            string sql = $"SELECT * FROM PTOEmployees WHERE EmployeeNumber IN @Employees";

            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                IEnumerable<PTOEmployee> emps = await connection.QueryAsync<PTOEmployee>(sql, new { Employees = employees });
                return emps;
            }
        }


        public async Task<bool> EmployeeIsAdminAsync(string empNo)
        {
            bool result = false;
            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                string sql = $"SELECT IsAdmin FROM PTOAdmins WHERE EmployeeNumber LIKE @EmployeeNumber";
                var x = (await connection.QueryAsync(sql, new { EmployeeNumber = empNo })).FirstOrDefault();
                if (x != null) { result = x.IsAdmin; }
                return result;
            }
        }

        public async Task<bool> EmployeeIsAdminAsstAsync(string empNo)
        {
            bool result = false;
            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                string sql = $"SELECT IsAdminAsst FROM PTOAdmins WHERE EmployeeNumber LIKE @EmployeeNumber";
                var x = (await connection.QueryAsync(sql, new { EmployeeNumber = empNo })).FirstOrDefault();
                if (x != null) { result = x.IsAdminAsst; }
                return result;
            }
        }

        /// <summary>
        /// Checks if Employee is Director or above in Title
        /// </summary>
        /// <param name="empNo"></param>
        /// <returns></returns>
        public async Task<bool> EmployeeIsDirectorAsync(string empNo)
        {
            bool result = false;
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                string sql = $"SELECT Title FROM _Atwell_BI_DIM_EM WHERE _Pkey_EmployeeID LIKE @EmployeeNumber AND (Title LIKE '%dir%' OR Title LIKE '%president%')";
                var x = (await connection.QueryAsync(sql, new { EmployeeNumber = empNo })).FirstOrDefault();
                if (x != null) { result = true; }
                return result;
            }
        }

        /// <summary>
        /// Retrieves list of all downstream supervised employees as defined by Vision org structure. Filters by Supervisor Number.
        /// </summary>
        /// <param name="supNo"></param>
        public async Task<IEnumerable<PTOEmployee>> GetEmployeesUnderSupervisorAsync(string supNo)
        {
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                string sql = """
                             SELECT DISTINCT
                                PTOEmployees.EmployeeNumber,
                                PTOEmployees.FirstName,
                                PTOEmployees.LastName,
                                PTOEmployees.Email,
                                PTOEmployees.SupervisorNumber,
                                PTOEmployees.SupervisorFirstName,
                                PTOEmployees.SupervisorLastName,
                                PTOEmployees.Status,
                                PTOEmployees.Office,
                                PTOEmployees.PTOAccrualRate,
                                PTOEmployees.PTOBalance,
                                PTOEmployees.YTDPTOTaken,
                                PTOEmployees.YTDPTOStandard,
                                PTOEmployees.YTDPTOOther,
                                PTOEmployees.UtilizationActual,
                                PTOEmployees.UtilizationTarget,
                                PTOEmployees.UtilizationDelta,
                                PTOEmployees.PTOPercentOfStandard
                             FROM [dbo].[GetEmployeeHierarchy] (@Employee) as ProjectManager
                             JOIN PTOEmployees on PTOEmployees.EmployeeNumber = ProjectManager.Employee
                             """;

                IEnumerable<PTOEmployee> empList = await connection.QueryAsync<PTOEmployee>(sql, new { Employee = supNo });
                return empList;
            }
        }

        /// <summary>
        /// Retrieves only direct supervisees as defined by Vision org structure. Filters by Supervisor Number.
        /// </summary>
        /// <param name="supNo"></param>
        public async Task<IEnumerable<PTOEmployee>> GetDirectlySupervisedEmployeesAsync(string supNo)
        {
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                string sql = """
                             SELECT DISTINCT
                                   PTOEmployees.EmployeeNumber,
                                   PTOEmployees.FirstName,
                                   PTOEmployees.LastName,
                                   PTOEmployees.Email,
                                   PTOEmployees.SupervisorNumber,
                                   PTOEmployees.SupervisorFirstName,
                                   PTOEmployees.SupervisorLastName,
                                   PTOEmployees.Status,
                                   PTOEmployees.Office,
                                   PTOEmployees.PTOAccrualRate,
                                   PTOEmployees.PTOBalance,
                                   PTOEmployees.YTDPTOTaken,
                                   PTOEmployees.YTDPTOStandard,
                                   PTOEmployees.YTDPTOOther,
                                   PTOEmployees.UtilizationActual,
                                   PTOEmployees.UtilizationTarget,
                                   PTOEmployees.UtilizationDelta,
                                   PTOEmployees.PTOPercentOfStandard
                             FROM [dbo].[GetEmployeeHierarchy] (@Employee) as ProjectManager
                             JOIN PTOEmployees on PTOEmployees.EmployeeNumber = ProjectManager.Employee
                             WHERE ProjectManager.SupervisorEmployee = @Employee
                             OR ProjectManager.Employee = @Employee
                             """;

                IEnumerable<PTOEmployee> empList = await connection.QueryAsync<PTOEmployee>(sql, new { Employee = supNo });
                return empList;
            }
        }

        public async Task AddAdmin(string empNo)
        {
            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                string sql = "INSERT INTO PTOAdmins (EmployeeNumber, IsAdmin) VALUES (@EmployeeNumber, 1)";
                await connection.QueryAsync<PTOEmployee>(sql, new { EmployeeNumber = empNo });
            }
        }

        public async Task DeleteAdmin(string empNo)
        {
            using (var connection = new SqlConnection(visionConnectionString))
            {
                await connection.OpenAsync();
                string sql = "DELETE FROM PTOAdmins WHERE EmployeeNumber = @EmployeeNumber";
                await connection.QueryAsync<PTOEmployee>(sql, new { EmployeeNumber = empNo });
            }
        }

        public async Task<IEnumerable<PTODelegate>> GetDelegatesAsync()
        {
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                string sql = """
                             SELECT [Id]
                                   ,[EmployeeNumber]
                                   ,[SupervisorNumber]
                                   ,[CreatedDate]
                                   ,[CreatedBy]
                                   ,[IsCalendar]
                                   ,[IsNotified]
                                   ,CONCAT(Employee.Name_First, ' ',Employee.Name_Last) AS [EmployeeName]
                                   ,CONCAT(Supervisor.Name_First, ' ', Supervisor.Name_Last) AS [SupervisorName]
                             FROM PTODelegate
                             JOIN _Atwell_BI_DIM_EM AS Employee ON EmployeeNumber = Employee._Pkey_EmployeeID
                             JOIN _Atwell_BI_DIM_EM AS Supervisor ON SupervisorNumber = Supervisor._PKey_EmployeeID
                             """;
                IEnumerable<PTODelegate> delegates = await connection.QueryAsync<PTODelegate>(sql);
                return delegates;
            }
        }

        /// <summary>
        /// Get PTO Delegates eligible for management of requests using the supervising employee's employeenumber
        /// </summary>
        /// <param name="id"></param>
        public async Task<IEnumerable<PTOEmployee>> GetDelegatesByIdAsync(int id)
        {
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                string sql = """
                             SELECT 
                                 [PTOEmployees].[EmployeeNumber]
                                ,[FirstName]
                                ,[LastName]
                                ,[Email]
                                ,[PTOEmployees].[SupervisorNumber]
                                ,[Status]
                                ,[Office]
                                ,[SupervisorFirstName]
                                ,[SupervisorLastName]
                                ,[PTOAccrualRate]
                                ,[PTOBalance]
                                ,[YTDPTOTaken]
                                ,[YTDPTOStandard]
                                ,[YTDPTOOther]
                                ,[YTDHolidaysTaken]
                                ,[PTOTaken3Months]
                                ,[UtilizationTarget]
                                ,[UtilizationActual]
                                ,[UtilizationDelta]
                                ,[PTOPercentOfStandard]
                             FROM [PTOEmployees]
                             JOIN PTODelegate on PTODelegate.EmployeeNumber = PTOEmployees.EmployeeNumber 
                             WHERE PTODelegate.SupervisorNumber = @Id
                             AND IsNotified = 1
                             """;
                IEnumerable<PTOEmployee> dg = await connection.QueryAsync<PTOEmployee>(sql, new { Id = id });
                return dg;
            }
        }

        /// <summary>
        /// Get PTO Delegates eligible for management of calendar using supervising employee's employeenumber
        /// </summary>
        /// <param name="id"></param>
        public async Task<IEnumerable<PTOEmployee>> GetDelegatesByIdForCalendarAsync(int id)
        {
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                string sql = """
                             SELECT 
                                 [PTOEmployees].[EmployeeNumber]
                                ,[FirstName]
                                ,[LastName]
                                ,[Email]
                                ,[PTOEmployees].[SupervisorNumber]
                                ,[Status]
                                ,[Office]
                                ,[SupervisorFirstName]
                                ,[SupervisorLastName]
                                ,[PTOAccrualRate]
                                ,[PTOBalance]
                                ,[YTDPTOTaken]
                                ,[YTDPTOStandard]
                                ,[YTDPTOOther]
                                ,[YTDHolidaysTaken]
                                ,[PTOTaken3Months]
                                ,[UtilizationTarget]
                                ,[UtilizationActual]
                                ,[UtilizationDelta]
                                ,[PTOPercentOfStandard]
                            FROM PTOEmployees
                            JOIN PTODelegate on PTODelegate.EmployeeNumber = PTOEmployees.EmployeeNumber 
                            WHERE PTODelegate.SupervisorNumber = @Id
                            AND IsCalendar = 1
                            """;
                IEnumerable<PTOEmployee> dg = await connection.QueryAsync<PTOEmployee>(sql, new { Id = id });
                return dg;
            }
        }

        public async Task DeleteDelegateAsync(int id)
        {
            string sql = $"DELETE FROM PTODelegate WHERE Id = @Id";
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                await connection.QueryAsync<PTOHoliday>(sql, new { Id = id });
            }
        }

        public async Task AddDelegateAsync(PTODelegate dg)
        {
            string sql = $"INSERT INTO PTODelegate (EmployeeNumber, SupervisorNumber, CreatedDate, CreatedBy, IsCalendar, IsNotified) VALUES (@EmployeeNumber, @SupervisorNumber, @CreatedDate, @CreatedBy, @IsCalendar, @IsNotified)";
            using (var connection = new SqlConnection(biConnectionString))
            {
                await connection.OpenAsync();
                await connection.QueryAsync<PTOHistory>(sql, new { EmployeeNumber = dg.EmployeeNumber, SupervisorNumber = dg.SupervisorNumber, CreatedDate = dg.CreatedDate, CreatedBy = dg.CreatedBy, IsCalendar = dg.IsCalendar, IsNotified = dg.IsNotified });
            }
        }
    }
}
