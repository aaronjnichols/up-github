using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO.Services
{
    public class EmployeesService : IEmployeesService
    {
        private readonly string biConnectionString;

        public EmployeesService(IConfigurationService configurationService)
        {
            biConnectionString = configurationService.BIConnectionString;
        }

        public async Task<Result<IEnumerable<PTOEmployeesViewModel>>> GetEmployeesAsync()
        {
            string sql = "SELECT FirstName, LastName, EmployeeNumber FROM PTOEmployees ORDER BY LastName, FirstName";
            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            var empList = await connection.QueryAsync<PTOEmployeesViewModel>(sql);
            return empList.ToList();
        }

        public async Task<Result<PTOEmployee>> GetEmployeeByIdOrUsernameAsync(string idOrUsername)
        {
            if (string.IsNullOrWhiteSpace(idOrUsername))
                return Error.Validation("Employee ID or username is required.");

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            string sql = "SELECT * FROM PTOEmployees WHERE Email LIKE @Username + '@%' OR EmployeeNumber = @Username";
            var emp = await connection.QueryFirstOrDefaultAsync<PTOEmployee>(sql, new { Username = idOrUsername });

            return emp is not null
                ? emp
                : Error.NotFound("Employee", idOrUsername);
        }

        public async Task<Result<IEnumerable<PTOEmployee>>> GetEmployeesByIdAsync(List<string> employees)
        {
            if (employees is null || employees.Count == 0)
                return Error.Validation("At least one employee ID is required.");

            string sql = "SELECT * FROM PTOEmployees WHERE EmployeeNumber IN @Employees ORDER BY LastName, FirstName";

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            var emps = await connection.QueryAsync<PTOEmployee>(sql, new { Employees = employees });
            return emps.ToList();
        }

        /// <summary>
        /// Checks if Employee has "Dir" or "President" in title
        /// </summary>
        /// <param name="empNo"></param>
        /// <returns></returns>
        public async Task<Result<bool>> EmployeeIsDirectorAsync(string empNo)
        {
            if (string.IsNullOrWhiteSpace(empNo))
                return Error.Validation("Employee number is required.");

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            string sql = "SELECT Title FROM _Atwell_BI_DIM_EM WHERE _Pkey_EmployeeID LIKE @EmployeeNumber AND (Title LIKE '%dir%' OR Title LIKE '%president%')";
            var result = (await connection.QueryAsync(sql, new { EmployeeNumber = empNo })).FirstOrDefault();
            return result is not null;
        }

        /// <summary>
        /// Retrieves list of all downstream supervised employees as defined by Vision org structure. Filters by Supervisor Number.
        /// </summary>
        /// <param name="supNo"></param>
        public async Task<Result<IEnumerable<PTOEmployee>>> GetEmployeesUnderSupervisorAsync(string supNo)
        {
            if (string.IsNullOrWhiteSpace(supNo))
                return Error.Validation("Supervisor number is required.");

            using var connection = new SqlConnection(biConnectionString);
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
                         ORDER BY PTOEmployees.LastName, PTOEmployees.FirstName
                         """;

            var empList = await connection.QueryAsync<PTOEmployee>(sql, new { Employee = supNo });
            return empList.ToList();
        }

        /// <summary>
        /// Retrieves only direct supervisees as defined by Vision org structure. Filters by Supervisor Number.
        /// </summary>
        /// <param name="supNo"></param>
        public async Task<Result<IEnumerable<PTOEmployee>>> GetDirectlySupervisedEmployeesAsync(string supNo)
        {
            if (string.IsNullOrWhiteSpace(supNo))
                return Error.Validation("Supervisor number is required.");

            using var connection = new SqlConnection(biConnectionString);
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
                         ORDER BY PTOEmployees.LastName, PTOEmployees.FirstName
                         """;

            var empList = await connection.QueryAsync<PTOEmployee>(sql, new { Employee = supNo });
            return empList.ToList();
        }

        public async Task<Result<IEnumerable<PTODelegate>>> GetDelegatesAsync()
        {
            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            string sql = """
                         SELECT [Id]
                               ,[EmployeeNumber]
                               ,[SupervisorNumber]
                               ,[CreatedDate]
                               ,[CreatedDateMs]
                               ,[CreatedBy]
                               ,[IsCalendar]
                               ,[IsNotified]
                               ,CONCAT(Employee.Name_First, ' ',Employee.Name_Last) AS [EmployeeName]
                               ,CONCAT(Supervisor.Name_First, ' ', Supervisor.Name_Last) AS [SupervisorName]
                         FROM PTODelegate
                         JOIN _Atwell_BI_DIM_EM AS Employee ON EmployeeNumber = Employee._Pkey_EmployeeID
                         JOIN _Atwell_BI_DIM_EM AS Supervisor ON SupervisorNumber = Supervisor._PKey_EmployeeID
                         """;
            var delegates = await connection.QueryAsync<PTODelegate>(sql);
            return delegates.ToList();
        }

        /// <summary>
        /// Get PTO Delegates eligible for management of requests using the supervising employee's employeenumber
        /// </summary>
        /// <param name="id"></param>
        public async Task<Result<IEnumerable<PTOEmployee>>> GetDelegatesByIdAsync(int id)
        {
            using var connection = new SqlConnection(biConnectionString);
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
            var dg = await connection.QueryAsync<PTOEmployee>(sql, new { Id = id });
            return dg.ToList();
        }

        /// <summary>
        /// Get PTO Delegates eligible for management of calendar using supervising employee's employeenumber
        /// </summary>
        /// <param name="id"></param>
        public async Task<Result<IEnumerable<PTOEmployee>>> GetDelegatesByIdForCalendarAsync(int id)
        {
            using var connection = new SqlConnection(biConnectionString);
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
            var dg = await connection.QueryAsync<PTOEmployee>(sql, new { Id = id });
            return dg.ToList();
        }

        public async Task<Result> DeleteDelegateAsync(int id)
        {
            string sql = "DELETE FROM PTODelegate WHERE Id = @Id";
            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });

            return rowsAffected > 0
                ? Result.Success()
                : Error.NotFound("PTO Delegate", id);
        }

        public async Task<Result> AddDelegateAsync(PTODelegate dg)
        {
            if (dg is null)
                return Error.Validation("Delegate cannot be null.");

            if (string.IsNullOrWhiteSpace(dg.EmployeeNumber))
                return Error.Validation("Employee number is required.");

            if (string.IsNullOrWhiteSpace(dg.SupervisorNumber))
                return Error.Validation("Supervisor number is required.");

            dg.CreatedDateMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            string sql = "INSERT INTO PTODelegate (EmployeeNumber, SupervisorNumber, CreatedDate, CreatedDateMs, CreatedBy, IsCalendar, IsNotified) VALUES (@EmployeeNumber, @SupervisorNumber, @CreatedDate, @CreatedDateMs, @CreatedBy, @IsCalendar, @IsNotified)";
            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            await connection.ExecuteAsync(sql, new
            {
                dg.EmployeeNumber,
                dg.SupervisorNumber,
                dg.CreatedDateMs,
                dg.CreatedBy,
                dg.IsCalendar,
                dg.IsNotified
            });
            return Result.Success();
        }
    }
}
