using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.WebApi.ProjectsByDay.ViewModels;
using UnifiedPlatform.WebApi.Services;

namespace UnifiedPlatform.WebApi.ProjectsByDay.Services
{
    public class VisionService : IVisionService
    {
        private readonly string _visionConnectionString;

        public VisionService(IConnectionStringsService connectionStringsService)
        {
            _visionConnectionString = connectionStringsService.VisionConnectionString;
        }

        public async Task<List<ProjectSummary>> GetProjectSummariesForDayAsync(DateOnly date)
        {
            string sql = """
                SELECT
                    CONCAT(ISNULL(EM.LastName, ''), ', ', ISNULL(EM.FirstName, '')) AS ProjectManager,
                    CONCAT(ISNULL(Contacts.LastName, ''), ', ', ISNULL(Contacts.FirstName, '')) AS Contact,
                    CL.Name AS Client,
                    CASE
                        WHEN PR.WBS2 <> ' ' THEN CONCAT(PR.WBS1, ': ', PR.WBS2)
                        ELSE PR.WBS1
                    END AS Project,
                    PR.LongName AS ProjectName,
                    CASE
                        WHEN ProjectCustomTabFields.custMunicipality IS NOT NULL AND ProjectCustomTabFields.custMunicipality <> '' AND ProjectCustomTabFields.custMunicipality <> '.'
                             THEN ProjectCustomTabFields.custMunicipality + ', ' + ISNULL(PR.State, '')
                        ELSE ISNULL(PR.State, '')
                    END AS Location,
                    FORMAT(PR.Fee, 'C0') AS Contract,
                    SUBSTRING(dbo.udf_StripHTML(ISNULL(ProjectCustomTabFields.custProjectInstructions, '')), 0, 200) AS Description,
                    CONVERT(date, Projects_StageChanges.custStageDate) AS StageDate
                FROM
                    PR
                    LEFT JOIN EM ON PR.ProjMgr = EM.Employee
                    LEFT JOIN CL ON PR.ClientID = CL.ClientID
                    LEFT JOIN Contacts ON PR.ContactID = Contacts.ContactID
                    LEFT JOIN ProjectCustomTabFields ON PR.WBS1 = ProjectCustomTabFields.WBS1 AND PR.WBS2 = ProjectCustomTabFields.WBS2
                    LEFT JOIN Projects_StageChanges ON PR.WBS1 = Projects_StageChanges.WBS1 AND PR.WBS2 = Projects_StageChanges.WBS2
                WHERE
                    CONVERT(date, Projects_StageChanges.custStageDate) = @Date
                    AND Projects_StageChanges.custPreviousStage = 'Signed'
                    AND PR.ChargeType = 'R'
                    AND PR.Responsibility = 'Si'
                    AND PR.Name NOT LIKE 'Reimb%'
                    AND PR.WBS1 NOT LIKE '%.99'
                    AND PR.WBS2 <> '99'
                    AND CL.CurrentStatus <> 'Confidential'
                    AND PR.ClientConfidential <> 'Y'
                    AND EM.HomeCompany = '00'
                ORDER BY
                    EM.LastName, PR.WBS1, PR.WBS2;
                """;

            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();

                return (await connection.QueryAsync<ProjectSummary>(sql, new { Date = date })).AsList();
            }
        }

