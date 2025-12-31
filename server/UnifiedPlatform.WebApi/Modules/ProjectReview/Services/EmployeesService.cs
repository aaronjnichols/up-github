using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public class EmployeesService : IEmployeesService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly string _visionConnectionString;

        public EmployeesService(IConfigurationService configurationService, IMemoryCache memoryCache)
        {
            _visionConnectionString = configurationService.VisionConnectionString;
            _memoryCache = memoryCache;
        }

        public async Task<Employee?> GetEmployeeFromUsernameOrEmployeeNumber(string usernameOrEmployeeNumber)
        {
            string cacheKey = $"EMPLOYEE_{usernameOrEmployeeNumber}";
            Employee? employee;

            if (!_memoryCache.TryGetValue(cacheKey, out employee))
            {
                using (var connection = new SqlConnection(_visionConnectionString))
                {
                    await connection.OpenAsync();

                    string sql = """
                        SELECT DISTINCT
                            EMMain.Employee as EmployeeNumber,
                            IsNull(EMMain.PreferredName, EMMain.FirstName) as FirstName,
                            EMMain.LastName,
                            EMMain.HomeCompany as Company,
                            EMMain.EMail as Email,
                            Supervisor.Employee as SupervisorEmployeeNumber,
                            IsNull(Supervisor.PreferredName, Supervisor.FirstName) as SupervisorFirstName,
                            Supervisor.LastName as SupervisorLastName
                        FROM
                            EMMain
                            JOIN SEUser on EMMain.Employee = SEUser.Employee
                            JOIN EMCompany on EMMain.Employee = EMCompany.Employee
                            JOIN EMMain as Supervisor on EMCompany.Supervisor = Supervisor.Employee
                        WHERE
                            EMMain.Employee = @UserID OR UserName = REPLACE(@UserID,'AHI\','')
                        """;

                    employee = await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { UserID = usernameOrEmployeeNumber });
                }
                _memoryCache.Set(cacheKey, employee, TimeSpan.FromHours(1));
            }

            return employee;
        }

        public async Task<bool> IsEmployeeAdmin(Employee employee)
        {
            string cacheKey = $"EMPLOYEE_IS_ADMIN_{employee.EmployeeNumber}";
            bool result = false;

            if (!_memoryCache.TryGetValue(cacheKey, out result))
            {
                using (var connection = new SqlConnection(_visionConnectionString))
                {
                    await connection.OpenAsync();

                    var query = "SELECT CustProjectReviewAdmin FROM EmployeeCustomTabFields WHERE Employee = @Employee";

                    result = await connection.QueryFirstOrDefaultAsync<string>(query, new { Employee = employee.EmployeeNumber }) == "Y";
                    _memoryCache.Set(cacheKey, result, TimeSpan.FromHours(1));
                }
            }

            return result;
        }

        public async Task<List<Employee>> GetProjectManagersUnderProjectManager(Employee employee)
        {
            string cacheKey = $"PROJECT_MANAGERS_UNDER_{employee.EmployeeNumber}";
            List<Employee>? projectManagers;

            if (!_memoryCache.TryGetValue(cacheKey, out projectManagers))
            {
                projectManagers = new List<Employee>();

                using (var connection = new SqlConnection(_visionConnectionString))
                {
                    await connection.OpenAsync();

                    string sql = """
                        SELECT DISTINCT
                            *
                        FROM
                        (
                            SELECT DISTINCT
                                ProjectManager.Employee as EmployeeNumber,
                                ProjectManager.FirstName,
                                ProjectManager.LastName,
                                ProjectManager.HomeCompany as Company,
                                ProjectManager.SupervisorEmployee as SupervisorEmployeeNumber,
                                ProjectManager.SupervisorFirstName,
                                ProjectManager.SupervisorLastName
                            FROM
                                dbo.GetEmployeeHierarchy(@Employee) as ProjectManager
                                JOIN PR on Employee = PR.ProjMgr
                            WHERE
                                (PR.Status = 'A' OR PR.Status = 'I')

                            UNION ALL
                            SELECT DISTINCT
                                EM.Employee as EmployeeNumber,
                                IsNull(EM.PreferredName, EM.FirstName) as FirstName,
                                EM.LastName,
                                EM.HomeCompany as Company,
                                Supervisor.Employee as SupervisorEmployeeNumber,
                                IsNull(Supervisor.PreferredName, Supervisor.FirstName) as SupervisorFirstName,
                                Supervisor.LastName as SupervisorLastName
                            FROM
                                Employees_Internal
                                JOIN EM on Employees_Internal.custEmployee = EM.Employee
                                JOIN EM as Supervisor on EM.Supervisor = Supervisor.Employee
                            WHERE
                                Employees_Internal.Employee = @Employee
                                AND Employees_Internal.custRole = 'PMPR Review'
                        ) as ProjectManagers
                        ORDER BY ProjectManagers.LastName, ProjectManagers.FirstName
                        """;
                    projectManagers = (await connection.QueryAsync<Employee>(sql, new { Employee = employee.EmployeeNumber })).AsList();
                    _memoryCache.Set(cacheKey, projectManagers, TimeSpan.FromHours(1));
                }
            }

            return projectManagers!;
        }

        public async Task<List<Employee>> GetEmployeesUnderProjectManager(string employeeNumber)
        {
            string cacheKey = $"EMPLOYEE_Employees_{employeeNumber}";
            List<Employee>? projectManagers;

            if (!_memoryCache.TryGetValue(cacheKey, out projectManagers))
            {
                using (var connection = new SqlConnection(_visionConnectionString))
                {
                    await connection.OpenAsync();

                    string sql = """
                                 SELECT DISTINCT
                                     *
                                 FROM
                                 (
                                     SELECT DISTINCT
                                         ProjectManager.Employee as EmployeeNumber,
                                         ProjectManager.FirstName,
                                         ProjectManager.LastName,
                                         ProjectManager.HomeCompany as Company,
                                         ProjectManager.SupervisorEmployee as SupervisorEmployeeNumber,
                                         ProjectManager.SupervisorFirstName,
                                         ProjectManager.SupervisorLastName
                                     FROM
                                         dbo.GetEmployeeHierarchy(@Employee) as ProjectManager
                                 
                                     UNION ALL
                                     SELECT DISTINCT
                                         EM.Employee as EmployeeNumber,
                                         IsNull(EM.PreferredName, EM.FirstName) as FirstName,
                                         EM.LastName,
                                         EM.HomeCompany as Company,
                                         Supervisor.Employee as SupervisorEmployeeNumber,
                                         IsNull(Supervisor.PreferredName, Supervisor.FirstName) as SupervisorFirstName,
                                         Supervisor.LastName as SupervisorLastName
                                     FROM
                                         Employees_Internal
                                         JOIN EM on Employees_Internal.custEmployee = EM.Employee
                                         JOIN EM as Supervisor on EM.Supervisor = Supervisor.Employee
                                     WHERE
                                         Employees_Internal.Employee = @Employee
                                         AND Employees_Internal.custRole = 'Project Manager'
                                 ) as ProjectManagers
                                 ORDER BY ProjectManagers.LastName, ProjectManagers.FirstName
                                 """;
                    projectManagers = (await connection.QueryAsync<Employee>(sql, new { Employee = employeeNumber })).AsList();
                }

                _memoryCache.Set(cacheKey, projectManagers, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));
            }

            return projectManagers!;
        }
    }
}
