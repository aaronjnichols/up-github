using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services
{
    public class VisionUser
    {
        public required string Username { get; set; }
        public required string Role { get; set; }
        public required string EmployeeNumber { get; set; }
    }

    public class VisionEmployeeHierarchyEntry
    {
        public required string EmployeeNumber { get; set; }
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string HomeCompany { get; set; }
        public required string Email { get; set; }
        public required string SupervisorEmployeeNumber { get; set; }
        public required string SupervisorFirstName { get; set; }
        public required string SupervisorLastName { get; set; }
        public int HierarchyLevel { get; set; }
    }

    public class VisionService : IVisionService
    {
        private readonly IConfigurationService _configurationService;

        public VisionService(IConfigurationService configurationService)
        {
            _configurationService = configurationService;
        }

        public async Task<Result<VisionUser>> GetVisionUserFromUsername(string username)
        {
            try
            {
                using (var connection = new SqlConnection(_configurationService.VisionConnectionString))
                {
                    await connection.OpenAsync();

                    var sql = """
                    SELECT
                        Username,
                        Role,
                        Employee AS EmployeeNumber
                    FROM
                        SEUser
                    WHERE
                        Username = @Username
                    """;

                    var visionEmployee = await connection.QueryFirstOrDefaultAsync<VisionUser>(sql, new { Username = username });

                    if (visionEmployee is null)
                        return Result<VisionUser>.Failure(new Error("VISION_USER_NOT_FOUND", $"Unable to find a Vision user with username '{username}'"));

                    return Result<VisionUser>.Success(visionEmployee);
                }
            }
            catch (Exception ex)
            {
                return Result<VisionUser>.Failure(new Error("VISION_SERVICE_ERROR", $"An error occurred while retrieving Vision user data: {ex.Message}"));
            }
        }

        public async Task<Result<List<VisionEmployeeHierarchyEntry>>> GetHierarchyForEmployeeNumber(string employeeNumber)
        {
            try
            {
                using (var connection = new SqlConnection(_configurationService.VisionConnectionString))
                {
                    await connection.OpenAsync();

                    var sql = """
                    WITH EmployeeHierarchy AS
                    (
                        SELECT
                            EMMain.Employee,
                            IsNull(EMMain.PreferredName, EMMain.FirstName) as FirstName,
                            EMMain.LastName,
                            EMMain.HomeCompany,
                            EMMain.Email,
                            EMCompany.Supervisor as SupervisorEmployee,
                            IsNull(SupervisorMain.PreferredName, SupervisorMain.FirstName) as SupervisorFirstName,
                            SupervisorMain.LastName as SupervisorLastName,
                            0 AS HierarchyLevel
                        FROM
                            dbo.EMCompany
                            INNER JOIN dbo.EMMain ON EMCompany.Employee = EMMain.Employee AND EMCompany.EmployeeCompany = EMMain.HomeCompany
                            LEFT JOIN dbo.EMCompany AS SupervisorComp ON EMCompany.Supervisor = SupervisorComp.Employee AND EMCompany.EmployeeCompany = SupervisorComp.EmployeeCompany
                            LEFT JOIN dbo.EMMain AS SupervisorMain ON SupervisorComp.Employee = SupervisorMain.Employee AND SupervisorComp.EmployeeCompany = SupervisorMain.HomeCompany
                        WHERE
                            EMCompany.Status = 'A'
                            AND EMCompany.Employee = @Employee

                        UNION ALL

                        SELECT
                            EMMain.Employee,
                            IsNull(EMMain.PreferredName, EMMain.FirstName) as FirstName,
                            EMMain.LastName,
                            EMMain.HomeCompany,
                            EMMain.Email,
                            EMCompany.Supervisor as SupervisorEmployee,
                            eh.FirstName as SupervisorFirstName,
                            eh.LastName as SupervisorLastName,
                            eh.HierarchyLevel + 1
                        FROM
                            dbo.EMCompany
                            INNER JOIN dbo.EMMain ON EMCompany.Employee = EMMain.Employee AND EMCompany.EmployeeCompany = EMMain.HomeCompany
                            INNER JOIN EmployeeHierarchy as eh ON EMCompany.Supervisor = eh.Employee
                        WHERE
                            EMCompany.Status = 'A'
                    )

                    SELECT
                        Employee as EmployeeNumber,
                        FirstName,
                        LastName,
                        HomeCompany,
                        Email,
                        SupervisorEmployee as SupervisorEmployeeNumber,
                        SupervisorFirstName,
                        SupervisorLastName,
                        HierarchyLevel
                    FROM EmployeeHierarchy
                    ORDER BY HierarchyLevel, Employee
                    OPTION (MAXRECURSION 100);
                    """;

                    var visionEmployeeHierarchyEntries = (
                        await connection.QueryAsync<VisionEmployeeHierarchyEntry>(
                            sql,
                            new { Employee = employeeNumber }
                        )
                    ).AsList();

                    return Result<List<VisionEmployeeHierarchyEntry>>.Success(visionEmployeeHierarchyEntries);
                }
            }
            catch (Exception ex)
            {
                return Result<List<VisionEmployeeHierarchyEntry>>.Failure(new Error("VISION_SERVICE_ERROR", $"An error occurred while retrieving Vision hierarchy: {ex.Message}"));
            }
        }

        public async Task<Result<List<VisionUser>>> GetVisionUsersByEmployeeNumbers(IEnumerable<string> employeeNumbers)
        {
            var employees = employeeNumbers
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (employees.Length == 0)
            {
                return Result<List<VisionUser>>.Success([]);
            }

            try
            {
                using (var connection = new SqlConnection(_configurationService.VisionConnectionString))
                {
                    await connection.OpenAsync();

                    var sql = """
                    SELECT
                        Username,
                        Role,
                        Employee AS EmployeeNumber
                    FROM
                        SEUser
                    WHERE
                        Employee IN @Employees
                        AND Username IS NOT NULL
                        AND LTRIM(RTRIM(Username)) <> ''
                    """;

                    var users = (
                        await connection.QueryAsync<VisionUser>(sql, new { Employees = employees })
                    ).AsList();

                    return Result<List<VisionUser>>.Success(users);
                }
            }
            catch (Exception ex)
            {
                return Result<List<VisionUser>>.Failure(new Error("VISION_SERVICE_ERROR", $"An error occurred while retrieving Vision users by employee numbers: {ex.Message}"));
            }
        }
    }
}
