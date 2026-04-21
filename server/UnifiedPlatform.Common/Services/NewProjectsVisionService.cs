using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.Common.Models.NewProjects;
using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services
{
    /// <inheritdoc />
    public class NewProjectsVisionService : INewProjectsVisionService
    {
        private readonly string _visionConnectionString;

        public NewProjectsVisionService(IConfigurationService configurationService)
        {
            _visionConnectionString = configurationService.VisionConnectionString;
        }

        /// <inheritdoc />
        public async Task<Result<List<FlattenedOrgCode>>> GetFlattenedOrgCodesAsync()
        {
            var orgCodesResult = await GetOrgCodesAsync();
            if (orgCodesResult.IsFailure)
                return Result.Failure<List<FlattenedOrgCode>>(orgCodesResult.Error);

            var organizationsResult = await GetOrganizationsAsync();
            if (organizationsResult.IsFailure)
                return Result.Failure<List<FlattenedOrgCode>>(organizationsResult.Error);

            var orgCodes = orgCodesResult.Value;
            var organizations = organizationsResult.Value;
            var flattenedOrgCodes = new List<FlattenedOrgCode>();

            foreach (var organization in organizations)
            {
                var organizationCodeParts = organization.Org.Split('.');
                var name = string.Empty;
                var fullCode = string.Empty;
                string? parentCode = null;

                for (int i = 0; i < organizationCodeParts.Length; i++)
                {
                    var organizationCodePart = organizationCodeParts[i];

                    var orgCode = orgCodes.FirstOrDefault(x => x.Code == organizationCodePart && x.OrgLevel == i + 1);

                    if (orgCode == null)
                        continue;

                    name += $" - {orgCode.Label}";
                    fullCode += "." + organizationCodePart;
                    fullCode = fullCode.TrimStart('.');

                    if (!flattenedOrgCodes.Any(x => x.FullCode == fullCode))
                    {
                        flattenedOrgCodes.Add(new FlattenedOrgCode
                        {
                            Code = organizationCodePart,
                            ParentCode = parentCode,
                            FullCode = fullCode,
                            Name = orgCode.Label,
                            FullName = name.TrimStart(" - ".ToCharArray()),
                            Level = i + 1,
                            LevelLabel = orgCode.OrgLevelLabel,
                            Status = orgCode.Status
                        });
                    }

                    parentCode = fullCode;
                }
            }

            return Result.Success(flattenedOrgCodes);
        }


        /// <inheritdoc />
        public Result<List<OrgCodeNode>> CreateHierarchy(IEnumerable<FlattenedOrgCode> flattenedOrgCodes)
        {
            if (!flattenedOrgCodes.Any())
                return Result.Success(new List<OrgCodeNode>());

            var hierarchy = new List<OrgCodeNode>();
            var topLevel = flattenedOrgCodes.Min(x => x.Level);
            var rootNodes = flattenedOrgCodes.Where(x => x.Level == topLevel);

            foreach (var rootNode in rootNodes)
            {
                hierarchy.Add(AddChildren(rootNode, flattenedOrgCodes, level: topLevel));
            }

            return Result.Success(hierarchy);
        }

        private OrgCodeNode AddChildren(FlattenedOrgCode flattedOrgCode, IEnumerable<FlattenedOrgCode> flattenedOrgCodes, int level)
        {

            var children = flattenedOrgCodes.Where(x => x.ParentCode == flattedOrgCode.FullCode && x.Level == level + 1);
            var childNodes = new List<OrgCodeNode>();

            foreach (var child in children)
            {
                childNodes.Add(AddChildren(child, flattenedOrgCodes, level + 1));
            }

            return new OrgCodeNode
            {
                OrgCode = flattedOrgCode,
                Children = childNodes
            };
        }

        /// <inheritdoc />
        public async Task<Result<List<OrgCode>>> GetOrgCodesAsync()
        {
            string sql = """
                ;WITH OrgLevels AS (
                    SELECT
                        CAST(SUBSTRING(LabelName, 4, 1) AS INT) AS [Level],
                        LabelValue
                    FROM
                        FW_CFGLabels
                    WHERE
                        LabelName IN ('org1Label', 'org2Label', 'org3Label', 'org4Label', 'org5Label')
                )
                SELECT
                    Code,
                    OrgLevel,
                    OrgLevels.LabelValue AS OrgLevelLabel,
                    Label,
                    Status
                FROM
                    CFGOrgCodes
                    JOIN OrgLevels ON CFGOrgCodes.OrgLevel = OrgLevels.[Level]
                WHERE
                    Status = 'A'
                ORDER BY
                    OrgLevel, Label;
            """;
            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();
                var results = (await connection.QueryAsync<OrgCode>(sql)).AsList();
                return Result.Success(results);
            }
        }

        /// <inheritdoc />
        public async Task<Result<List<Organization>>> GetOrganizationsAsync()
        {
            string sql = """
                SELECT
                    Org,
                    Name,
                    Status
                FROM
                    Organization
                WHERE
                    Status = 'A'
                ORDER BY
                    Org;
            """;
            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();
                var results = (await connection.QueryAsync<Organization>(sql)).AsList();
                return Result.Success(results);
            }
        }

        /// <inheritdoc />
        public async Task<Result<List<ProjectSummary>>> GetProjectSummariesForDayAsync(DateOnly date)
        {
            string sql = """
                SELECT
                    PR.Org as ProfitCenter,
                    CONCAT(ISNULL(EM.LastName, ''), ', ', ISNULL(EM.FirstName, '')) AS ProjectManager,
                    CONCAT(
                        ISNULL(Contacts.LastName, ''),
                        CASE
                            WHEN ISNULL(Contacts.LastName, '') <> '' AND ISNULL(Contacts.FirstName, '') <> '' THEN ', '
                            ELSE ''
                        END,
                        ISNULL(Contacts.FirstName, '')
                    ) AS Contact,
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
                    PR.Fee AS Contract,
                    SUBSTRING(dbo.udf_StripHTML(ISNULL(ProjectCustomTabFields.custProjectInstructions, '')), 0, 200) AS Description,
                    CONVERT(date, Projects_StageChanges.custStageDate) AS StageDate,
                    CONCAT(ISNULL(SVP.LastName, ''), ', ', ISNULL(SVP.PreferredName, SVP.FirstName)) AS SeniorVP,
                    CONCAT(ISNULL(RVP.LastName, ''), ', ', ISNULL(RVP.PreferredName, RVP.FirstName)) AS RegionalVP,
                    CONCAT(ISNULL(SrDir.LastName, ''), ', ', ISNULL(SrDir.PreferredName, SrDir.FirstName)) AS SeniorDirector,
                    CONCAT(ISNULL(Supervisor.LastName, ''), ', ', ISNULL(Supervisor.PreferredName, Supervisor.FirstName)) AS Director
                FROM
                    PR
                    LEFT JOIN EM ON PR.ProjMgr = EM.Employee
                    LEFT JOIN CL ON PR.ClientID = CL.ClientID
                    LEFT JOIN Contacts ON PR.ContactID = Contacts.ContactID
                    LEFT JOIN ProjectCustomTabFields ON PR.WBS1 = ProjectCustomTabFields.WBS1 AND PR.WBS2 = ProjectCustomTabFields.WBS2
                    LEFT JOIN Projects_StageChanges ON PR.WBS1 = Projects_StageChanges.WBS1 AND PR.WBS2 = Projects_StageChanges.WBS2
                    LEFT JOIN EM AS SVP ON SVP.Employee = ProjectCustomTabFields.custSecCorpDevMgr
                    LEFT JOIN EM AS RVP ON RVP.Employee = PR.Principal
                    LEFT JOIN EM AS SrDir ON SrDir.Employee = ProjectCustomTabFields.custVP
                    LEFT JOIN EM AS Supervisor ON Supervisor.Employee = PR.Supervisor
                WHERE
                    CONVERT(date, Projects_StageChanges.custStageDate) = @Date
                    AND Projects_StageChanges.custPreviousStage = 'Signed'
                    AND PR.ChargeType = 'R'
                    AND PR.Responsibility = 'Si'
                    AND PR.Name NOT LIKE 'Reimb%'
                    AND PR.WBS1 NOT LIKE '%.99'
                    AND PR.WBS2 <> '99'
                    AND (CL.CurrentStatus IS NULL OR CL.CurrentStatus <> 'Confidential')
                    AND PR.ClientConfidential <> 'Y'
                    AND EM.HomeCompany = '00'
                ORDER BY
                    EM.LastName, PR.WBS1, PR.WBS2;
                """;

            using (var connection = new SqlConnection(_visionConnectionString))
            {
                await connection.OpenAsync();
                var results = (await connection.QueryAsync<ProjectSummary>(sql, new { Date = date })).AsList();
                return Result.Success(results);
            }
        }

        /// <inheritdoc />
        public async Task<Result<List<ProjectSummary>>> GetProjectSummariesForDateRangeAsync(DateOnly startDate, DateOnly endDate)
        {
            string projectsQuery = """
                SELECT
                    PR.Org as ProfitCenter,
                    CONCAT(ISNULL(EM.LastName, ''), ', ', ISNULL(EM.FirstName, '')) AS ProjectManager,
                    CONCAT(
                        ISNULL(Contacts.LastName, ''),
                        CASE
                            WHEN ISNULL(Contacts.LastName, '') <> '' AND ISNULL(Contacts.FirstName, '') <> '' THEN ', '
                            ELSE ''
                        END,
                        ISNULL(Contacts.FirstName, '')
                    ) AS Contact,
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
                    PR.Fee AS Contract,
                    SUBSTRING(dbo.udf_StripHTML(ISNULL(ProjectCustomTabFields.custProjectInstructions, '')), 0, 200) AS Description,
                    CONVERT(date, Projects_StageChanges.custStageDate) AS StageDate,
                    PR.ChargeType,
                    CONCAT(ISNULL(SVP.LastName, ''), ', ', ISNULL(SVP.PreferredName, SVP.FirstName)) AS SeniorVP,
                    CONCAT(ISNULL(RVP.LastName, ''), ', ', ISNULL(RVP.PreferredName, RVP.FirstName)) AS RegionalVP,
                    CONCAT(ISNULL(SrDir.LastName, ''), ', ', ISNULL(SrDir.PreferredName, SrDir.FirstName)) AS SeniorDirector,
                    CONCAT(ISNULL(Supervisor.LastName, ''), ', ', ISNULL(Supervisor.PreferredName, Supervisor.FirstName)) AS Director
                FROM
                    PR
                    LEFT JOIN EM ON PR.ProjMgr = EM.Employee
                    LEFT JOIN CL ON PR.ClientID = CL.ClientID
                    LEFT JOIN Contacts ON PR.ContactID = Contacts.ContactID
                    LEFT JOIN ProjectCustomTabFields ON PR.WBS1 = ProjectCustomTabFields.WBS1 AND PR.WBS2 = ProjectCustomTabFields.WBS2
                    LEFT JOIN Projects_StageChanges ON PR.WBS1 = Projects_StageChanges.WBS1 AND PR.WBS2 = Projects_StageChanges.WBS2
                    LEFT JOIN EM AS SVP ON SVP.Employee = ProjectCustomTabFields.custSecCorpDevMgr
                    LEFT JOIN EM AS RVP ON RVP.Employee = PR.Principal
                    LEFT JOIN EM AS SrDir ON SrDir.Employee = ProjectCustomTabFields.custVP
                    LEFT JOIN EM AS Supervisor ON Supervisor.Employee = PR.Supervisor
                WHERE
                    CONVERT(date, Projects_StageChanges.custStageDate) >= @StartDate
                    AND CONVERT(date, Projects_StageChanges.custStageDate) <= @EndDate
                    AND Projects_StageChanges.custPreviousStage = 'Signed'
                    AND PR.ChargeType = 'R'
                    AND PR.Responsibility = 'Si'
                    AND PR.Name NOT LIKE 'Reimb%'
                    AND PR.WBS1 NOT LIKE '%.99'
                    AND PR.WBS2 <> '99'
                    AND (CL.CurrentStatus IS NULL OR CL.CurrentStatus <> 'Confidential')
                    AND PR.ClientConfidential <> 'Y'
                    AND EM.HomeCompany = '00'
                ORDER BY
                    EM.LastName, PR.WBS1, PR.WBS2;
                """;

            string proposalsQuery = """
                SELECT
                    PR.Org as ProfitCenter,
                    CONCAT(ISNULL(EM.LastName, ''), ', ', ISNULL(EM.FirstName, '')) AS ProjectManager,
                    CONCAT(
                        ISNULL(Contacts.LastName, ''),
                        CASE
                            WHEN ISNULL(Contacts.LastName, '') <> '' AND ISNULL(Contacts.FirstName, '') <> '' THEN ', '
                            ELSE ''
                        END,
                        ISNULL(Contacts.FirstName, '')
                    ) AS Contact,
                    CL.Name AS Client,
                    PR.WBS1 AS Project,
                    PR.LongName AS ProjectName,
                    CASE
                        WHEN ProjectCustomTabFields.custMunicipality IS NOT NULL AND ProjectCustomTabFields.custMunicipality <> '' AND ProjectCustomTabFields.custMunicipality <> '.'
                             THEN ProjectCustomTabFields.custMunicipality + ', ' + ISNULL(PR.State, '')
                        ELSE ISNULL(PR.State, '')
                    END AS Location,
                    Contract = CASE WHEN PR.Fee <= 1
                               THEN Opportunity.Revenue
                               ELSE PR.Fee
                               END,
                    Description = CASE WHEN SUBSTRING(dbo.udf_StripHTML(IsNull(ProjectCustomTabFields.custProjectInstructions, ' ')), 0, 100) = '' THEN SUBSTRING(dbo.udf_StripHTML(IsNull(Opportunity.description,' ')),0,100) ELSE SUBSTRING(dbo.udf_StripHTML(IsNull(ProjectCustomTabFields.custProjectInstructions,' ')),0,100) END,
                    PR.CreateDate AS StageDate,
                    PR.ChargeType,
                    CONCAT(ISNULL(SVP.LastName, ''), ', ', ISNULL(SVP.PreferredName, SVP.FirstName)) AS SeniorVP,
                    CONCAT(ISNULL(RVP.LastName, ''), ', ', ISNULL(RVP.PreferredName, RVP.FirstName)) AS RegionalVP,
                    CONCAT(ISNULL(SrDir.LastName, ''), ', ', ISNULL(SrDir.PreferredName, SrDir.FirstName)) AS SeniorDirector,
                    CONCAT(ISNULL(Supervisor.LastName, ''), ', ', ISNULL(Supervisor.PreferredName, Supervisor.FirstName)) AS Director
                FROM
                    PR
                    LEFT JOIN EM ON PR.ProjMgr = EM.Employee
                    LEFT JOIN CL ON PR.ClientID = CL.ClientID
                    LEFT JOIN Contacts ON PR.ContactID = Contacts.ContactID
                    LEFT JOIN ProjectCustomTabFields ON PR.WBS1 = ProjectCustomTabFields.WBS1 AND PR.WBS2 = ProjectCustomTabFields.WBS2
                    LEFT JOIN Opportunity on PR.OpportunityID = Opportunity.OpportunityID
                    LEFT JOIN EM AS SVP ON SVP.Employee = ProjectCustomTabFields.custSecCorpDevMgr
                    LEFT JOIN EM AS RVP ON RVP.Employee = PR.Principal
                    LEFT JOIN EM AS SrDir ON SrDir.Employee = ProjectCustomTabFields.custVP
                    LEFT JOIN EM AS Supervisor ON Supervisor.Employee = PR.Supervisor
                WHERE
                    CONVERT(DATE, PR.CreateDate) >= @StartDate
                    AND CONVERT(DATE, PR.CreateDate) <= @EndDate
                    AND PR.ChargeType = 'P'
                    AND PR.LongName NOT LIKE '%Confidential%'
                    AND (CL.CurrentStatus IS NULL OR CL.CurrentStatus <> 'Confidential')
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

                return Result.Success(projects.Concat(proposals).ToList());
            }
        }
    }
}
