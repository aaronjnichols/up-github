using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;
using static UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels.ChargeabilityDailySummaries;
using static UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels.ChargeabilityWeekSummaries;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public class ChargeabilityService : IChargeabilityService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly string _BIConnectionString;
        private readonly string _visionConnectionString;

        public ChargeabilityService(IConfigurationService configurationService, IMemoryCache memoryCache)
        {
            _BIConnectionString = configurationService.BIConnectionString;
            _visionConnectionString = configurationService.VisionConnectionString;
            _memoryCache = memoryCache;
        }

        //TODO: Update to use BI tables + replace AH_Labor_Summary_V2 with AtwellBI equivalent
        public async Task<Result<List<ChargeabilityResult>>> GetChargeabilityResultsAsync(string projectManagerEmployeeNumber,
                                                                            string currentEmployeeNumber,
                                                                            List<Employee> employees)
        {
            string cacheKey = $"CHARGEABILITY_{projectManagerEmployeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out List<ChargeabilityResult>? cachedResults) && cachedResults is not null)
            {
                return Result.Success(cachedResults);
            }

            var chargeabilityResults = new List<ChargeabilityResult>();
            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();

                string sql = @"
DECLARE @Results TABLE
(
    Employee nvarchar(20),
    LastName nvarchar(30),
    FirstName nvarchar(25),
    SupEmp nvarchar(25),
    TargetRatio numeric(3,0),
    ActRatioYest numeric(5,2),
    ActRatioWeek numeric(5,2),
    TotalHrsWeek numeric(5,2),
    ActRatio30Day numeric(5,2),
    ActRatio60Day numeric(5,2),
    ActRatio90Day numeric(5,2),
    ActRatioYTD numeric(5,2),
    RateCost Decimal(19,4),
    RateBill Decimal(19,4)
)

INSERT INTO @Results (Employee, LastName, FirstName, SupEmp, TargetRatio, ActRatioYest, ActRatioWeek, TotalHrsWeek, ActRatio30Day, ActRatio60Day, ActRatio90Day, ActRatioYTD, RateCost, RateBill)

SELECT
   AH_Labor_Summary_v2.Employee,
   AH_Labor_Summary_v2.LastName,
   AH_Labor_Summary_v2.FirstName,
   AH_Labor_Summary_v2.SupEmp,
   AH_Labor_Summary_v2.TargetRatio,
   AH_Labor_Summary_v2.ActRatioYest,
   AH_Labor_Summary_v2.ActRatioWeek,
   AH_Labor_Summary_v2.TotalHrsWeek,
   AH_Labor_Summary_v2.ActRatio30Day,
   AH_Labor_Summary_v2.ActRatio60Day,
   AH_Labor_Summary_v2.ActRatio90Day,
   AH_Labor_Summary_v2.ActRatioYTD,
   RateCost = NULL,
   RateBill = NULL
FROM
   AH_Labor_Summary_v2
WHERE
   AH_Labor_Summary_v2.Employee = @ProjectManager
   OR
   AH_Labor_Summary_v2.Employee IN @Employees
GROUP BY
   AH_Labor_Summary_v2.Employee,
   AH_Labor_Summary_v2.LastName,
   AH_Labor_Summary_v2.FirstName,
   AH_Labor_Summary_v2.SupEmp,
   AH_Labor_Summary_v2.TargetRatio,
   AH_Labor_Summary_v2.ActRatioYest,
   AH_Labor_Summary_v2.ActRatioWeek,
   AH_Labor_Summary_v2.TotalHrsWeek,
   AH_Labor_Summary_v2.ActRatio30Day,
   AH_Labor_Summary_v2.ActRatio60Day,
   AH_Labor_Summary_v2.ActRatio90Day,
   AH_Labor_Summary_v2.ActRatioYTD

UPDATE @Results
SET
    RateCost = EM.ProvCostRate,
    RateBill = EM.ProvBillRate
FROM
    @Results as Results
    INNER JOIN EM on EM.Employee = Results.Employee
WHERE
    EM.Employee IN (SELECT DISTINCT ProjectManager.Employee FROM dbo.GetEmployeeHierarchy(@CurrentEmployee) as ProjectManager)

SELECT * FROM @Results ORDER BY LastName, FirstName";

                chargeabilityResults = (await connection.QueryAsync<ChargeabilityResult>(sql, new
                {
                    ProjectManager = projectManagerEmployeeNumber,
                    Employees = employees.Select(e => e.EmployeeNumber),
                    CurrentEmployee = currentEmployeeNumber
                })).AsList();
            }

            _memoryCache.Set(cacheKey, chargeabilityResults, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));
            return Result.Success(chargeabilityResults);
        }

        public async Task<Result<List<ChargeabilityWeekSummaryGrouped>>> GetChargeabilityWeekSummaryGroupedAsync(List<Employee> employees, Employee currentEmployee)
        {
            string cacheKey = $"CHARGEABILITY_WEEK_SUMMARY_GROUPED_{currentEmployee.EmployeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out List<ChargeabilityWeekSummaryGrouped>? cachedResults) && cachedResults is not null)
            {
                return Result.Success(cachedResults);
            }

            var groupedResults = new List<ChargeabilityWeekSummaryGrouped>();
            using (var connection = new SqlConnection(_BIConnectionString))
            {
                await connection.OpenAsync();

                var thisMonday = DateTime.Now.StartOfWeek(DayOfWeek.Monday);
                var lastMonday = thisMonday.AddDays(-7);
                var twoWeeksAgo = thisMonday.AddDays(-14);
                var threeWeeksAgo = thisMonday.AddDays(-21);
                var fourWeeksAgo = thisMonday.AddDays(-27);

                var employeeNumbers = employees.Select(e => e.EmployeeNumber).ToList();

                var chargeabilitySummaryQuery = BuildChargeabilitySummaryQuery();

                var allResults = (await connection.QueryAsync<ChargeabilityWeekSummary>(
                    sql: chargeabilitySummaryQuery,
                    param: new
                    {
                        EmployeeList = employeeNumbers,
                        ThisWeekStart = thisMonday,
                        ThisWeekEnd = thisMonday.AddDays(6),
                        LastWeekStart = lastMonday,
                        LastWeekEnd = lastMonday.AddDays(6),
                        TwoWeeksAgoStart = twoWeeksAgo,
                        TwoWeeksAgoEnd = twoWeeksAgo.AddDays(6),
                        ThreeWeeksAgoStart = threeWeeksAgo,
                        ThreeWeeksAgoEnd = threeWeeksAgo.AddDays(6),
                        FourWeeksAgoStart = fourWeeksAgo,
                        FourWeeksAgoEnd = fourWeeksAgo.AddDays(6),
                        CurrentPeriodStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
                        CurrentPeriodEnd = DateTime.Today,
                        CurrentPeriod = DateTime.Today.ToPeriodFormat(),
                        YTDStart = new DateTime(DateTime.Today.Year, 1, 1),
                        YTDEnd = DateTime.Today,
                        YTDPeriod = $"{DateTime.Today.Year}%"
                    })).AsList();

                var rateSql = """
                    SELECT
                        _Atwell_BI_DIM_EM._Pkey_EmployeeID as Employee,
                        _Atwell_BI_DIM_EM.ProvCostRate
                    FROM
                        _Atwell_BI_DIM_EM
                    WHERE
                        _Atwell_BI_DIM_EM._Pkey_EmployeeID IN (SELECT DISTINCT ProjectManager.Employee FROM dbo.GetEmployeeHierarchy(@CurrentEmployee) as ProjectManager)
                    """;

                var rates = await connection.QueryAsync<(string Employee, double ProvCostRate)>(rateSql, new { CurrentEmployee = currentEmployee.EmployeeNumber });
                var ratesDict = rates.ToDictionary(r => r.Employee, r => r.ProvCostRate);
                var employeeGroups = allResults.GroupBy(r => r.Employee);

                foreach (var employee in employeeGroups)
                {
                    var hoursByLabelAndType = employee
                        .GroupBy(e => BuildHoursKey(e.Label, e.ChargeType == "R"))
                        .ToDictionary(
                            g => g.Key,
                            g => g.Sum(e => e.Hours)
                        );

                    double GetHours(string label, bool isDirect)
                    {
                        return hoursByLabelAndType.TryGetValue(BuildHoursKey(label, isDirect), out double hours) ? hours : 0;
                    }

                    var firstEmployee = employee.First();
                    var standardHours = firstEmployee.StandardHours;

                    var employeeResult = new ChargeabilityWeekSummaryGrouped()
                    {
                        Employee = employee.Key,
                        FirstName = firstEmployee.FirstName,
                        LastName = firstEmployee.LastName,
                        TargetRatio = firstEmployee.TargetRatio,
                        StandardHours = standardHours,
                        CurrentWeekIndirect = GetHours("This Week", false),
                        CurrentWeekDirect = GetHours("This Week", true),
                        CurrentWeekRatio = CalculateChargeabilityRatio(GetHours("This Week", true), standardHours, GetHours("This Week", false)),
                        LastWeekIndirect = GetHours("Last Week", false),
                        LastWeekDirect = GetHours("Last Week", true),
                        LastWeekRatio = CalculateChargeabilityRatio(GetHours("Last Week", true), standardHours, GetHours("Last Week", false)),
                        TwoWeeksAgoIndirect = GetHours("Two Weeks Ago", false),
                        TwoWeeksAgoDirect = GetHours("Two Weeks Ago", true),
                        TwoWeeksAgoRatio = CalculateChargeabilityRatio(GetHours("Two Weeks Ago", true), standardHours, GetHours("Two Weeks Ago", false)),
                        ThreeWeeksAgoIndirect = GetHours("Three Weeks Ago", false),
                        ThreeWeeksAgoDirect = GetHours("Three Weeks Ago", true),
                        ThreeWeeksAgoRatio = CalculateChargeabilityRatio(GetHours("Three Weeks Ago", true), standardHours, GetHours("Three Weeks Ago", false)),
                        FourWeeksAgoIndirect = GetHours("Four Weeks Ago", false),
                        FourWeeksAgoDirect = GetHours("Four Weeks Ago", true),
                        FourWeeksAgoRatio = CalculateChargeabilityRatio(GetHours("Four Weeks Ago", true), standardHours, GetHours("Four Weeks Ago", false)),
                        CurrentPeriodIndirect = GetHours("Current Period", false),
                        CurrentPeriodDirect = GetHours("Current Period", true),
                        CurrentPeriodRatio = CalculateChargeabilityRatio(GetHours("Current Period", true), standardHours, GetHours("Current Period", false)),
                        YearToDateIndirect = GetHours("YTD", false),
                        YearToDateDirect = GetHours("YTD", true),
                        YearToDateRatio = CalculateChargeabilityRatio(GetHours("YTD", true), standardHours, GetHours("YTD", false)),
                        BillRate = firstEmployee.BillRate,
                    };

                    NormalizeInfinityValues(employeeResult);

                    if (ratesDict.TryGetValue(employeeResult.Employee, out double costRate) && costRate != 0)
                    {
                        employeeResult.CostRate = costRate;
                        var multiplier = Math.Round((employeeResult.BillRate / costRate), 2);
                        employeeResult.Multiplier = double.IsNaN(multiplier) ? 0 : multiplier;
                    }

                    groupedResults.Add(employeeResult);
                }
            }

            _memoryCache.Set(cacheKey, groupedResults, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));
            return Result.Success(groupedResults);
        }

        public async Task<Result<List<ChargeabilityDailySummaryResult>>> GetWeeklyChargeabilityReport(string projectManager,
                                                                                              DateTime monday,
                                                                                              List<Employee> employees)
        {
            string cacheKey = $"WEEKLY_CHARGEABILITY_REPORT_{projectManager}_{monday:yyyyMMdd}";

            if (_memoryCache.TryGetValue(cacheKey, out List<ChargeabilityDailySummaryResult>? cachedReport) && cachedReport is not null)
            {
                return Result.Success(cachedReport);
            }

            var report = new List<ChargeabilityDailySummaryResult>();
            using (var connection = new SqlConnection(_BIConnectionString))
            {
                await connection.OpenAsync();
                report = await getWeeklyChargeabilityReport(connection, monday, employees.Select(e => e.EmployeeNumber));
            }

            _memoryCache.Set(cacheKey, report, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));
            return Result.Success(report);
        }

        private double CalculateChargeabilityRatio(double directHours, double standardHours, double indirectHours)
        {
            if (standardHours > 0)
            {
                return Math.Round(directHours / standardHours * 100, 2).ZeroIfNaN();
            }
            else
            {
                return Math.Round(directHours / (indirectHours + directHours) * 100, 2).ZeroIfNaN();
            }
        }

        private void NormalizeInfinityValues(ChargeabilityWeekSummaryGrouped result)
        {
            if (double.IsInfinity(result.YearToDateRatio)) result.YearToDateRatio = 0;
            if (double.IsInfinity(result.CurrentPeriodRatio)) result.CurrentPeriodRatio = 0;
            if (double.IsInfinity(result.CurrentWeekRatio)) result.CurrentWeekRatio = 0;
            if (double.IsInfinity(result.FourWeeksAgoRatio)) result.FourWeeksAgoRatio = 0;
            if (double.IsInfinity(result.LastWeekRatio)) result.LastWeekRatio = 0;
            if (double.IsInfinity(result.TargetRatio)) result.TargetRatio = 0;
            if (double.IsInfinity(result.ThreeWeeksAgoRatio)) result.ThreeWeeksAgoRatio = 0;
            if (double.IsInfinity(result.TwoWeeksAgoRatio)) result.TwoWeeksAgoRatio = 0;
        }

        private static string BuildChargeabilitySummaryQuery()
        {
            static string GetTimesheetQuery(string startDate, string endDate, string label, string dateFilter)
            {
                return $"""
                    SELECT
                        _Atwell_BI_FACT_LaborDetail.EmployeeID as Employee,
                        MAX(IsNull(_Atwell_BI_DIM_EM.Name_PreferredFirst, _Atwell_BI_DIM_EM.Name_First)) as FirstName,
                        MAX(_Atwell_BI_DIM_EM.Name_Last) as LastName,
                        MAX(_Atwell_BI_DIM_EM.UtilizationTarget) * 100 as TargetRatio,
                        MAX(EmployeeCustomTabFields.custStandardHours) as StandardHours,
                        CASE 
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Promotional' THEN 'P'
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Regular' THEN 'R'
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Overhead' THEN 'H'
                            ELSE NULL
                        END AS ChargeType,
                        SUM(_Atwell_BI_FACT_LaborDetail.Hrs_Reg) as Hours,
                        MAX({startDate}) as StartDate,
                        MAX({endDate}) as EndDate,
                        '{label}' as Label,
                        'TK' as [Table],
                        NULL as RateCost,
                        MAX(_Atwell_BI_DIM_EM.ProvBillRate) as BillRate
                    FROM
                        _Atwell_BI_FACT_LaborDetail
                        JOIN _Atwell_BI_FACT_TkMaster ON _Atwell_BI_FACT_TkMaster.EndDate = _Atwell_BI_FACT_LaborDetail.WeekEnd
                            AND _Atwell_BI_FACT_TkMaster.EmployeeID = _Atwell_BI_FACT_LaborDetail.EmployeeID
                        JOIN _Atwell_BI_DIM_PR ON _Atwell_BI_DIM_PR._Pkey_ProjectID = _Atwell_BI_FACT_LaborDetail.ProjectID
                        JOIN _Atwell_BI_DIM_EM ON _Atwell_BI_FACT_LaborDetail.EmployeeID = _Atwell_BI_DIM_EM._Pkey_EmployeeID
                        JOIN Vision.dbo.EmployeeCustomTabFields ON _Atwell_BI_DIM_EM._Pkey_EmployeeID = Vision.dbo.EmployeeCustomTabFields.Employee
                    WHERE
                        _Atwell_BI_FACT_TkMaster.Submitted <> 'P'
                        AND {dateFilter}
                        AND _Atwell_BI_FACT_LaborDetail.EmployeeID IN @EmployeeList
                        AND _Atwell_BI_DIM_PR.L1_ProjNumber NOT IN ('ZAA01', '0000900', 'SCS0000900', 'RVI0000900')
                    GROUP BY _Atwell_BI_FACT_LaborDetail.EmployeeID, 
                        CASE 
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Promotional' THEN 'P'
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Regular' THEN 'R'
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Overhead' THEN 'H'
                            ELSE NULL
                        END
                """;
            }

            static string GetLaborDetailQuery(string startDate, string endDate, string label, string dateFilter)
            {
                return $"""
                    SELECT
                        _Atwell_BI_FACT_LaborDetail.EmployeeID as Employee,
                        MAX(IsNull(_Atwell_BI_DIM_EM.Name_PreferredFirst, _Atwell_BI_DIM_EM.Name_First)) as FirstName,
                        MAX(_Atwell_BI_DIM_EM.Name_Last) as LastName,
                        MAX(_Atwell_BI_DIM_EM.UtilizationTarget) * 100 as TargetRatio,
                        MAX(EmployeeCustomTabFields.custStandardHours) as StandardHours,
                        CASE 
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Promotional' THEN 'P'
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Regular' THEN 'R'
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Overhead' THEN 'H'
                            ELSE NULL
                        END AS ChargeType,
                        SUM(_Atwell_BI_FACT_LaborDetail.Hrs_Reg) as Hours,
                        MAX({startDate}) as StartDate,
                        MAX({endDate}) as EndDate,
                        '{label}' as Label,
                        'LD' as [Table],
                        NULL as RateCost,
                        MAX(_Atwell_BI_DIM_EM.ProvBillRate) as BillRate
                    FROM
                        _Atwell_BI_FACT_LaborDetail
                        JOIN _Atwell_BI_DIM_PR ON _Atwell_BI_DIM_PR._Pkey_ProjectID = _Atwell_BI_FACT_LaborDetail.ProjectID
                        JOIN _Atwell_BI_DIM_EM ON _Atwell_BI_FACT_LaborDetail.EmployeeID = _Atwell_BI_DIM_EM._Pkey_EmployeeID
                        JOIN Vision.dbo.EmployeeCustomTabFields ON _Atwell_BI_DIM_EM._Pkey_EmployeeID = EmployeeCustomTabFields.Employee
                    WHERE
                        {dateFilter}
                        AND _Atwell_BI_FACT_LaborDetail.EmployeeID IN @EmployeeList
                        AND _Atwell_BI_DIM_PR.L1_ProjNumber NOT IN ('ZAA01', '0000900', 'SCS0000900', 'RVI0000900')
                    GROUP BY _Atwell_BI_FACT_LaborDetail.EmployeeID, 
                        CASE 
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Promotional' THEN 'P'
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Regular' THEN 'R'
                            WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Overhead' THEN 'H'
                            ELSE NULL
                        END
                """;
            }

            var sql = new StringBuilder();

            AppendWeekRange(sql, "@ThisWeekStart", "@ThisWeekEnd", "This Week");
            AppendWeekRange(sql, "@LastWeekStart", "@LastWeekEnd", "Last Week");
            AppendWeekRange(sql, "@TwoWeeksAgoStart", "@TwoWeeksAgoEnd", "Two Weeks Ago");
            AppendWeekRange(sql, "@ThreeWeeksAgoStart", "@ThreeWeeksAgoEnd", "Three Weeks Ago");
            AppendWeekRange(sql, "@FourWeeksAgoStart", "@FourWeeksAgoEnd", "Four Weeks Ago");

            var currentPeriodDateFilter = "_Atwell_BI_FACT_LaborDetail.TransDate >= @CurrentPeriodStart AND _Atwell_BI_FACT_LaborDetail.TransDate <= @CurrentPeriodEnd";
            var currentPeriodPeriodFilter = "_Atwell_BI_FACT_LaborDetail.Period = @CurrentPeriod";

            sql.AppendLine(GetTimesheetQuery("@CurrentPeriodStart", "@CurrentPeriodEnd", "Current Period", currentPeriodDateFilter));
            sql.AppendLine("UNION ALL");
            sql.AppendLine(GetLaborDetailQuery("@CurrentPeriodStart", "@CurrentPeriodEnd", "Current Period", currentPeriodPeriodFilter));
            sql.AppendLine("UNION ALL");

            var ytdFilter = "_Atwell_BI_FACT_LaborDetail.Period LIKE @YTDPeriod";
            sql.AppendLine(GetLaborDetailQuery("@YTDStart", "@YTDEnd", "YTD", ytdFilter));

            return sql.ToString();

            static void AppendWeekRange(StringBuilder sql, string startDate, string endDate, string label)
            {
                var dateFilter = $"_Atwell_BI_FACT_LaborDetail.TransDate >= {startDate} AND _Atwell_BI_FACT_LaborDetail.TransDate <= {endDate}";

                sql.AppendLine(GetTimesheetQuery(startDate, endDate, label, dateFilter));
                sql.AppendLine("UNION ALL");
                sql.AppendLine(GetLaborDetailQuery(startDate, endDate, label, dateFilter));
                sql.AppendLine("UNION ALL");
            }
        }

        private static string BuildHoursKey(string label, bool isDirect)
        {
            return $"{label}|{(isDirect ? "direct" : "indirect")}";
        }

        private static async Task<List<ChargeabilityDailySummaryResult>> getWeeklyChargeabilityReport(SqlConnection connection, DateTime monday, IEnumerable<string> employees)
        {
            var tuesday = monday.AddDays(1);
            var wednesday = tuesday.AddDays(1);
            var thursday = wednesday.AddDays(1);
            var friday = thursday.AddDays(1);
            var saturday = friday.AddDays(1);
            var sunday = saturday.AddDays(1);

            var sql = """
                      SELECT
                          _Atwell_BI_FACT_LaborDetail.EmployeeID as Employee,
                          MAX(IsNull(_Atwell_BI_DIM_EM.Name_PreferredFirst, _Atwell_BI_DIM_EM.Name_First)) as FirstName,
                          MAX(_Atwell_BI_DIM_EM.Name_Last) as LastName,
                          MAX(_Atwell_BI_DIM_EM.UtilizationTarget) * 100 as TargetRatio,
                          MAX(EmployeeCustomTabFields.custStandardHours) as StandardHours,
                          CASE 
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Promotional' THEN 'P'
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Regular' THEN 'R'
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Overhead' THEN 'H'
                              ELSE NULL
                              END AS ChargeType,
                          SUM(_Atwell_BI_FACT_LaborDetail.Hrs_Reg) as Hours,
                          [Table] = 'TK',
                          MAX(_Atwell_BI_DIM_EM.ProvBillRate) as BillRate,
                          _Atwell_BI_FACT_LaborDetail.TransDate,
                          MAX(IsNull(Supervisor.Name_PreferredFirst, Supervisor.Name_First)) as SupervisorFirstName,
                          MAX(Supervisor.Name_Last) as SupervisorLastName
                      FROM
                          _Atwell_BI_FACT_LaborDetail
                          JOIN _Atwell_BI_FACT_TkMaster ON _Atwell_BI_FACT_TkMaster.EndDate = _Atwell_BI_FACT_LaborDetail.WeekEnd
                              AND _Atwell_BI_FACT_TkMaster.EmployeeID = _Atwell_BI_FACT_LaborDetail.EmployeeID
                          JOIN _Atwell_BI_DIM_PR ON _Atwell_BI_DIM_PR._Pkey_ProjectID = _Atwell_BI_FACT_LaborDetail.ProjectID
                          JOIN _Atwell_BI_DIM_EM ON _Atwell_BI_FACT_LaborDetail.EmployeeID = _Atwell_BI_DIM_EM._Pkey_EmployeeID
                          JOIN Vision.dbo.EmployeeCustomTabFields on _Atwell_BI_DIM_EM._Pkey_EmployeeID = EmployeeCustomTabFields.Employee
                          JOIN _Atwell_BI_DIM_EM as Supervisor on _Atwell_BI_DIM_EM.SupervisorID = Supervisor._Pkey_EmployeeID
                      WHERE
                          _Atwell_BI_FACT_TkMaster.Submitted <> 'P'
                          AND _Atwell_BI_FACT_LaborDetail.TransDate >= @StartDate AND _Atwell_BI_FACT_LaborDetail.TransDate <= @EndDate
                          AND _Atwell_BI_FACT_LaborDetail.EmployeeID IN @Employees
                          AND _Atwell_BI_DIM_PR.L1_ProjNumber NOT IN ('ZAA01', '0000900', 'SCS0000900', 'RVI0000900')
                      GROUP BY _Atwell_BI_FACT_LaborDetail.EmployeeID, 
                          CASE 
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Promotional' THEN 'P'
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Regular' THEN 'R'
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Overhead' THEN 'H'
                              ELSE NULL
                          END,
                          _Atwell_BI_FACT_LaborDetail.TransDate
                      
                      UNION
                      SELECT
                          _Atwell_BI_FACT_LaborDetail.EmployeeID as Employee,
                          MAX(IsNull(_Atwell_BI_DIM_EM.Name_PreferredFirst, _Atwell_BI_DIM_EM.Name_First)) as FirstName,
                          MAX(_Atwell_BI_DIM_EM.Name_Last) as LastName,
                          MAX(_Atwell_BI_DIM_EM.UtilizationTarget) * 100 as TargetRatio,
                          MAX(EmployeeCustomTabFields.custStandardHours) as StandardHours,
                          CASE 
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Promotional' THEN 'P'
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Regular' THEN 'R'
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Overhead' THEN 'H'
                              ELSE NULL
                              END AS ChargeType,
                          SUM(_Atwell_BI_FACT_LaborDetail.Hrs_Reg) as Hours,
                          [Table] = 'LD',
                          MAX(_Atwell_BI_DIM_EM.ProvBillRate) as BillRate,
                          _Atwell_BI_FACT_LaborDetail.TransDate,
                          MAX(IsNull(Supervisor.Name_PreferredFirst, Supervisor.Name_First)) as SupervisorFirstName,
                          MAX(Supervisor.Name_Last) as SupervisorLastName
                      FROM
                          _Atwell_BI_FACT_LaborDetail
                          JOIN _Atwell_BI_DIM_PR ON _Atwell_BI_DIM_PR._Pkey_ProjectID = _Atwell_BI_FACT_LaborDetail.ProjectID
                          JOIN _Atwell_BI_DIM_EM ON _Atwell_BI_FACT_LaborDetail.EmployeeID = _Atwell_BI_DIM_EM._Pkey_EmployeeID
                          JOIN Vision.dbo.EmployeeCustomTabFields on _Atwell_BI_DIM_EM._Pkey_EmployeeID = EmployeeCustomTabFields.Employee
                          JOIN _Atwell_BI_DIM_EM as Supervisor on _Atwell_BI_DIM_EM.SupervisorID = Supervisor._Pkey_EmployeeID
                      WHERE
                          _Atwell_BI_FACT_LaborDetail.TransDate >= @StartDate AND _Atwell_BI_FACT_LaborDetail.TransDate <= @EndDate
                          AND _Atwell_BI_FACT_LaborDetail.EmployeeID IN @Employees
                          AND _Atwell_BI_DIM_PR.L1_ProjNumber NOT IN ('ZAA01', '0000900', 'SCS0000900', 'RVI0000900')
                      GROUP BY _Atwell_BI_FACT_LaborDetail.EmployeeID, 
                          CASE 
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Promotional' THEN 'P'
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Regular' THEN 'R'
                              WHEN _Atwell_BI_DIM_PR.LL_ProjectChargeType = 'Overhead' THEN 'H'
                              ELSE NULL
                          END,
                          _Atwell_BI_FACT_LaborDetail.TransDate
                      """;

            var results = await connection.QueryAsync<ChargeabilityDailySummary>(sql, new
            {
                Employees = employees,
                StartDate = monday,
                EndDate = sunday
            });

            var summaryResults = new List<ChargeabilityDailySummaryResult>();
            var resultEmployees = results.GroupBy(e => new { e.Employee, e.ChargeType });

            foreach (var employee in resultEmployees)
            {
                summaryResults.Add(new ChargeabilityDailySummaryResult
                {
                    Employee = employee.Key.Employee,
                    FirstName = employee.Max(e => e.FirstName) ?? "",
                    LastName = employee.Max(e => e.LastName) ?? "",
                    TargetRatio = employee.Max(e => e.TargetRatio),
                    StandardHours = employee.Max(e => e.StandardHours),
                    ChargeType = employee.Max(e => e.ChargeType) ?? "",
                    Table = employee.Max(e => e.Table) ?? "",
                    BillRate = employee.Max(e => e.BillRate),
                    SupervisorFirstName = employee.Max(e => e.SupervisorFirstName) ?? "",
                    SupervisorLastName = employee.Max(e => e.SupervisorLastName) ?? "",
                    Monday = employee.Where(e => e.TransDate == monday).Sum(e => e.Hours),
                    Tuesday = employee.Where(e => e.TransDate == tuesday).Sum(e => e.Hours),
                    Wednesday = employee.Where(e => e.TransDate == wednesday).Sum(e => e.Hours),
                    Thursday = employee.Where(e => e.TransDate == thursday).Sum(e => e.Hours),
                    Friday = employee.Where(e => e.TransDate == friday).Sum(e => e.Hours),
                    Saturday = employee.Where(e => e.TransDate == saturday).Sum(e => e.Hours),
                    Sunday = employee.Where(e => e.TransDate == sunday).Sum(e => e.Hours),
                    TotalHours = employee.Sum(e => e.Hours)
                });
            }
            summaryResults.OrderBy(e => e.LastName).ThenBy(e => e.ChargeType);

            return summaryResults;
        }
    }
}
