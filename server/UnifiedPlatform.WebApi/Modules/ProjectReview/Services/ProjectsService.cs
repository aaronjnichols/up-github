using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public class ProjectsService : IProjectsService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly string _BIConnectionString;
        private readonly string _visionConnectionString;

        public ProjectsService(IConfigurationService configurationService, IMemoryCache memoryCache)
        {
            _BIConnectionString = configurationService.BIConnectionString;
            _visionConnectionString = configurationService.VisionConnectionString;
            _memoryCache = memoryCache;
        }

        public async Task<Result<List<Project>>> GetProjectsForProjectManager(string projectManager)
        {
            string cacheKey = $"PROJECTS_{projectManager}";

            if (_memoryCache.TryGetValue(cacheKey, out List<Project>? cachedResults) && cachedResults is not null)
            {
                return Result.Success(cachedResults);
            }

            var results = new List<Project>();
            using (var connection = new SqlConnection(_BIConnectionString))
            {
                await connection.OpenAsync();

                string sql = """
                             SELECT DISTINCT TOP(5000)
                                _Atwell_BI_DIM_PR.L1_ProjName as ProjectName,
                                _Atwell_BI_DIM_PR.L2_TaskName as TaskName,
                                _Atwell_BI_DIM_PR.L1_ProjNumber as ProjectNumber,
                                _Atwell_BI_DIM_PR.L2_TaskNumber as TaskNumber,
                                _Atwell_BI_DIM_PR.LL_OrgID as OrgID,
                                AH_Project_Summary.wbs2Stage as Stage,
                                _Atwell_BI_DIM_PR.LL_Status as Status,
                                ProjectCustomTabFields.custStatusReason as StatusReason,
                                _Atwell_BI_DIM_CL.ClientNumber as Client,
                                _Atwell_BI_DIM_CL.ClientName,
                                _Atwell_BI_DIM_PR.L2_PMName as TaskManager,
                                LTRIM(RTRIM(SUBSTRING(L2_PMName, 1, CHARINDEX(',', L2_PMName) - 1))) AS TaskManagerLastName,
                                LTRIM(RTRIM(SUBSTRING(L2_PMName, CHARINDEX(',', L2_PMName) + 1, LEN(L2_PMName)))) AS TaskManagerFirstName,
                                AH_Project_Summary.billedJTD as BilledJTD,
                                AH_Project_Summary.unbilledJTD as UnbilledJTD,
                                AH_Project_Summary.arJTD as ARJobToDate,
                                _Atwell_BI_DIM_PR.LL_ClientID,
                                CASE
                                    WHEN CHARINDEX(',', _Atwell_BI_DIM_Opps.[Primary Contact]) > 0
                                        THEN LTRIM(RTRIM(SUBSTRING(_Atwell_BI_DIM_Opps.[Primary Contact], 1, CHARINDEX(',', _Atwell_BI_DIM_Opps.[Primary Contact]) - 1)))
                                        ELSE NULL
                                        END AS PrimaryContactLastName,
                                LTRIM(RTRIM(SUBSTRING(_Atwell_BI_DIM_Opps.[Primary Contact], CHARINDEX(',', _Atwell_BI_DIM_Opps.[Primary Contact]) + 1, LEN(_Atwell_BI_DIM_Opps.[Primary Contact])))) AS PrimaryContactFirstName,
                                _Atwell_BI_DIM_PR.L2_ServiceTypeID,
                                AH_Project_Summary.wbs2PrimaryService as PrimaryService,
                                _Atwell_BI_DIM_Opps.L1_ProposalWBS1Number,
                                _Atwell_BI_DIM_PR.LL_CompFeeTotal,
                                CASE 
                                    WHEN wbs1FeeType IS NULL THEN NULL
                                    WHEN wbs1FeeType = 'Custom Fee' THEN 'CF'
                                    WHEN wbs1FeeType = 'Fixed Fee' THEN 'FF'
                                    WHEN wbs1FeeType = 'Fixed Fee + Direct Expense Reimbursables' THEN 'FF+DER'
                                    WHEN wbs1FeeType = 'Time & Materials estimate' THEN 'TM-E'
                                    WHEN wbs1FeeType = 'Time & Materials not to exceed' THEN 'TM-NTE'
                                    WHEN wbs1FeeType = 'Time & Materials-internal Estimate Only' THEN 'TM-IE'
                                    WHEN wbs1FeeType = 'Time & Materials-range' THEN 'TMR'
                                    WHEN wbs1FeeType = 'Tree Survey Fees' THEN 'TSF'
                                    ELSE NULL
                                    END AS wbs1FeeTypeAbbr,
                                _Atwell_BI_DIM_PR.L2_TaskFeeType as FeeType,
                                AH_Project_Summary.wbs2Retainer as Retainer,
                                _Atwell_BI_DIM_PR.L2_CreateDate as ContractProposalDate,
                                AH_Project_Summary.wbs2StartDate as StartDate,
                                AH_Project_Summary.wbs2StartDate as EndDate,
                                ISNULL(_Atwell_BI_DIM_PR.L2_CreateDate, _Atwell_BI_DIM_PR.L1_CreateDate) as CreateDate,
                                AH_Project_Summary.wbs2Longitude as Longitude,
                                AH_Project_Summary.wbs2Latitude as Latitude,
                                AH_Project_Summary.ltotHrs,
                                CAST(AH_Project_Summary.ltotBill as NUMERIC (20,0)) as ltotBill,
                                CAST(AH_Project_Summary.etotAmt_Direct as NUMERIC (20, 0)) as etotAmt_Direct,
                                CAST(AH_Project_Summary.etotAmt_Reimb as NUMERIC (20, 0)) as etotAmt_Reimb,
                                CAST(AH_Project_Summary.etotBill_Direct as NUMERIC (20, 0)) as etotBill_Direct,
                                CAST(AH_Project_Summary.etotBill_Reimb as NUMERIC (20, 0)) as etotBill_Reimb,
                                CAST(AH_Project_Summary.billJTD as NUMERIC (20, 0)) as billJTD,
                                CAST(AH_Project_Summary.billedJTD as NUMERIC (20, 0)) as billedJTD,
                                CAST(AH_Project_Summary.unbilledJTD as NUMERIC (20, 0)) as unbilledJTD,
                                CAST(AH_Project_Summary.arJTD as NUMERIC (20, 0)) as arJTD,
                                CAST(AH_Project_Summary.recdJTD as NUMERIC (20, 0)) as recdJTD,
                                CAST(AH_Project_Summary.revJTD as NUMERIC (20, 0)) as revJTD,
                                CAST(AH_Project_Summary.varAmt as NUMERIC (20, 0)) as varAmt,
                                CAST(AH_Project_Summary.BdgtSpent as NUMERIC(20, 0)) as BudgetSpent,
                                CAST(AH_Project_Summary.ovrbdgtAmt as NUMERIC (20, 0)) as OverBudgetAmount,
                                CAST(AH_Project_Summary.pctbdgtUsed as NUMERIC (10, 0)) as PercentBudgetUsed,
                                CAST(AH_Project_Summary.wbs1Fee as NUMERIC(20, 0)) as TotalContractAmount,
                                CAST(AH_Project_Summary.wbs1BdgtSpent as NUMERIC(20, 0)) as TotalBudgetSpent,
                                (CAST(AH_Project_Summary.wbs1Fee as NUMERIC(20, 0)) - CAST(AH_Project_Summary.wbs1BdgtSpent as NUMERIC(20, 0))) as TotalBudgetRemaining
                            FROM
                                _Atwell_BI_FACT_PRSummary
                                JOIN _Atwell_BI_FACT_LaborDetail on _Atwell_BI_FACT_LaborDetail.ProjectID = _Atwell_BI_FACT_PRSummary._Pkey_ProjectID
                                JOIN _Atwell_BI_DIM_PR ON _Atwell_BI_DIM_PR._Pkey_ProjectID = _Atwell_BI_FACT_LaborDetail.ProjectID
                                JOIN _Atwell_BI_DIM_CL on _Atwell_BI_DIM_CL._Pkey_ClientID = _Atwell_BI_DIM_PR.LL_ClientID
                                JOIN _Atwell_BI_DIM_Opps on _Atwell_BI_DIM_Opps.L1_Project = _Atwell_BI_FACT_PRSummary.ProjectNumber
                                INNER JOIN Vision.dbo.ProjectCustomTabFields on _Atwell_BI_FACT_PRSummary.ProjectNumber = ProjectCustomTabFields.WBS1 AND _Atwell_BI_FACT_PRSummary.TaskNumber = ProjectCustomTabFields.WBS2
                                JOIN Vision.dbo.AH_Project_Summary on Vision.dbo.AH_Project_Summary.WBS1 = _Atwell_BI_FACT_PRSummary.ProjectNumber AND Vision.dbo.AH_Project_Summary.WBS2 = _Atwell_BI_FACT_PRSummary.TaskNumber
                            WHERE
                                    _Atwell_BI_FACT_PRSummary.ChargeType = 'R'
                                    AND _Atwell_BI_DIM_PR.L2_TaskStatus <> 'Dormant'
                                    AND (_Atwell_BI_DIM_PR.L2_TaskManagerID = @ProjectManager OR _Atwell_BI_DIM_PR.L1_PMID = @ProjectManager)
                            ORDER BY ISNULL(_Atwell_BI_DIM_PR.L2_CreateDate, _Atwell_BI_DIM_PR.L1_CreateDate) DESC
                            """;

                results = (await connection.QueryAsync<Project>(sql, new { ProjectManager = projectManager })).AsList();
            }
            _memoryCache.Set(cacheKey, results, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));

            return Result.Success(results);
        }
    }
}
