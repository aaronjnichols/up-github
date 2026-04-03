using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO.Services
{
    public class EmployeesService : IEmployeesService
    {
        private readonly string biConnectionString;
        private readonly string visionConnectionString;
        private readonly IMemoryCache _memoryCache;

        public EmployeesService(IConfigurationService configurationService, IMemoryCache memoryCache)
        {
            biConnectionString = configurationService.BIConnectionString;
            visionConnectionString = configurationService.VisionConnectionString;
            _memoryCache = memoryCache;
        }

        public async Task<Result<IEnumerable<PTOEmployeesViewModel>>> GetEmployeesAsync()
        {
            string cacheKey = "PTO_ALL_EMPLOYEES";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PTOEmployeesViewModel>? cachedEmployees) && cachedEmployees is not null)
            {
                return cachedEmployees.ToList();
            }

            string sql = "SELECT FirstName, LastName, EmployeeNumber FROM PTOEmployees ORDER BY LastName, FirstName";
            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            var empList = await connection.QueryAsync<PTOEmployeesViewModel>(sql);
            var empListResult = empList.ToList();

            _memoryCache.Set(cacheKey, empListResult, TimeSpan.FromMinutes(30));

            return empListResult;
        }

        public async Task<Result<PTOEmployee>> GetEmployeeByIdOrUsernameAsync(string idOrUsername)
        {
            if (string.IsNullOrWhiteSpace(idOrUsername))
                return Error.Validation("Employee ID or username is required.");

            string cacheKey = $"PTO_EMPLOYEE_{idOrUsername}";

            if (_memoryCache.TryGetValue(cacheKey, out PTOEmployee? cachedEmployee) && cachedEmployee is not null)
            {
                return Result.Success(cachedEmployee);
            }

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            string sql = "SELECT * FROM PTOEmployees WHERE Email LIKE @Username + '@%' OR EmployeeNumber = @Username";
            var emp = await connection.QueryFirstOrDefaultAsync<PTOEmployee>(sql, new { Username = idOrUsername });

            if (emp is null)
            {
                return Error.NotFound("Employee", idOrUsername);
            }

            _memoryCache.Set(cacheKey, emp, TimeSpan.FromHours(1));

            return emp;
        }

        public async Task<Result<IEnumerable<PTOEmployee>>> GetEmployeesByIdAsync(List<string> employees)
        {
            if (employees is null || employees.Count == 0)
                return Error.Validation("At least one employee ID is required.");

            string employeeKey = string.Join("_", employees.OrderBy(e => e));
            string cacheKey = $"PTO_EMPLOYEES_BY_IDS_{employeeKey}";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PTOEmployee>? cachedEmployees) && cachedEmployees is not null)
            {
                return cachedEmployees.ToList();
            }

            string sql = "SELECT * FROM PTOEmployees WHERE EmployeeNumber IN @Employees ORDER BY LastName, FirstName";

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            var emps = await connection.QueryAsync<PTOEmployee>(sql, new { Employees = employees });
            var empsResult = emps.ToList();

            _memoryCache.Set(cacheKey, empsResult, TimeSpan.FromMinutes(30));

            return empsResult;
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

            string cacheKey = $"PTO_EMPLOYEE_IS_DIRECTOR_{empNo}";

            if (_memoryCache.TryGetValue(cacheKey, out bool cachedResult))
            {
                return cachedResult;
            }

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            string sql = "SELECT Title FROM _Atwell_BI_DIM_EM WHERE _Pkey_EmployeeID LIKE @EmployeeNumber AND (Title LIKE '%dir%' OR Title LIKE '%president%')";
            var result = (await connection.QueryAsync(sql, new { EmployeeNumber = empNo })).FirstOrDefault();
            bool isDirector = result is not null;

            _memoryCache.Set(cacheKey, isDirector, TimeSpan.FromHours(1));

            return isDirector;
        }

        /// <summary>
        /// Retrieves downstream supervised employees up to two org levels from the base supervisor.
        /// </summary>
        /// <param name="supNo"></param>
        public async Task<Result<IEnumerable<PTOEmployee>>> GetIndirectlySupervisedEmployeesAsync(string supNo)
        {
            string cacheKey = $"PTO_EMPLOYEES_UNDER_SUPERVISOR_TWO_LEVELS_{supNo}";
            return await GetSupervisedEmployeesAsync(supNo, cacheKey, maxLevelsFromSeed: 1);
        }

        public async Task<Result<IEnumerable<PTOEmployee>>> GetEmployeesUnderSupervisorAsync(string supNo)
        {
            string cacheKey = $"PTO_EMPLOYEES_UNDER_SUPERVISOR_{supNo}";
            return await GetSupervisedEmployeesAsync(supNo, cacheKey, maxLevelsFromSeed: null);
        }

        /// <summary>
        /// Retrieves supervised employees from Vision and expands by hierarchy depth.
        /// </summary>
        /// <param name="supNo"></param>
        /// <param name="cacheKey"></param>
        /// <param name="maxLevelsFromSeed">Null = unbounded downstream (Directors), 1 = one org level beyond seed.</param>
        private async Task<Result<IEnumerable<PTOEmployee>>> GetSupervisedEmployeesAsync(string supNo, string cacheKey, int? maxLevelsFromSeed)
        {
            if (string.IsNullOrWhiteSpace(supNo))
                return Error.Validation("Supervisor number is required.");

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PTOEmployee>? cachedEmployees) && cachedEmployees is not null)
            {
                return cachedEmployees.ToList();
            }

            using var connection = new SqlConnection(visionConnectionString);
            await connection.OpenAsync();
            string sql = """
                         DROP TABLE IF EXISTS #Visited;
                         DROP TABLE IF EXISTS #Frontier;
                         DROP TABLE IF EXISTS #Next;

                         CREATE TABLE #Visited
                         (
                             EmployeeNumber varchar(20) NOT NULL PRIMARY KEY
                         );

                         CREATE TABLE #Frontier
                         (
                             EmployeeNumber varchar(20) NOT NULL PRIMARY KEY
                         );

                         CREATE TABLE #Next
                         (
                             EmployeeNumber varchar(20) NOT NULL PRIMARY KEY
                         );

                         DECLARE @BaseEmployee varchar(20) = @Employee;
                         DECLARE @Role varchar(255) = 'PMPR Review';
                         DECLARE @CurrentDepth int = 0;

                         ;WITH SeedEmployees AS (
                             SELECT DISTINCT X.EmployeeNumber
                             FROM
                             (
                                 SELECT ProjectManager.Employee AS EmployeeNumber
                                 FROM dbo.GetEmployeeHierarchy(@BaseEmployee) AS ProjectManager
                                 WHERE ProjectManager.SupervisorEmployee = @BaseEmployee

                                 UNION ALL

                                 SELECT ProjectManager.Employee AS EmployeeNumber
                                 FROM dbo.GetEmployeeHierarchy(@BaseEmployee) AS ProjectManager
                                 JOIN PR ON PR.ProjMgr = ProjectManager.Employee
                                 WHERE PR.Status IN ('A', 'I')

                                 UNION ALL

                                 SELECT EM.Employee AS EmployeeNumber
                                 FROM Employees_Internal EI
                                 JOIN EM ON EI.custEmployee = EM.Employee
                                 WHERE EI.Employee = @BaseEmployee
                                   AND EI.custRole = @Role

                                 UNION ALL

                                 SELECT @BaseEmployee AS EmployeeNumber
                             ) X
                             WHERE NULLIF(X.EmployeeNumber, '') IS NOT NULL
                         )
                         INSERT INTO #Visited (EmployeeNumber)
                         SELECT EmployeeNumber
                         FROM SeedEmployees;

                         INSERT INTO #Frontier (EmployeeNumber)
                         SELECT EmployeeNumber FROM #Visited;

                         WHILE 1 = 1
                         BEGIN
                             IF @MaxLevelsFromSeed IS NOT NULL AND @CurrentDepth >= @MaxLevelsFromSeed
                                 BREAK;

                             TRUNCATE TABLE #Next;

                             INSERT INTO #Next (EmployeeNumber)
                             SELECT DISTINCT Y.EmployeeNumber
                             FROM
                             (
                                 SELECT ProjectManager.Employee AS EmployeeNumber
                                 FROM #Frontier F
                                 CROSS APPLY dbo.GetEmployeeHierarchy(F.EmployeeNumber) AS ProjectManager
                                 WHERE ProjectManager.SupervisorEmployee = F.EmployeeNumber

                                 UNION ALL

                                 SELECT EM.Employee AS EmployeeNumber
                                 FROM #Frontier F
                                 JOIN Employees_Internal EI
                                     ON EI.Employee = F.EmployeeNumber
                                    AND EI.custRole = @Role
                                 JOIN EM
                                     ON EM.Employee = EI.custEmployee
                             ) Y
                             WHERE NULLIF(Y.EmployeeNumber, '') IS NOT NULL
                               AND NOT EXISTS
                               (
                                   SELECT 1
                                   FROM #Visited V
                                   WHERE V.EmployeeNumber = Y.EmployeeNumber
                               );

                             IF @@ROWCOUNT = 0
                                 BREAK;

                             INSERT INTO #Visited (EmployeeNumber)
                             SELECT EmployeeNumber FROM #Next;

                             TRUNCATE TABLE #Frontier;
                             INSERT INTO #Frontier (EmployeeNumber)
                             SELECT EmployeeNumber FROM #Next;

                             SET @CurrentDepth = @CurrentDepth + 1;
                         END

                         SELECT
                             EM.Employee AS EmployeeNumber,
                             ISNULL(EM.PreferredName, EM.FirstName) AS FirstName,
                             EM.LastName,
                             EM.EMail AS Email,
                             EM.Supervisor AS SupervisorNumber,
                             ISNULL(Supervisor.PreferredName, Supervisor.FirstName) AS SupervisorFirstName,
                             Supervisor.LastName AS SupervisorLastName,
                             EM.Status AS Status
                         FROM #Visited V
                         JOIN EM ON EM.Employee = V.EmployeeNumber
                         LEFT JOIN EM AS Supervisor ON Supervisor.Employee = EM.Supervisor
                         ORDER BY EM.LastName, ISNULL(EM.PreferredName, EM.FirstName);
                         """;

            var empList = await connection.QueryAsync<PTOEmployee>(sql, new { Employee = supNo, MaxLevelsFromSeed = maxLevelsFromSeed });
            var empListResult = empList.ToList();

            _memoryCache.Set(cacheKey, empListResult, TimeSpan.FromMinutes(30));

            return empListResult;
        }

        /// <summary>
        /// Retrieves only direct supervisees as defined by Vision org structure. Filters by Supervisor Number.
        /// </summary>
        /// <param name="supNo"></param>
        public async Task<Result<IEnumerable<PTOEmployee>>> GetDirectlySupervisedEmployeesAsync(string supNo)
        {
            if (string.IsNullOrWhiteSpace(supNo))
                return Error.Validation("Supervisor number is required.");

            string cacheKey = $"PTO_DIRECTLY_SUPERVISED_EMPLOYEES_{supNo}";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PTOEmployee>? cachedEmployees) && cachedEmployees is not null)
            {
                return cachedEmployees.ToList();
            }

            using var connection = new SqlConnection(visionConnectionString);
            await connection.OpenAsync();
            string sql = """
                         ;WITH DirectEmployees AS (
                             SELECT DISTINCT
                                 ProjectManager.Employee AS EmployeeNumber
                             FROM dbo.GetEmployeeHierarchy(@Employee) AS ProjectManager
                             WHERE ProjectManager.SupervisorEmployee = @Employee

                             UNION ALL

                             SELECT DISTINCT
                                 ProjectManager.Employee AS EmployeeNumber
                             FROM dbo.GetEmployeeHierarchy(@Employee) AS ProjectManager
                             JOIN PR ON PR.ProjMgr = ProjectManager.Employee
                             WHERE PR.Status IN ('A', 'I')

                             UNION ALL

                             SELECT DISTINCT
                                 EM.Employee AS EmployeeNumber
                             FROM Employees_Internal
                             JOIN EM ON Employees_Internal.custEmployee = EM.Employee
                             WHERE Employees_Internal.Employee = @Employee
                               AND Employees_Internal.custRole = 'PMPR Review'

                             UNION ALL

                             SELECT @Employee AS EmployeeNumber
                         ),
                         DistinctDirectEmployees AS (
                             SELECT DISTINCT EmployeeNumber
                             FROM DirectEmployees
                             WHERE NULLIF(EmployeeNumber, '') IS NOT NULL
                         )
                         SELECT
                             EM.Employee AS EmployeeNumber,
                             ISNULL(EM.PreferredName, EM.FirstName) AS FirstName,
                             EM.LastName,
                             EM.EMail AS Email,
                             EM.Supervisor AS SupervisorNumber,
                             ISNULL(Supervisor.PreferredName, Supervisor.FirstName) AS SupervisorFirstName,
                             Supervisor.LastName AS SupervisorLastName,
                             EM.Status AS Status
                         FROM DistinctDirectEmployees
                         JOIN EM ON EM.Employee = DistinctDirectEmployees.EmployeeNumber
                         LEFT JOIN EM AS Supervisor ON Supervisor.Employee = EM.Supervisor
                         ORDER BY EM.LastName, ISNULL(EM.PreferredName, EM.FirstName)
                         """;

            var empList = await connection.QueryAsync<PTOEmployee>(sql, new { Employee = supNo });
            var empListResult = empList.ToList();

            _memoryCache.Set(cacheKey, empListResult, TimeSpan.FromMinutes(30));

            return empListResult;
        }

        public async Task<Result<IEnumerable<string>>> GetAssociationSupervisorNumbersAsync(string employeeNumber)
        {
            if (string.IsNullOrWhiteSpace(employeeNumber))
                return Error.Validation("Employee number is required.");

            string cacheKey = $"PTO_ASSOCIATION_SUPERVISORS_{employeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<string>? cachedSupervisors) && cachedSupervisors is not null)
            {
                return cachedSupervisors.ToList();
            }

            using var connection = new SqlConnection(visionConnectionString);
            await connection.OpenAsync();
            string sql = """
                         SELECT DISTINCT
                             Employees_Internal.custEmployee AS SupervisorNumber
                         FROM Employees_Internal
                         WHERE Employees_Internal.Employee = @Employee
                           AND Employees_Internal.custRole = 'PMPR Review'
                           AND NULLIF(Employees_Internal.custEmployee, '') IS NOT NULL
                         """;

            var supervisors = await connection.QueryAsync<string>(sql, new { Employee = employeeNumber });
            var supervisorsResult = supervisors
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            _memoryCache.Set(cacheKey, supervisorsResult, TimeSpan.FromMinutes(30));

            return supervisorsResult;
        }

        public async Task<Result<IEnumerable<PTODelegate>>> GetDelegatesAsync()
        {
            string cacheKey = "PTO_ALL_DELEGATES";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PTODelegate>? cachedDelegates) && cachedDelegates is not null)
            {
                return cachedDelegates.ToList();
            }

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            string sql = """
                         SELECT
                             PTODelegate.[Id],
                             PTODelegate.[EmployeeNumber],
                             PTODelegate.[SupervisorNumber],
                             PTODelegate.[CreatedDate],
                             PTODelegate.[CreatedDateMs],
                             PTODelegate.[CreatedBy],
                             PTODelegate.[IsCalendar],
                             PTODelegate.[IsNotified],
                             CONCAT(Employee.Name_First, ' ', Employee.Name_Last) AS [EmployeeName],
                             CONCAT(Supervisor.Name_First, ' ', Supervisor.Name_Last) AS [SupervisorName]
                         FROM PTODelegate
                         JOIN _Atwell_BI_DIM_EM AS Employee ON PTODelegate.EmployeeNumber = Employee._Pkey_EmployeeID
                         JOIN _Atwell_BI_DIM_EM AS Supervisor ON PTODelegate.SupervisorNumber = Supervisor._PKey_EmployeeID
                         """;
            var delegates = await connection.QueryAsync<PTODelegate>(sql);
            var delegatesList = delegates.ToList();

            _memoryCache.Set(cacheKey, delegatesList, TimeSpan.FromHours(1));

            return delegatesList;
        }

        /// <summary>
        /// Get PTO Delegates eligible for management of requests using the supervising employee's employeenumber
        /// </summary>
        /// <param name="id"></param>
        public async Task<Result<IEnumerable<PTOEmployee>>> GetDelegatesByIdAsync(int id)
        {
            string cacheKey = $"PTO_DELEGATES_BY_ID_{id}";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PTOEmployee>? cachedDelegates) && cachedDelegates is not null)
            {
                return cachedDelegates.ToList();
            }

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            string sql = """
                         WITH BaseSupervisorChain AS (
                             SELECT
                                 PTOEmployees.SupervisorNumber AS EmployeeNumber,
                                 CAST(CONCAT('>', PTOEmployees.EmployeeNumber, '>', PTOEmployees.SupervisorNumber, '>') AS NVARCHAR(MAX)) AS ChainPath
                             FROM PTOEmployees
                             WHERE PTOEmployees.EmployeeNumber = @Id
                                 AND NULLIF(PTOEmployees.SupervisorNumber, '') IS NOT NULL
                             UNION ALL
                             SELECT
                                 Parent.SupervisorNumber AS EmployeeNumber,
                                 CAST(CONCAT(Chain.ChainPath, Parent.SupervisorNumber, '>') AS NVARCHAR(MAX)) AS ChainPath
                             FROM PTOEmployees AS Parent
                             JOIN BaseSupervisorChain AS Chain ON Parent.EmployeeNumber = Chain.EmployeeNumber
                             WHERE NULLIF(Parent.SupervisorNumber, '') IS NOT NULL
                                 AND CHARINDEX(CONCAT('>', Parent.SupervisorNumber, '>'), Chain.ChainPath) = 0
                         ),
                         BaseSupervisorSet AS (
                             SELECT DISTINCT BaseSupervisorChain.EmployeeNumber
                             FROM BaseSupervisorChain
                         ),
                         FilteredAssociationEmployees AS (
                             SELECT Associated.EmployeeNumber
                             FROM Vision.dbo.Employees_Internal AS Employees_Internal
                             JOIN PTOEmployees AS Associated ON Associated.EmployeeNumber = Employees_Internal.custEmployee
                             LEFT JOIN BaseSupervisorSet AS Chain ON Chain.EmployeeNumber = Associated.SupervisorNumber
                             WHERE Employees_Internal.Employee = @Id
                                 AND NULLIF(Employees_Internal.custEmployee, '') IS NOT NULL
                                 AND Chain.EmployeeNumber IS NULL
                         ),
                         TeamAssociations AS (
                             SELECT PTODelegate.EmployeeNumber
                             FROM PTODelegate
                             WHERE PTODelegate.SupervisorNumber = @Id
                                 AND PTODelegate.IsNotified = 1
                             UNION
                             SELECT EmployeeNumber
                             FROM FilteredAssociationEmployees
                         )
                         SELECT
                             [PTOEmployees].[EmployeeNumber]
                            ,[FirstName]
                            ,[LastName]
                            ,[Email]
                            ,[PTOEmployees].[SupervisorNumber]
                            ,[Status]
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
                         JOIN TeamAssociations ON TeamAssociations.EmployeeNumber = PTOEmployees.EmployeeNumber
                         """;
            var dg = await connection.QueryAsync<PTOEmployee>(sql, new { Id = id });
            var dgResult = dg.ToList();

            _memoryCache.Set(cacheKey, dgResult, TimeSpan.FromHours(1));

            return dgResult;
        }

        /// <summary>
        /// Get PTO Delegates eligible for management of calendar using supervising employee's employeenumber
        /// </summary>
        /// <param name="id"></param>
        public async Task<Result<IEnumerable<PTOEmployee>>> GetDelegatesByIdForCalendarAsync(int id)
        {
            string cacheKey = $"PTO_DELEGATES_BY_ID_CALENDAR_{id}";

            if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PTOEmployee>? cachedDelegates) && cachedDelegates is not null)
            {
                return cachedDelegates.ToList();
            }

            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            string sql = """
                         WITH BaseSupervisorChain AS (
                             SELECT
                                 PTOEmployees.SupervisorNumber AS EmployeeNumber,
                                 CAST(CONCAT('>', PTOEmployees.EmployeeNumber, '>', PTOEmployees.SupervisorNumber, '>') AS NVARCHAR(MAX)) AS ChainPath
                             FROM PTOEmployees
                             WHERE PTOEmployees.EmployeeNumber = @Id
                                 AND NULLIF(PTOEmployees.SupervisorNumber, '') IS NOT NULL
                             UNION ALL
                             SELECT
                                 Parent.SupervisorNumber AS EmployeeNumber,
                                 CAST(CONCAT(Chain.ChainPath, Parent.SupervisorNumber, '>') AS NVARCHAR(MAX)) AS ChainPath
                             FROM PTOEmployees AS Parent
                             JOIN BaseSupervisorChain AS Chain ON Parent.EmployeeNumber = Chain.EmployeeNumber
                             WHERE NULLIF(Parent.SupervisorNumber, '') IS NOT NULL
                                 AND CHARINDEX(CONCAT('>', Parent.SupervisorNumber, '>'), Chain.ChainPath) = 0
                         ),
                         BaseSupervisorSet AS (
                             SELECT DISTINCT BaseSupervisorChain.EmployeeNumber
                             FROM BaseSupervisorChain
                         ),
                         FilteredAssociationEmployees AS (
                             SELECT Associated.EmployeeNumber
                             FROM Vision.dbo.Employees_Internal AS Employees_Internal
                             JOIN PTOEmployees AS Associated ON Associated.EmployeeNumber = Employees_Internal.custEmployee
                             LEFT JOIN BaseSupervisorSet AS Chain ON Chain.EmployeeNumber = Associated.SupervisorNumber
                             WHERE Employees_Internal.Employee = @Id
                                 AND NULLIF(Employees_Internal.custEmployee, '') IS NOT NULL
                                 AND Chain.EmployeeNumber IS NULL
                         ),
                         TeamAssociations AS (
                             SELECT PTODelegate.EmployeeNumber
                             FROM PTODelegate
                             WHERE PTODelegate.SupervisorNumber = @Id
                                 AND PTODelegate.IsCalendar = 1
                             UNION
                             SELECT EmployeeNumber
                             FROM FilteredAssociationEmployees
                         )
                         SELECT
                             [PTOEmployees].[EmployeeNumber]
                            ,[FirstName]
                            ,[LastName]
                            ,[Email]
                            ,[PTOEmployees].[SupervisorNumber]
                            ,[Status]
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
                        JOIN TeamAssociations ON TeamAssociations.EmployeeNumber = PTOEmployees.EmployeeNumber
                        OPTION (MAXRECURSION 0)
                        """;
            var dg = await connection.QueryAsync<PTOEmployee>(sql, new { Id = id });
            var dgResult = dg.ToList();

            _memoryCache.Set(cacheKey, dgResult, TimeSpan.FromHours(1));

            return dgResult;
        }

        public async Task<Result> DeleteDelegateAsync(int id)
        {
            string sql = "DELETE FROM PTODelegate WHERE Id = @Id";
            using var connection = new SqlConnection(biConnectionString);
            await connection.OpenAsync();
            var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });

            if (rowsAffected > 0)
            {
                _memoryCache.Remove("PTO_ALL_DELEGATES");
                return Result.Success();
            }

            return Error.NotFound("PTO Delegate", id);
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

            _memoryCache.Remove("PTO_ALL_DELEGATES");

            return Result.Success();
        }
    }
}
