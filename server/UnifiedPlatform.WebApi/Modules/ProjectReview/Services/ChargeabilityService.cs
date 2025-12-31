using System.Text;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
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
        private readonly string _visionConnectionString;

        public ChargeabilityService(IConfigurationService configurationService, IMemoryCache memoryCache)
        {
            _visionConnectionString = configurationService.VisionConnectionString;
            _memoryCache = memoryCache;
        }

        public async Task<List<ChargeabilityResult>> GetChargeabilityResultsAsync(string projectManagerEmployeeNumber,
                                                                            string currentEmployeeNumber,
                                                                            List<Employee> employees)
        {
            string cacheKey = $"CHARGEABILITY_{projectManagerEmployeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out List<ChargeabilityResult>? cachedResults))
            {
                return cachedResults!;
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
            return chargeabilityResults;
        }

        public async Task<List<ChargeabilityWeekSummaryGrouped>?> GetChargeabilityWeekSummaryGroupedAsync(List<Employee> employees, Employee currentEmployee)
        {
            string cacheKey = $"CHARGEABILITY_WEEK_SUMMARY_GROUPED_{currentEmployee.EmployeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out List<ChargeabilityWeekSummaryGrouped>? cachedResults))
            {
                return cachedResults!;
            }

            var groupedResults = new List<ChargeabilityWeekSummaryGrouped>();
            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();

                string getSql(bool includeTimesheetData, string timesheetFilter, string laborFilter)
                {
                    var sql = new StringBuilder();

                    if (includeTimesheetData)
                    {
                        sql.AppendLine($@"
                            SELECT
                                tkDetail.Employee,
                                MAX(IsNull(EM.PreferredName, EM.FirstName)) as FirstName,
                                MAX(EM.LastName) as LastName,
                                MAX(EM.TargetRatio) as TargetRatio,
                                MAX(EmployeeCustomTabFields.custStandardHours) as StandardHours,
                                PR.ChargeType,
                                SUM(tkDetail.RegHrs) as Hours,
                                MAX(@StartDate) as StartDate,
                                MAX(@EndDate) as EndDate,
                                Label = @Label,
                                [Table] = 'TK',
                                RateCost = NULL,
                                MAX(EM.ProvBillRate) as BillRate
                            FROM
                                tkDetail
                                JOIN tkMaster on tkDetail.EndDate = tkMaster.EndDate AND tkDetail.Employee = tkMaster.Employee
                                JOIN PR on tkDetail.WBS1 = PR.WBS1 AND tkDetail.WBS2 = PR.WBS2 AND tkDetail.WBS3 = PR.WBS3
                                JOIN EM on tkDetail.Employee = EM.Employee
                                JOIN EmployeeCustomTabFields on EM.Employee = EmployeeCustomTabFields.Employee
                            WHERE
                                tkMaster.Submitted <> 'P'
                                {timesheetFilter}
                                AND tkDetail.Employee IN @EmployeeList
                                AND tkDetail.WBS1 NOT IN ('ZAA01', '0000900', 'SCS0000900', 'RVI0000900')
                            GROUP BY tkDetail.Employee, PR.ChargeType

                            UNION");
                    }

                    sql.AppendLine($@"
                            SELECT
                                LD.Employee,
                                MAX(IsNull(EM.PreferredName, EM.FirstName)) as FirstName,
                                MAX(EM.LastName) as LastName,
                                MAX(EM.TargetRatio) as TargetRatio,
                                MAX(EmployeeCustomTabFields.custStandardHours) as StandardHours,
                                LD.ChargeType,
                                SUM(LD.RegHrs) as Hours,
                                MAX(@StartDate) as StartDate,
                                MAX(@EndDate) as EndDate,
                                Label = @Label,
                                [Table] = 'LD',
                                RateCost = NULL,
                                MAX(EM.ProvBillRate) as BillRate
                            FROM
                                LD
                                JOIN PR on LD.WBS1 = PR.WBS1 AND LD.WBS2 = PR.WBS2 AND LD.WBS3 = PR.WBS3
                                JOIN EM on LD.Employee = EM.Employee
                                JOIN EmployeeCustomTabFields on EM.Employee = EmployeeCustomTabFields.Employee
                            WHERE
                                {laborFilter}
                                AND LD.Employee IN @EmployeeList
                                AND LD.WBS1 NOT IN ('ZAA01', '0000900', 'SCS0000900', 'RVI0000900')
                            GROUP BY LD.Employee, LD.ChargeType
                            ");

                    return sql.ToString();
                }

                var results = new List<ChargeabilityWeekSummary>();

                var thisMonday = DateTime.Now.StartOfWeek(DayOfWeek.Monday);
                var lastMonday = thisMonday.AddDays(-7);
                var twoWeeksAgo = thisMonday.AddDays(-14);
                var threeWeeksAgo = thisMonday.AddDays(-21);
                var fourWeeksAgo = thisMonday.AddDays(-27);

                var dateRanges = new List<(DateTime StartDate, DateTime EndDate, string Label)>
                {
                    (thisMonday, thisMonday.AddDays(6), "This Week"),
                    (lastMonday, lastMonday.AddDays(6), "Last Week"),
                    (twoWeeksAgo, twoWeeksAgo.AddDays(6), "Two Weeks Ago"),
                    (threeWeeksAgo, threeWeeksAgo.AddDays(6), "Three Weeks Ago"),
                    (fourWeeksAgo, fourWeeksAgo.AddDays(6), "Four Weeks Ago")
                };

                var employeeNumbers = employees.Select(e => e.EmployeeNumber);

                foreach (var dateRange in dateRanges)
                {
                    var summaries = (await connection.QueryAsync<ChargeabilityWeekSummary>(
                        sql: getSql(includeTimesheetData: true,
                                    timesheetFilter: "AND tkDetail.TransDate >= @StartDate AND tkDetail.TransDate <= @EndDate",
                                    laborFilter: "LD.TransDate >= @StartDate AND LD.TransDate <= @EndDate"),
                        param: new { dateRange.Label, dateRange.StartDate, dateRange.EndDate, EmployeeList = employeeNumbers })
                    ).AsList();

                    results.AddRange(summaries);
                }

                List<ChargeabilityWeekSummary> currentPeriod = (await connection.QueryAsync<ChargeabilityWeekSummary>(
                    sql: getSql(includeTimesheetData: true,
                                timesheetFilter: "AND tkDetail.TransDate >= @StartDate AND tkDetail.TransDate <= @EndDate",
                                laborFilter: "LD.Period = @Period"),
                    param: new
                    {
                        Label = "Current Period",
                        StartDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
                        EndDate = DateTime.Today,
                        Period = DateTime.Today.ToPeriodFormat(),
                        EmployeeList = employeeNumbers
                    })).AsList();

                results.AddRange(currentPeriod);

                var yearToDate = (await connection.QueryAsync<ChargeabilityWeekSummary>(
                    sql: getSql(includeTimesheetData: false,
                                timesheetFilter: "AND tkDetail.TransDate >= @StartDate AND tkDetail.TransDate <= @EndDate",
                                laborFilter: "LD.Period LIKE @Period"),
                    param: new
                    {
                        Label = "YTD",
                        StartDate = new DateTime(DateTime.Today.Year, 1, 1),
                        EndDate = DateTime.Today,
                        Period = $"{DateTime.Today.Year}%",
                        EmployeeList = employeeNumbers
                    })).AsList();

                results.AddRange(yearToDate);

                var rateSql = @"
                            SELECT
                                EM.Employee,
                                EM.ProvCostRate
                            FROM
                                EM
                            WHERE
                                EM.Employee IN (SELECT DISTINCT ProjectManager.Employee FROM dbo.GetEmployeeHierarchy(@CurrentEmployee) as ProjectManager)";
                var rates = await connection.QueryAsync<(string Employee, double ProvCostRate)>(rateSql, new { CurrentEmployee = currentEmployee.EmployeeNumber });

                var resultEmployees = results.GroupBy(r => r.Employee);

                foreach (var employee in resultEmployees)
                {
                    var standardHours = employee.First().StandardHours;
                    var currentWeekDirect = employee.Where(e => e.Label == "This Week" && e.ChargeType == "R").Sum(e => e.Hours);
                    var lastWeekDirect = employee.Where(e => e.Label == "Last Week" && e.ChargeType == "R").Sum(e => e.Hours);
                    var twoWeeksAgoDirect = employee.Where(e => e.Label == "Two Weeks Ago" && e.ChargeType == "R").Sum(e => e.Hours);
                    var threeWeeksAgoDirect = employee.Where(e => e.Label == "Three Weeks Ago" && e.ChargeType == "R").Sum(e => e.Hours);
                    var fourWeeksAgoDirect = employee.Where(e => e.Label == "Four Weeks Ago" && e.ChargeType == "R").Sum(e => e.Hours);
                    var currentPeriodDirect = employee.Where(e => e.Label == "Current Period" && e.ChargeType == "R").Sum(e => e.Hours);
                    var yearToDateDirect = employee.Where(e => e.Label == "YTD" && e.ChargeType == "R").Sum(e => e.Hours);

                    var employeeResult = new ChargeabilityWeekSummaryGrouped()
                    {
                        Employee = employee.Key,
                        FirstName = employee.First().FirstName,
                        LastName = employee.First().LastName,
                        TargetRatio = employee.First().TargetRatio,
                        StandardHours = standardHours,
                        CurrentWeekIndirect = employee.Where(e => e.Label == "This Week" && e.ChargeType != "R").Sum(e => e.Hours),
                        CurrentWeekDirect = currentWeekDirect,
                        CurrentWeekRatio = CalculateChargeabilityRatio(currentWeekDirect, standardHours, employee.Where(e => e.Label == "This Week" && e.ChargeType != "R").Sum(e => e.Hours)),
                        LastWeekIndirect = employee.Where(e => e.Label == "Last Week" && e.ChargeType != "R").Sum(e => e.Hours),
                        LastWeekDirect = lastWeekDirect,
                        LastWeekRatio = CalculateChargeabilityRatio(lastWeekDirect, standardHours, employee.Where(e => e.Label == "Last Week" && e.ChargeType != "R").Sum(e => e.Hours)),
                        TwoWeeksAgoIndirect = employee.Where(e => e.Label == "Two Weeks Ago" && e.ChargeType != "R").Sum(e => e.Hours),
                        TwoWeeksAgoDirect = twoWeeksAgoDirect,
                        TwoWeeksAgoRatio = CalculateChargeabilityRatio(twoWeeksAgoDirect, standardHours, employee.Where(e => e.Label == "Two Weeks Ago" && e.ChargeType != "R").Sum(e => e.Hours)),
                        ThreeWeeksAgoIndirect = employee.Where(e => e.Label == "Three Weeks Ago" && e.ChargeType != "R").Sum(e => e.Hours),
                        ThreeWeeksAgoDirect = threeWeeksAgoDirect,
                        ThreeWeeksAgoRatio = CalculateChargeabilityRatio(threeWeeksAgoDirect, standardHours, employee.Where(e => e.Label == "Three Weeks Ago" && e.ChargeType != "R").Sum(e => e.Hours)),
                        FourWeeksAgoIndirect = employee.Where(e => e.Label == "Four Weeks Ago" && e.ChargeType != "R").Sum(e => e.Hours),
                        FourWeeksAgoDirect = fourWeeksAgoDirect,
                        FourWeeksAgoRatio = CalculateChargeabilityRatio(fourWeeksAgoDirect, standardHours, employee.Where(e => e.Label == "Four Weeks Ago" && e.ChargeType != "R").Sum(e => e.Hours)),
                        CurrentPeriodIndirect = employee.Where(e => e.Label == "Current Period" && e.ChargeType != "R").Sum(e => e.Hours),
                        CurrentPeriodDirect = currentPeriodDirect,
                        CurrentPeriodRatio = CalculateChargeabilityRatio(currentPeriodDirect, standardHours, employee.Where(e => e.Label == "Current Period" && e.ChargeType != "R").Sum(e => e.Hours)),
                        YearToDateIndirect = employee.Where(e => e.Label == "YTD" && e.ChargeType != "R").Sum(e => e.Hours),
                        YearToDateDirect = yearToDateDirect,
                        YearToDateRatio = CalculateChargeabilityRatio(yearToDateDirect, standardHours, employee.Where(e => e.Label == "YTD" && e.ChargeType != "R").Sum(e => e.Hours)),
                        BillRate = employee.First().BillRate,
                    };

                    NormalizeInfinityValues(employeeResult);

                    var employeeRates = rates.FirstOrDefault(e => e.Employee == employeeResult.Employee);

                    if (employeeRates.ProvCostRate != 0)
                    {
                        employeeResult.CostRate = employeeRates.ProvCostRate;
                        var multiplier = Math.Round((employeeResult.BillRate / employeeRates.ProvCostRate), 2);
                        employeeResult.Multiplier = double.IsNaN(multiplier) ? 0 : multiplier;
                    }
                    groupedResults.Add(employeeResult);
                }
            }

            _memoryCache.Set(cacheKey, groupedResults, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));
            return groupedResults;
        }

        public async Task<List<ChargeabilityDailySummaryResult>> GetWeeklyChargeabilityReport(string projectManager,
                                                                                              DateTime monday,
                                                                                              List<Employee> employees,
                                                                                              bool exportToExcel = false)
        {
            string cacheKey = $"WEEKLY_CHARGEABILITY_REPORT_{projectManager}_{monday:yyyyMMdd}";

            if (_memoryCache.TryGetValue(cacheKey, out List<ChargeabilityDailySummaryResult>? cachedReport))
            {
                return cachedReport!;
            }

            var report = new List<ChargeabilityDailySummaryResult>();
            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();
                report = await getWeeklyChargeabilityReport(connection, monday, employees.Select(e => e.EmployeeNumber));
            }

            _memoryCache.Set(cacheKey, report, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));
            return report;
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
            //var totalHours = directHours + indirectHours;
            //if (totalHours > 0)
            //    return Math.Round(directHours / totalHours * 100, 2).ZeroIfNaN();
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
                          tkDetail.Employee,
                          MAX(IsNull(EM.PreferredName, EM.FirstName)) as FirstName,
                          MAX(EM.LastName) as LastName,
                          MAX(EM.TargetRatio) as TargetRatio,
                          MAX(EmployeeCustomTabFields.custStandardHours) as StandardHours,
                          PR.ChargeType,
                          SUM(tkDetail.RegHrs) as Hours,
                          [Table] = 'TK',
                          MAX(EM.ProvBillRate) as BillRate,
                          tkDetail.TransDate,
                          MAX(IsNull(Supervisor.PreferredName, Supervisor.FirstName)) as SupervisorFirstName,
                          MAX(Supervisor.LastName) as SupervisorLastName
                      FROM
                          tkDetail
                          JOIN tkMaster on tkDetail.EndDate = tkMaster.EndDate AND tkDetail.Employee = tkMaster.Employee
                          JOIN PR on tkDetail.WBS1 = PR.WBS1 AND tkDetail.WBS2 = PR.WBS2 AND tkDetail.WBS3 = PR.WBS3
                          JOIN EM on tkDetail.Employee = EM.Employee
                          JOIN EmployeeCustomTabFields on EM.Employee = EmployeeCustomTabFields.Employee
                          JOIN EM as Supervisor on EM.Supervisor = Supervisor.Employee
                      WHERE
                          tkMaster.Submitted <> 'P'
                          AND tkDetail.TransDate >= @StartDate AND tkDetail.TransDate <= @EndDate
                          AND tkDetail.Employee IN @Employees
                          AND tkDetail.WBS1 NOT IN ('ZAA01', '0000900', 'SCS0000900', 'RVI0000900')
                      GROUP BY tkDetail.Employee, PR.ChargeType, tkDetail.TransDate
                      
                      UNION
                      SELECT
                          LD.Employee,
                          MAX(IsNull(EM.PreferredName, EM.FirstName)) as FirstName,
                          MAX(EM.LastName) as LastName,
                          MAX(EM.TargetRatio) as TargetRatio,
                          MAX(EmployeeCustomTabFields.custStandardHours) as StandardHours,
                          LD.ChargeType,
                          SUM(LD.RegHrs) as Hours,
                          [Table] = 'LD',
                          MAX(EM.ProvBillRate) as BillRate,
                          LD.TransDate,
                          MAX(IsNull(Supervisor.PreferredName, Supervisor.FirstName)) as SupervisorFirstName,
                          MAX(Supervisor.LastName) as SupervisorLastName
                      FROM
                          LD
                          JOIN PR on LD.WBS1 = PR.WBS1 AND LD.WBS2 = PR.WBS2 AND LD.WBS3 = PR.WBS3
                          JOIN EM on LD.Employee = EM.Employee
                          JOIN EmployeeCustomTabFields on EM.Employee = EmployeeCustomTabFields.Employee
                          JOIN EM as Supervisor on EM.Supervisor = Supervisor.Employee
                      WHERE
                          LD.TransDate >= @StartDate AND LD.TransDate <= @EndDate
                          AND LD.Employee IN @Employees
                          AND LD.WBS1 NOT IN ('ZAA01', '0000900', 'SCS0000900', 'RVI0000900')
                      GROUP BY LD.Employee, LD.ChargeType, LD.TransDate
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
