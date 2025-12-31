using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public class ProjectsService : IProjectsService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly string _visionConnectionString;

        public ProjectsService(IConfigurationService configurationService, IMemoryCache memoryCache)
        {
            _visionConnectionString = configurationService.VisionConnectionString;
            _memoryCache = memoryCache;
        }

        public async Task<List<Project>> GetProjectsForProjectManager(string projectManager)
        {
            string cacheKey = $"PROJECTS_{projectManager}";

            if (_memoryCache.TryGetValue(cacheKey, out List<Project>? cachedResults))
            {
                return cachedResults!;
            }

            var results = new List<Project>();
            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();

                string sql = """
                             SELECT TOP(5000)
                                WBS1Name as ProjectName,
                                WBS2Name as TaskName,
                                AH_Project_Summary.WBS1 as ProjectNumber,
                                AH_Project_Summary.WBS2 as TaskNumber,
                                wbs2Org as Org,
                                wbs2Stage as Stage,
                                PR.Status,
                                ProjectCustomTabFields.custStatusReason as StatusReason,
                                wbs2Client as Client,
                                wbs2ClName as ClientName,
                                wbs2ProjMgr as TaskManager,
                                wbs2PrgLN as TaskManagerLastName,
                                wbs2PrgFN as TaskManagerFirstName,
                                billedJTD as BilledJTD,
                                unbilledJTD as UnbilledJTD,
                                arJTD as ARJobToDate,
                                wbs2PrimaryContactID as PrimaryContactID,
                                wbs2PrimaryContactLN as PrimaryContactLastName,
                                wbs2PrimaryContactFN as PrimaryContactFirstName,
                                wbs2ProjectType as ProjectType,
                                wbs2PrimaryService as PrimaryService,
                                wbs2ProposalNumber as ProposalNumber,
                                wbs2Fee as Fee,
                                wbs2FeeTypeAbbr as FeeTypeAbbr,
                                wbs2FeeType as FeeType,
                                wbs2Retainer as Retainer,
                                wbs2ContractProposalDate as ContractProposalDate,
                                wbs2StartDate as StartDate,
                                wbs2StartDate as EndDate,
                                wbs2Longitude as Longitude,
                                wbs2Latitude as Latitude,
                                ltotHrs,
                                CAST(ltotBill as NUMERIC (20,0)) as ltotBill,
                                CAST(etotAmt_Direct as NUMERIC (20, 0)) as etotAmt_Direct,
                                CAST(etotAmt_Reimb as NUMERIC (20, 0)) as etotAmt_Reimb,
                                CAST(etotBill_Direct as NUMERIC (20, 0)) as etotBill_Direct,
                                CAST(etotBill_Reimb as NUMERIC (20, 0)) as etotBill_Reimb,
                                CAST(billJTD as NUMERIC (20, 0)) as billJTD,
                                CAST(billedJTD as NUMERIC (20, 0)) as billedJTD,
                                CAST(unbilledJTD as NUMERIC (20, 0)) as unbilledJTD,
                                CAST(arJTD as NUMERIC (20, 0)) as arJTD,
                                CAST(recdJTD as NUMERIC (20, 0)) as recdJTD,
                                CAST(revJTD as NUMERIC (20, 0)) as revJTD,
                                CAST(varAmt as NUMERIC (20, 0)) as varAmt,
                                CAST(BdgtSpent as NUMERIC(20, 0)) as BudgetSpent,
                                CAST(ovrbdgtAmt as NUMERIC (20, 0)) as OverBudgetAmount,
                                CAST(pctbdgtUsed as NUMERIC (10, 0)) as PercentBudgetUsed,
                                CAST(wbs1Fee as NUMERIC(20, 0)) as TotalContractAmount,
                                CAST(wbs1BdgtSpent as NUMERIC(20, 0)) as TotalBudgetSpent,
                                (CAST(wbs1Fee as NUMERIC(20, 0)) - CAST(wbs1BdgtSpent as NUMERIC(20, 0))) as TotalBudgetRemaining
                            FROM
                                dbo.AH_Project_Summary
                                INNER JOIN PR on AH_Project_Summary.WBS1 = PR.WBS1 AND AH_Project_Summary.WBS2 = PR.WBS2
                                INNER JOIN ProjectCustomTabFields on PR.WBS1 = ProjectCustomTabFields.WBS1 AND PR.WBS2 = ProjectCustomTabFields.WBS2
                            WHERE
                                AH_Project_Summary.ChargeType = 'R'
                                AND AH_Project_Summary.wbs2Status <> 'D'
                                AND (AH_Project_Summary.wbs3ProjMgr = @ProjectManager OR AH_Project_Summary.wbs2ProjMgr = @ProjectManager OR AH_Project_Summary.wbs1ProjMgr = @ProjectManager)
                            ORDER BY ISNULL(AH_Project_Summary.wbs2ContractProposalDate, AH_Project_Summary.LastTimeEntryOverall) DESC
                            """;

                results = (await connection.QueryAsync<Project>(sql, new { ProjectManager = projectManager })).AsList();
            }
            _memoryCache.Set(cacheKey, results, new MemoryCacheEntryOptions().SetAbsoluteExpiration(DateTimeOffset.Now.AddMinutes(15)));

            return results!;
        }
    }
}