        public async Task<List<ProjectSummary>> GetProjectSummariesForDateRangeAsync(DateOnly startDate, DateOnly endDate)
        {
            string projectsQuery = """
                SELECT
                    CONCAT(ISNULL(EM.LastName, ''), ', ', ISNULL(EM.FirstName, '')) AS ProjectManager,
                    CONCAT(ISNULL(Contacts.LastName, ''), ', ', ISNULL(Contacts.FirstName, '')) AS Contact,
                    CL.Name AS Client,
                    CASE
                        WHEN PR.WBS2 <> ' ' THEN CONCAT(PR.WBS1, ': ', PR.WBS2)
                        ELSE PR.WBS1
                    END AS Project,
                    PR.LongName AS ProjectName,
                    CASE
                        WHEN ProjectCustomTabFields.custMunicipality IS NOT NULL AND ProjectCustomTabFields.custMunicipality <> '' AND ProjectCustomTabFields.custMunicipality <> '.'
                             THEN ProjectCustomTabFields.custMunicipality + ', ' + ISNULL(PR.State, '')
                        ELSE ISNULL(PR.State, '')
                    END AS Location,
                    FORMAT(PR.Fee, 'C0') AS Contract,
                    SUBSTRING(dbo.udf_StripHTML(ISNULL(ProjectCustomTabFields.custProjectInstructions, '')), 0, 200) AS Description,
                    CONVERT(date, Projects_StageChanges.custStageDate) AS StageDate,
                    PR.ChargeType
                FROM
                    PR
                    LEFT JOIN EM ON PR.ProjMgr = EM.Employee
                    LEFT JOIN CL ON PR.ClientID = CL.ClientID
                    LEFT JOIN Contacts ON PR.ContactID = Contacts.ContactID
                    LEFT JOIN ProjectCustomTabFields ON PR.WBS1 = ProjectCustomTabFields.WBS1 AND PR.WBS2 = ProjectCustomTabFields.WBS2
                    LEFT JOIN Projects_StageChanges ON PR.WBS1 = Projects_StageChanges.WBS1 AND PR.WBS2 = Projects_StageChanges.WBS2
                WHERE
                    CONVERT(date, Projects_StageChanges.custStageDate) >= @StartDate
                    AND CONVERT(date, Projects_StageChanges.custStageDate) <= @EndDate
                    AND Projects_StageChanges.custPreviousStage = 'Signed'
                    AND PR.ChargeType = 'R'
                    AND PR.Responsibility = 'Si'
                    AND PR.Name NOT LIKE 'Reimb%'
                    AND PR.WBS1 NOT LIKE '%.99'
                    AND PR.WBS2 <> '99'
                    AND CL.CurrentStatus <> 'Confidential'
                    AND PR.ClientConfidential <> 'Y'
                    AND EM.HomeCompany = '00'
                ORDER BY
                    EM.LastName, PR.WBS1, PR.WBS2;
                """;

            string proposalsQuery = """
                SELECT
                    CONCAT(ISNULL(EM.LastName, ''), ', ', ISNULL(EM.FirstName, '')) AS ProjectManager,
                    CONCAT(ISNULL(Contacts.LastName, ''), ', ', ISNULL(Contacts.FirstName, '')) AS Contact,
                    CL.Name AS Client,
                    PR.WBS1 AS Project,
                    PR.LongName AS ProjectName,
                    CASE
                        WHEN ProjectCustomTabFields.custMunicipality IS NOT NULL AND ProjectCustomTabFields.custMunicipality <> '' AND ProjectCustomTabFields.custMunicipality <> '.'
                             THEN ProjectCustomTabFields.custMunicipality + ', ' + ISNULL(PR.State, '')
                        ELSE ISNULL(PR.State, '')
                    END AS Location,
                    FORMAT(PR.Fee, 'C0') AS Contract,
                    Contract = CASE WHEN PR.Fee <= 1
                               THEN FORMAT(Opportunity.Revenue, 'C0')
                               ELSE FORMAT(PR.Fee, 'C0')
                               END,
                    Description = CASE WHEN SUBSTRING(dbo.udf_StripHTML(IsNull(ProjectCustomTabFields.custProjectInstructions, ' ')), 0, 100) = '' THEN SUBSTRING(dbo.udf_StripHTML(IsNull(Opportunity.description,' ')),0,100) ELSE SUBSTRING(dbo.udf_StripHTML(IsNull(ProjectCustomTabFields.custProjectInstructions,' ')),0,100) END,
                    PR.CreateDate AS StageDate,
                    PR.ChargeType
                FROM
                    PR
                    LEFT JOIN EM ON PR.ProjMgr = EM.Employee
                    LEFT JOIN CL ON PR.ClientID = CL.ClientID
                    LEFT JOIN Contacts ON PR.ContactID = Contacts.ContactID
                    LEFT JOIN ProjectCustomTabFields ON PR.WBS1 = ProjectCustomTabFields.WBS1 AND PR.WBS2 = ProjectCustomTabFields.WBS2
                    LEFT JOIN Opportunity on PR.OpportunityID = Opportunity.OpportunityID
                WHERE
                    CONVERT(DATE, PR.CreateDate) >= @StartDate
                    AND CONVERT(DATE, PR.CreateDate) <= @EndDate
                    AND PR.ChargeType = 'P'
                    AND PR.LongName NOT LIKE '%Confidential%'
                    AND CL.CurrentStatus<> 'Confidential'
                    AND PR.ClientConfidential<> 'Y'
                    AND EM.HomeCompany = '00'
                ORDER BY
                    EM.LastName, PR.WBS1, PR.WBS2;
                """;

            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();

                var projects = (await connection.QueryAsync<ProjectSummary>(projectsQuery, new { StartDate = startDate, EndDate = endDate })).AsList();
                var proposals = (await connection.QueryAsync<ProjectSummary>(proposalsQuery, new { StartDate = startDate, EndDate = endDate })).AsList();

                return projects.Concat(proposals).ToList();
            }
        }
    }
}
