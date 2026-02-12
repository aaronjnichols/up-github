using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public class EmployeesService : IEmployeesService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly string _BIConnectionString;
        private readonly string _visionConnectionString;

        public EmployeesService(IConfigurationService configurationService, IMemoryCache memoryCache)
        {
            _BIConnectionString = configurationService.BIConnectionString;
            _visionConnectionString = configurationService.VisionConnectionString;
            _memoryCache = memoryCache;
        }

        public async Task<Result<Employee>> GetEmployeeFromUsernameOrEmployeeNumber(string usernameOrEmployeeNumber)
        {
            string cacheKey = $"EMPLOYEE_{usernameOrEmployeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out Employee? employee) && employee is not null)
            {
                return Result.Success(employee);
            }

            using (var connection = new SqlConnection(_BIConnectionString))
            {
                await connection.OpenAsync();

                string sql = """
                    SELECT DISTINCT
                        _Atwell_BI_DIM_EM._Pkey_EmployeeID as EmployeeNumber,
                        IsNull(_Atwell_BI_DIM_EM.Name_PreferredFirst, _Atwell_BI_DIM_EM.Name_First) as FirstName,
                        _Atwell_BI_DIM_EM.Name_Last AS LastName,
                        LEFT(_Atwell_BI_DIM_EM.OrgID, 2) as Company,
                        _Atwell_BI_DIM_EM.Email,
                        Supervisor._Pkey_EmployeeID as SupervisorEmployeeNumber,
                        IsNull(Supervisor.Name_PreferredFirst, Supervisor.Name_First) as SupervisorFirstName,
                        Supervisor.Name_Last as SupervisorLastName
                    FROM
                        _Atwell_BI_DIM_EM
                        JOIN _Atwell_BI_DIM_EM as Supervisor on _Atwell_BI_DIM_EM.SupervisorID = Supervisor._Pkey_EmployeeID
                    WHERE
                        _Atwell_BI_DIM_EM._Pkey_EmployeeID = @UserId 
                        OR SUBSTRING(_Atwell_BI_DIM_EM.Email, 0, CHARINDEX('@', _Atwell_BI_DIM_EM.Email)) = SUBSTRING(@UserId, CHARINDEX('\', @UserId) + 1, LEN(@UserId))
                    """;

                employee = await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { UserID = usernameOrEmployeeNumber });
            }

            if (employee is null)
            {
                return Result.Failure<Employee>(Error.NotFound("Employee", usernameOrEmployeeNumber));
            }

            _memoryCache.Set(cacheKey, employee, TimeSpan.FromHours(1));
            return Result.Success(employee);
        }

        public async Task<Result<bool>> IsEmployeeAdmin(Employee employee)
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

            return Result.Success(result);
        }

        public async Task<Result<List<Employee>>> GetProjectManagersUnderProjectManager(string employeeNumber)
        {
            string cacheKey = $"PROJECT_MANAGERS_UNDER_{employeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out List<Employee>? projectManagers) && projectManagers is not null)
            {
                return Result.Success(projectManagers);
            }

            projectManagers = new List<Employee>();

            using (var connection = new SqlConnection(_BIConnectionString))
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
                            JOIN _Atwell_BI_DIM_PR on ProjectManager.Employee = _Atwell_BI_DIM_PR.LL_ProjectManagerID
                        WHERE
                            (_Atwell_BI_DIM_PR.LL_Status = 'Active' OR _Atwell_BI_DIM_PR.LL_Status = 'Inactive')
                        UNION ALL
                        SELECT DISTINCT
                            _Atwell_BI_DIM_EM._Pkey_EmployeeID as EmployeeNumber,
                            IsNull(_Atwell_BI_DIM_EM.Name_PreferredFirst, _Atwell_BI_DIM_EM.Name_First) as FirstName,
                            _Atwell_BI_DIM_EM.Name_Last,
                            LEFT(_Atwell_BI_DIM_EM.OrgID, 2) as Company,
                            Supervisor._Pkey_EmployeeID as SupervisorEmployeeNumber,
                            IsNull(Supervisor.Name_PreferredFirst, Supervisor.Name_First) as SupervisorFirstName,
                            Supervisor.Name_Last as SupervisorLastName
                        FROM
                            Vision.dbo.Employees_Internal
                            JOIN _Atwell_BI_DIM_EM on Employees_Internal.custEmployee = _Atwell_BI_DIM_EM._Pkey_EmployeeID
                            JOIN _Atwell_BI_DIM_EM as Supervisor on _Atwell_BI_DIM_EM.SupervisorID = Supervisor._Pkey_EmployeeID
                        WHERE
                            Employees_Internal.Employee = @Employee
                            AND Employees_Internal.custRole = 'PMPR Review'
                    ) as ProjectManagers
                    ORDER BY ProjectManagers.LastName, ProjectManagers.FirstName
                    """;
                projectManagers = (await connection.QueryAsync<Employee>(sql, new { Employee = employeeNumber })).AsList();
                _memoryCache.Set(cacheKey, projectManagers, TimeSpan.FromHours(1));
            }

            return Result.Success(projectManagers);
        }

        public async Task<Result<List<Employee>>> GetEmployeesUnderProjectManager(string employeeNumber)
        {
            string cacheKey = $"EMPLOYEE_Employees_{employeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out List<Employee>? projectManagers) && projectManagers is not null)
            {
                return Result.Success(projectManagers);
            }

            using (var connection = new SqlConnection(_BIConnectionString))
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
                                    _Atwell_BI_DIM_EM._Pkey_EmployeeID as EmployeeNumber,
                                     IsNull(_Atwell_BI_DIM_EM.Name_PreferredFirst, _Atwell_BI_DIM_EM.Name_First) as FirstName,
                                     _Atwell_BI_DIM_EM.Name_Last,
                                     LEFT(_Atwell_BI_DIM_EM.OrgID, 2) as Company,
                                     Supervisor._Pkey_EmployeeID as SupervisorEmployeeNumber,
                                     IsNull(Supervisor.Name_PreferredFirst, Supervisor.Name_First) as SupervisorFirstName,
                                     Supervisor.Name_Last as SupervisorLastName
                                 FROM
                                     Vision.dbo.Employees_Internal
                                     JOIN _Atwell_BI_DIM_EM on Employees_Internal.custEmployee = _Atwell_BI_DIM_EM._Pkey_EmployeeID
                                     JOIN _Atwell_BI_DIM_EM as Supervisor on _Atwell_BI_DIM_EM.SupervisorID = Supervisor._Pkey_EmployeeID
                                 WHERE
                                     Employees_Internal.Employee = @Employee
                                     AND Employees_Internal.custRole = 'Project Manager'
                             ) as ProjectManagers
                             ORDER BY ProjectManagers.LastName, ProjectManagers.FirstName
                             """;
                projectManagers = (await connection.QueryAsync<Employee>(sql, new { Employee = employeeNumber })).AsList();
            }

            _memoryCache.Set(cacheKey, projectManagers, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));

            return Result.Success(projectManagers!);
        }
    }
}
