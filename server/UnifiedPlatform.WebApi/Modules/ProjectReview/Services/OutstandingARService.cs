using System.Text.Json.Serialization;
using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Security;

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

    public class OutstandingARService : IOutstandingARService
    {
        private readonly string _biConnectionString;
        private readonly IUserContext _userContext;

        public OutstandingARService(
            IConfigurationService configurationService,
            IUserContext userContext
        )
        {
            _biConnectionString = configurationService.BIConnectionString;
            _userContext = userContext;
        }

        public async Task<List<OutstandingARItem>> GetOutstandingARItems()
        {
            var results = new List<OutstandingARItem>();
            var projectManagers = await _userContext.GetProjectManagers();

            using (var connection = new SqlConnection(_biConnectionString))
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

            return results;
        }
    }
}
