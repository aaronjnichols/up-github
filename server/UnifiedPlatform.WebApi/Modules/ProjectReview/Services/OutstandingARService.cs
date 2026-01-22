using System.Text.Json.Serialization;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Security;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public record OutstandingARItem
    {
        [JsonPropertyName("project")]
        public required string Project { get; set; }

        [JsonPropertyName("task")]
        public required string Task { get; set; }

        [JsonPropertyName("projectName")]
        public required string ProjectName { get; set; }

        [JsonPropertyName("taskName")]
        public required string TaskName { get; set; }

        [JsonPropertyName("clientId")]
        public required string ClientID { get; set; }

        [JsonPropertyName("clientName")]
        public required string ClientName { get; set; }

        [JsonPropertyName("projectManager")]
        public required string ProjectManager { get; set; }

        [JsonPropertyName("projectManagerNumber")]
        public required string ProjectManagerNumber { get; set; }

        [JsonPropertyName("taskManager")]
        public required string TaskManager { get; set; }

        [JsonPropertyName("taskManagerNumber")]
        public required string TaskManagerNumber { get; set; }

        //[JsonPropertyName("billed")]
        //public required decimal Billed { get; set; } = 0;

        //[JsonPropertyName("unbilled")]
        //public required decimal Unbilled { get; set; } = 0;

        //[JsonPropertyName("ar")]
        //public required decimal AR { get; set; } = 0;

        [JsonPropertyName("invoiceNumber")]
        public string InvoiceNumber { get; set; } = string.Empty;

        [JsonPropertyName("invoiceBalance")]
        public required decimal InvoiceBalance { get; set; } = 0;

        [JsonPropertyName("ar30Less")]
        public required decimal AR30_Less { get; set; } = 0;

        [JsonPropertyName("ar31To45")]
        public required decimal AR31_45 { get; set; } = 0;

        [JsonPropertyName("ar46To60")]
        public required decimal AR46_60 { get; set; } = 0;

        [JsonPropertyName("ar61To90")]
        public required decimal AR61_90 { get; set; } = 0;

        [JsonPropertyName("ar91To120")]
        public required decimal AR91_120 { get; set; } = 0;

        [JsonPropertyName("ar120Plus")]
        public required decimal AR120_More { get; set; } = 0;
        [JsonPropertyName("invoiceDate")]
        public required DateOnly InvoiceDate { get; set; }
        [JsonPropertyName("daysOld")]
        public required decimal DaysOld { get; set; } = 0;
    }

    public record ARCollectionItem
    {
        [JsonPropertyName("projectName")]
        public required string ProjectName { get; set; }

        [JsonPropertyName("taskName")]
        public required string TaskName { get; set; }

        [JsonPropertyName("project")]
        public required string Project { get; set; }

        [JsonPropertyName("task")]
        public required string Task { get; set; }

        [JsonPropertyName("taskManager")]
        public required string TaskManager { get; set; }

        [JsonPropertyName("taskManagerLastName")]
        public required string TaskManagerLastName { get; set; }

        [JsonPropertyName("taskManagerFirstName")]
        public required string TaskManagerFirstName { get; set; }

        [JsonPropertyName("taskManagerOrg")]
        public required string TaskManagerOrg { get; set; }

        [JsonPropertyName("projectOrg")]
        public required string ProjectOrg { get; set; }

        [JsonPropertyName("clientID")]
        public required string ClientID { get; set; }

        [JsonPropertyName("clientName")]
        public required string ClientName { get; set; }

        [JsonPropertyName("description1")]
        public required string Description1 { get; set; }

        [JsonPropertyName("description2")]
        public required string Description2 { get; set; }

        [JsonPropertyName("invoice")]
        public required string Invoice { get; set; }

        [JsonPropertyName("transDate")]
        public required DateOnly TransDate { get; set; }

        [JsonPropertyName("account")]
        public required string Account { get; set; }

        [JsonPropertyName("amount")]
        public required decimal Amount { get; set; }

        [JsonPropertyName("company")]
        public required string Company { get; set; }
    }

    public record ARAgingItem
    {
        [JsonPropertyName("projectManager")]
        public required string ProjectManager { get; set; }

        [JsonPropertyName("project")]
        public required string Project { get; set; }

        [JsonPropertyName("projectName")]
        public required string ProjectName { get; set; }

        [JsonPropertyName("clientName")]
        public required string ClientName { get; set; }

        [JsonPropertyName("current")]
        public required string Current { get; set; }

        [JsonPropertyName("ar31To60")]
        public required decimal AR31_60 { get; set; } = 0;

        [JsonPropertyName("ar61To90")]
        public required decimal AR61_90 { get; set; } = 0;

        [JsonPropertyName("ar90Plus")]
        public required decimal AR90_More { get; set; } = 0;

        [JsonPropertyName("totalAR")]
        public required decimal TotalAR { get; set; } = 0;
    }

    public class OutstandingARService : IOutstandingARService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly IUserContext _userContext;
        private readonly IEmployeesService _employeesService;
        private readonly string _visionConnectionString;
        private readonly string _BIConnectionString;

        public OutstandingARService(
            IConfigurationService configurationService,
            IEmployeesService employeesService,
            IUserContext userContext,
            IMemoryCache memoryCache
        )
        {
            _BIConnectionString = configurationService.BIConnectionString;
            _visionConnectionString = configurationService.VisionConnectionString;
            _employeesService = employeesService;
            _userContext = userContext;
            _memoryCache = memoryCache;
        }

        public async Task<Result<List<OutstandingARItem>>> GetOutstandingARItems()
        {
            var results = new List<OutstandingARItem>();
            var projectManagersResult = await _userContext.GetProjectManagers();
            if (projectManagersResult.IsFailure)
                return Result.Failure<List<OutstandingARItem>>(projectManagersResult.Error);

            var projectManagers = projectManagersResult.Value;

            using (var connection = new SqlConnection(_BIConnectionString))
            {
                connection.Open();

                string sql = """
                    WITH PRSummary_Ranked AS (
                        SELECT
                            ProjectNumber,
                            TaskNumber,
                            Period,
                            ROW_NUMBER() OVER (PARTITION BY ProjectNumber, TaskNumber ORDER BY Period DESC) as RowNumber
                        FROM
                            _Atwell_BI_FACT_PRSummary
                    )
                    SELECT
                        _Atwell_BI_FACT_AR.WBS1 as Project,
                        _Atwell_BI_FACT_AR.WBS2 as Task,
                        _Atwell_BI_DIM_PR.L1_ProjName as ProjectName,
                        _Atwell_BI_DIM_PR.L2_TaskName as TaskName,
                        _Atwell_BI_DIM_PR.L1_BillingClientID as ClientID,
                        _Atwell_BI_DIM_PR.L1_BillingClientName as ClientName,
                        _Atwell_BI_DIM_PR.L1_PMName as ProjectManager,
                        _Atwell_BI_DIM_PR.L1_PMID as ProjectManagerNumber,
                        _Atwell_BI_DIM_PR.L2_PMName as TaskManager,
                        _Atwell_BI_DIM_PR.L2_PMID as TaskManagerNumber,
                        _Atwell_BI_FACT_AR.InvoiceNumber,
                        _Atwell_BI_FACT_AR.InvoiceBalance,
                        _Atwell_BI_FACT_AR.[Aging_0-30] as AR30_Less,
                        _Atwell_BI_FACT_AR.[Aging_31-45] as AR31_45,
                        _Atwell_BI_FACT_AR.[Aging_46-60] as AR46_60,
                        _Atwell_BI_FACT_AR.[Aging_61-90] as AR61_90,
                        _Atwell_BI_FACT_AR.[Aging_91-120] as AR91_120,
                        _Atwell_BI_FACT_AR.[Aging_120+] as AR120_More,
                        _Atwell_BI_FACT_AR.DaysOld,
                        PRSummary_Ranked.Period,
                        _Atwell_BI_FACT_AR.InvoiceDate,
                        _Atwell_BI_FACT_AR.DaysOld
                    FROM
                        _Atwell_BI_FACT_AR 
                        INNER JOIN _Atwell_BI_DIM_PR on _Atwell_BI_FACT_AR.WBS1 = _Atwell_BI_DIM_PR.L1_ProjNumber AND _Atwell_BI_FACT_AR.WBS2 = _Atwell_BI_DIM_PR.L2_TaskNumber
                        INNER JOIN PRSummary_Ranked on _Atwell_BI_FACT_AR.WBS1 = PRSummary_Ranked.ProjectNumber AND _Atwell_BI_FACT_AR.WBS2 = PRSummary_Ranked.TaskNumber
                    WHERE
                        _Atwell_BI_FACT_AR.DaysOld > 75
                        AND (_Atwell_BI_DIM_PR.L1_PMID IN @ProjectManagers OR _Atwell_BI_DIM_PR.L2_PMID IN @ProjectManagers)
                        AND PRSummary_Ranked.RowNumber = 1;
                    """;

                results = (await connection.QueryAsync<OutstandingARItem>(sql, new
                {
                    ProjectManagers = projectManagers.Select(x => x.EmployeeNumber)
                })).ToList();
            }

            return Result.Success(results);
        }

        // TODO: convert to use BI tables
        public async Task<Result<List<ARCollectionItem>>> GetARCollections(string username, string? projectManagerEmployeeNumber)
        {
            string cacheKey = $"AR_COLLECTIONS_{projectManagerEmployeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out List<ARCollectionItem>? cachedResults) && cachedResults is not null)
            {
                return Result.Success(cachedResults);
            }

            var currentEmployeeResult = await _employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployeeResult.IsFailure)
                return Result.Failure<List<ARCollectionItem>>(currentEmployeeResult.Error);

            var currentEmployee = currentEmployeeResult.Value;

            List<Employee> projectManagers;
            if (string.IsNullOrWhiteSpace(projectManagerEmployeeNumber) || projectManagerEmployeeNumber == "null")
            {
                var projectManagersResult = await _userContext.GetProjectManagers();
                if (projectManagersResult.IsFailure)
                    return Result.Failure<List<ARCollectionItem>>(projectManagersResult.Error);
                projectManagers = projectManagersResult.Value;
            }
            else
            {
                var projectManagersResult = await _employeesService.GetProjectManagersUnderProjectManager(projectManagerEmployeeNumber);
                if (projectManagersResult.IsFailure)
                    return Result.Failure<List<ARCollectionItem>>(projectManagersResult.Error);
                projectManagers = projectManagersResult.Value;
            }

            var isAdminResult = await _employeesService.IsEmployeeAdmin(currentEmployee);
            bool currentEmployeeIsAdmin = isAdminResult.IsSuccess && isAdminResult.Value;

            if (!currentEmployeeIsAdmin && !projectManagers.Any(p => p.EmployeeNumber == projectManagerEmployeeNumber))
            {
                return Result.Failure<List<ARCollectionItem>>(Error.Forbidden("User does not have access to view AR collections for this project manager."));
            }

            var projectManagerIds = projectManagers.Select(x => x.EmployeeNumber);
            List<ARCollectionItem> results = new List<ARCollectionItem>();

            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();

                string sql = """
                             SELECT
                                 min(PR.Name) as ProjectName,
                                 min(Level2.Name) as TaskName,
                                 min(LedgerAR.WBS1) as Project,
                                 min(LedgerAR.WBS2) as Task,
                                 min(EM.Employee) as TaskManager,
                                 min(EM.Lastname) as TaskManagerLastName,
                                 min(EM.FirstName) as TaskManagerFirstName,
                                 min(EM.ORG) as TaskManagerOrg,
                                 min(LEVEL2.ORG) as ProjectOrg,
                                 min(CL.ClientID) as ClientID,
                                 min(CL.Name) as ClientName,
                                 min(LedgerAR.Desc1) as Description1,
                                 min(LedgerAR.Desc2) as Description2,
                                 min(LedgerAR.Invoice) as Invoice,
                                 min(LedgerAR.TransDate) as TransDate,
                                 min(LedgerAR.Account) as Account,
                                 sum(-LedgerAR.amount) as Amount,
                                 min(LedgerAR.BankCode) as Company
                             FROM
                                 LedgerAR
                                 LEFT JOIN CFGBanks on CFGBanks.Code = LedgerAR.BankCode
                                 LEFT JOIN CA ON LedgerAR.Account = CA.Account
                                 LEFT JOIN PR AS LEVEL3 ON LedgerAR.WBS1 = LEVEL3.WBS1 AND LedgerAR.WBS2 = LEVEL3.WBS2 And LedgerAR.WBS3 = LEVEL3.WBS3
                                 LEFT JOIN PR AS LEVEL2 ON(LEVEL3.WBS1 = LEVEL2.WBS1 AND LEVEL3.WBS2 = LEVEL2.WBS2 and LEVEL2.WBS3 = ' ')
                                 LEFT JOIN PR ON(LEVEL3.WBS1 = PR.WBS1 AND PR.WBS2 = ' ' AND PR.WBS3 = ' ')
                                 LEFT JOIN CL ON LEVEL2.ClientID = CL.ClientID
                                 LEFT JOIN ORGANIZATION ON Organization.Org = LedgerAR.Org
                                 LEFT JOIN EM on LEVEL2.ProjMgr = EM.Employee
                             WHERE
                                 LedgerAR.AutoEntry = 'N'
                                 AND LedgerAR.BankCode is not null
                                 AND TransType = 'CR'
                                 AND(LedgerAR.Account = 110.00 OR LedgerAR.Account = 200.00 and LedgerAR.Desc1 NOT LIKE '%Deposit%')
                                 AND CFGBanks.Company = @CompanyNumber
                                 AND LedgerAR.Period <= @CurrentPeriod
                                 AND LedgerAR.amount <> 0
                                 AND(LedgerAR.TransDate > GetDate() - 31 And LedgerAR.TransDate <= GetDate() + 1)
                                 AND EM.Employee IN @ProjectManagers
                             Group by
                                 IsNull(CL.Name, ''),
                                 IsNull(CONVERT(varchar(10), LedgerAR.Transdate, 20), ''),
                                 LedgerAR.BankCode,
                                 LedgerAR.Refno,
                                 LedgerAR.Pkey
                             ORDER BY
                                 ClientName, Project, Task
                    """;
                results = (await connection.QueryAsync<ARCollectionItem>(sql, new { ProjectManagers = projectManagerIds, CompanyNumber = currentEmployee.Company, CurrentPeriod = DateTime.Today.ToPeriodFormat() })).AsList();

                _memoryCache.Set(cacheKey, results, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));
                return Result.Success(results);
            }
        }

        public async Task<Result<List<ARAgingItem>>> GetARAging(string? projectManagerEmployeeNumber = null)
        {
            string cacheKey = $"AR_AGING_{projectManagerEmployeeNumber}";

            if (_memoryCache.TryGetValue(cacheKey, out List<ARAgingItem>? cachedResults) && cachedResults is not null)
            {
                return Result.Success(cachedResults);
            }

            var results = new List<ARAgingItem>();
            List<Employee> projectManagers;
            if (string.IsNullOrWhiteSpace(projectManagerEmployeeNumber) || projectManagerEmployeeNumber == "null")
            {
                var projectManagersResult = await _userContext.GetProjectManagers();
                if (projectManagersResult.IsFailure)
                    return Result.Failure<List<ARAgingItem>>(projectManagersResult.Error);
                projectManagers = projectManagersResult.Value;
            }
            else
            {
                var projectManagersResult = await _employeesService.GetProjectManagersUnderProjectManager(projectManagerEmployeeNumber!);
                if (projectManagersResult.IsFailure)
                    return Result.Failure<List<ARAgingItem>>(projectManagersResult.Error);
                projectManagers = projectManagersResult.Value;
            }

            using (var connection = new SqlConnection(_BIConnectionString))
            {
                connection.Open();
                string sql = """
                    SELECT
                        _Atwell_BI_DIM_PR.L1_PMName as ProjectManager,
                        _Atwell_BI_FACT_AR.WBS1 as Project,
                        _Atwell_BI_DIM_PR.L1_ProjName as ProjectName,
                        _Atwell_BI_DIM_PR.L1_BillingClientName as ClientName,
                        SUM(_Atwell_BI_FACT_AR.[Aging_0-30]) as [Current],
                        SUM(_Atwell_BI_FACT_AR.[Aging_31-45] + _Atwell_BI_FACT_AR.[Aging_46-60]) as AR31_60,
                        SUM(_Atwell_BI_FACT_AR.[Aging_61-90]) as AR61_90,
                        SUM(_Atwell_BI_FACT_AR.[AR_TotalOver90]) as AR90_More,
                        SUM(_Atwell_BI_FACT_AR.InvoiceBalance) as TotalAR
                    FROM
                        _Atwell_BI_FACT_AR 
                        INNER JOIN _Atwell_BI_DIM_PR on _Atwell_BI_FACT_AR.WBS1 = _Atwell_BI_DIM_PR.L1_ProjNumber AND _Atwell_BI_FACT_AR.WBS2 = _Atwell_BI_DIM_PR.L2_TaskNumber
                    WHERE
                        (_Atwell_BI_DIM_PR.L1_PMID IN @ProjectManagers OR _Atwell_BI_DIM_PR.L2_PMID IN @ProjectManagers)
                    GROUP BY
                        _Atwell_BI_DIM_PR.L1_PMName,
                        _Atwell_BI_FACT_AR.WBS1,
                        _Atwell_BI_DIM_PR.L1_ProjName,
                        _Atwell_BI_DIM_PR.L1_BillingClientName
                    """;
                results = (await connection.QueryAsync<ARAgingItem>(sql, new
                {
                    ProjectManagers = projectManagers.Select(x => x.EmployeeNumber)
                })).ToList();

                _memoryCache.Set(cacheKey, results, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));
            }
            return Result.Success(results);
        }
    }
}
