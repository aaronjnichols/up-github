using System.Text;
using System.Text.Json;
using TimeZoneConverter;
using UnifiedPlatform.Common.Models.NewProjects;

namespace UnifiedPlatform.Common.Services
{
    /// <summary>
    /// Generates subscription reports for the New Projects module.
    /// </summary>
    public class NewProjectsReportGenerator : ISubscriptionReportGenerator
    {
        public string ModuleCode => "NewProjects";
        private const string ProjectsChargeType = "R";
        private const string ProposalsChargeType = "P";

        private static readonly JsonSerializerOptions CaseInsensitiveJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly INewProjectsVisionService _newProjectsVisionService;
        private readonly IConfigurationService _configurationService;

        public NewProjectsReportGenerator(INewProjectsVisionService newProjectsVisionService, IConfigurationService configurationService)
        {
            _newProjectsVisionService = newProjectsVisionService;
            _configurationService = configurationService;
        }

        public async Task<SubscriptionReportResult> GenerateReportAsync(
            string filterConfigJson,
            int rollingWindowDays,
            string subscriberDisplayName,
            string timeZoneId,
            long generatedAtUtc)
        {
            NewProjectsFilterConfig filterConfig;
            try
            {
                filterConfig = JsonSerializer.Deserialize<NewProjectsFilterConfig>(filterConfigJson, CaseInsensitiveJsonOptions) ??
                    throw new InvalidOperationException("Unable to parse filter configuration.");
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException("Unable to parse filter configuration.", ex);
            }

            var reportLabel = GetReportLabel(filterConfig.ChargeType);
            var endDate = GetLocalReportDate(timeZoneId, generatedAtUtc).AddDays(-1);
            var startDate = endDate.AddDays(1 - Math.Max(rollingWindowDays, 1));

            var projectsResult = await _newProjectsVisionService.GetProjectSummariesForDateRangeAsync(startDate, endDate);
            if (projectsResult.IsFailure)
            {
                throw new InvalidOperationException($"Error retrieving projects: {projectsResult.Error.Description}");
            }

            var orgCodesResult = await _newProjectsVisionService.GetFlattenedOrgCodesAsync();
            if (orgCodesResult.IsFailure)
            {
                throw new InvalidOperationException($"Error retrieving org codes: {orgCodesResult.Error.Description}");
            }

            var enrichedProjects = EnrichProjectsWithOrgCodes(projectsResult.Value, orgCodesResult.Value);
            var filteredProjects = ApplyFilters(enrichedProjects, filterConfig);
            var html = GenerateHtmlReport(filteredProjects, subscriberDisplayName, startDate, endDate, reportLabel);

            return new SubscriptionReportResult
            {
                Subject = $"{reportLabel} Report - {startDate:MMM dd} to {endDate:MMM dd, yyyy}",
                HtmlBody = html,
                MatchingRecordCount = filteredProjects.Count
            };
        }

        private List<ProjectSummaryWithProfitCenter> EnrichProjectsWithOrgCodes(
            List<ProjectSummary> projects,
            List<FlattenedOrgCode> flattenedOrgCodes)
        {
            var enriched = new List<ProjectSummaryWithProfitCenter>();

            foreach (var project in projects)
            {
                var withProfitCenter = new ProjectSummaryWithProfitCenter
                {
                    ProfitCenter = project.ProfitCenter,
                    ProjectManager = project.ProjectManager,
                    Contact = project.Contact,
                    Client = project.Client,
                    Project = project.Project,
                    ProjectName = project.ProjectName,
                    Location = project.Location,
                    Contract = project.Contract,
                    Description = project.Description,
                    StageDate = project.StageDate,
                    ChargeType = project.ChargeType,
                    SeniorVP = NormalizePersonValue(project.SeniorVP),
                    RegionalVP = NormalizePersonValue(project.RegionalVP),
                    SeniorDirector = NormalizePersonValue(project.SeniorDirector),
                    Director = NormalizePersonValue(project.Director),
                    Level1 = "",
                    Level1Label = "",
                    Level1Code = "",
                    Level2 = "",
                    Level2Label = "",
                    Level2Code = "",
                    Level3 = "",
                    Level3Label = "",
                    Level3Code = "",
                    Level4 = "",
                    Level4Label = "",
                    Level4Code = "",
                    Level5 = "",
                    Level5Label = "",
                    Level5Code = ""
                };

                var orgCodeParts = project.ProfitCenter.Split('.');
                for (int i = 0; i < orgCodeParts.Length && i < 5; i++)
                {
                    var part = orgCodeParts[i];
                    var match = flattenedOrgCodes.FirstOrDefault(x => x.Code == part && x.Level == i + 1);

                    if (match != null)
                    {
                        var levelNum = i + 1;
                        var levelProp = typeof(ProjectSummaryWithProfitCenter).GetProperty($"Level{levelNum}");
                        var labelProp = typeof(ProjectSummaryWithProfitCenter).GetProperty($"Level{levelNum}Label");
                        var codeProp = typeof(ProjectSummaryWithProfitCenter).GetProperty($"Level{levelNum}Code");

                        levelProp?.SetValue(withProfitCenter, match.Name);
                        labelProp?.SetValue(withProfitCenter, match.LevelLabel);
                        codeProp?.SetValue(withProfitCenter, match.Code);
                    }
                }

                enriched.Add(withProfitCenter);
            }

            return enriched;
        }

        private static string NormalizePersonValue(string value)
        {
            return value == ", " ? "" : value;
        }

        private List<ProjectSummaryWithProfitCenter> ApplyFilters(
            List<ProjectSummaryWithProfitCenter> projects,
            NewProjectsFilterConfig config)
        {
            var filtered = projects.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(config.ChargeType))
            {
                filtered = filtered.Where(p => p.ChargeType == config.ChargeType);
            }

            if (config.ProfitCenters != null && config.ProfitCenters.Length > 0)
            {
                filtered = filtered.Where(p => config.ProfitCenters.Contains(p.ProfitCenter));
            }

            if (config.OrgLevels != null && config.OrgLevels.Count > 0)
            {
                foreach (var (level, selections) in config.OrgLevels)
                {
                    if (selections == null || selections.Length == 0)
                        continue;

                    var selectedCodes = selections.Select(s => s.Code).ToList();
                    var levelProp = typeof(ProjectSummaryWithProfitCenter).GetProperty($"Level{level}Code");

                    if (levelProp != null)
                    {
                        filtered = filtered.Where(p =>
                        {
                            var value = levelProp.GetValue(p)?.ToString() ?? "";
                            return selectedCodes.Any(c => string.Equals(value, c, StringComparison.OrdinalIgnoreCase));
                        });
                    }
                }
            }

            var filteredList = filtered.ToList();

            if (config.AgGridFilterModel != null && config.AgGridFilterModel.Count > 0)
            {
                var columnAccessors = BuildColumnAccessors();
                filteredList = AgGridFilterEvaluator.ApplyFilters(filteredList, config.AgGridFilterModel, columnAccessors);
            }

            return filteredList;
        }

        private Dictionary<string, Func<ProjectSummaryWithProfitCenter, object?>> BuildColumnAccessors()
        {
            return new Dictionary<string, Func<ProjectSummaryWithProfitCenter, object?>>
            {
                ["profitCenter"] = x => x.ProfitCenter,
                ["projectManager"] = x => x.ProjectManager,
                ["contact"] = x => x.Contact,
                ["client"] = x => x.Client,
                ["project"] = x => x.Project,
                ["projectName"] = x => x.ProjectName,
                ["location"] = x => x.Location,
                ["contract"] = x => x.Contract,
                ["description"] = x => x.Description,
                ["stageDate"] = x => x.StageDate,
                ["level1"] = x => x.Level1,
                ["level2"] = x => x.Level2,
                ["level3"] = x => x.Level3,
                ["level4"] = x => x.Level4,
                ["level5"] = x => x.Level5,
                ["seniorVP"] = x => x.SeniorVP,
                ["regionalVP"] = x => x.RegionalVP,
                ["seniorDirector"] = x => x.SeniorDirector,
                ["director"] = x => x.Director
            };
        }

        private string GenerateHtmlReport(
            List<ProjectSummaryWithProfitCenter> projects,
            string subscriberDisplayName,
            DateOnly startDate,
            DateOnly endDate,
            string reportLabel)
        {
            var totalContract = projects.Sum(p => p.Contract);
            var clientAppUrl = _configurationService.NotificationConfig.ClientAppUrl;
            var view = string.Equals(reportLabel, "New Proposals", StringComparison.OrdinalIgnoreCase)
                ? "proposals"
                : "projects";
            var projectsUrl = $"{HtmlEncode(clientAppUrl)}/new-projects?view={view}";

            var sb = new StringBuilder();

            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:v=\"urn:schemas-microsoft-com:vml\" xmlns:o=\"urn:schemas-microsoft-com:office:office\">");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset=\"utf-8\" />");
            sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width\" />");
            sb.AppendLine("<meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\" />");
            sb.AppendLine("<meta name=\"x-apple-disable-message-reformatting\" />");
            sb.AppendLine("<meta name=\"color-scheme\" content=\"light dark\" />");
            sb.AppendLine("<meta name=\"supported-color-schemes\" content=\"light dark\" />");
            sb.AppendLine($"<title>{HtmlEncode(reportLabel)} Report</title>");
            sb.AppendLine("<style type=\"text/css\">");
            sb.AppendLine("@media (prefers-color-scheme: dark) {");
            sb.AppendLine(".bg-page { background-color: #0f172a !important; }");
            sb.AppendLine(".bg-card { background-color: #111827 !important; border-color: #334155 !important; }");
            sb.AppendLine(".text-title { color: #f8fafc !important; }");
            sb.AppendLine(".text-subtle { color: #cbd5e1 !important; }");
            sb.AppendLine(".text-body { color: #e5e7eb !important; }");
            sb.AppendLine(".text-label { color: #f1f5f9 !important; }");
            sb.AppendLine(".border-soft { border-color: #334155 !important; }");
            sb.AppendLine(".accent-line { border-left-color: #38bdf8 !important; }");
            sb.AppendLine(".btn-primary { background-color: #38bdf8 !important; border-color: #38bdf8 !important; color: #0b1220 !important; }");
            sb.AppendLine("}");
            sb.AppendLine("[data-ogsc] .bg-page { background-color: #0f172a !important; }");
            sb.AppendLine("[data-ogsc] .bg-card { background-color: #111827 !important; border-color: #334155 !important; }");
            sb.AppendLine("[data-ogsc] .text-title { color: #f8fafc !important; }");
            sb.AppendLine("[data-ogsc] .text-subtle { color: #cbd5e1 !important; }");
            sb.AppendLine("[data-ogsc] .text-body { color: #e5e7eb !important; }");
            sb.AppendLine("[data-ogsc] .text-label { color: #f1f5f9 !important; }");
            sb.AppendLine("[data-ogsc] .border-soft { border-color: #334155 !important; }");
            sb.AppendLine("[data-ogsc] .accent-line { border-left-color: #38bdf8 !important; }");
            sb.AppendLine("[data-ogsc] .btn-primary { background-color: #38bdf8 !important; border-color: #38bdf8 !important; color: #0b1220 !important; }");
            sb.AppendLine("</style>");
            sb.AppendLine("<!--[if mso]>");
            sb.AppendLine("<style type=\"text/css\">");
            sb.AppendLine("table, td { border-collapse: collapse; mso-table-lspace: 0pt; mso-table-rspace: 0pt; }");
            sb.AppendLine("td { mso-line-height-rule: exactly; }");
            sb.AppendLine("</style>");
            sb.AppendLine("<xml>");
            sb.AppendLine("<o:OfficeDocumentSettings>");
            sb.AppendLine("<o:AllowPNG/>");
            sb.AppendLine("<o:PixelsPerInch>96</o:PixelsPerInch>");
            sb.AppendLine("</o:OfficeDocumentSettings>");
            sb.AppendLine("</xml>");
            sb.AppendLine("<![endif]-->");
            sb.AppendLine("</head>");
            sb.AppendLine("<body class=\"bg-page\" style=\"margin:0; padding:0; background-color:#f3f5f7;\">");
            sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"#f3f5f7\" class=\"bg-page\" style=\"background-color:#f3f5f7;\">");
            sb.AppendLine("<tr><td align=\"center\" style=\"padding:20px 10px 20px 10px;\">");
            sb.AppendLine("<!--[if mso]>");
            sb.AppendLine("<table role=\"presentation\" width=\"680\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\">");
            sb.AppendLine("<tr><td>");
            sb.AppendLine("<![endif]-->");
            sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"max-width:680px; width:100%;\">");

            sb.AppendLine("<tr><td style=\"padding:0 0 12px 0;\">");
            sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"#ffffff\" class=\"bg-card border-soft\" style=\"background-color:#ffffff; border:1px solid #d9dee5;\">");
            sb.AppendLine($"<tr><td class=\"text-title\" style=\"padding:18px 20px 6px 20px; font-family:Arial, Helvetica, sans-serif; font-size:18px; line-height:24px; font-weight:700; color:#1f2937;\">{HtmlEncode(reportLabel)} Report</td></tr>");
            sb.AppendLine($"<tr><td class=\"text-subtle\" style=\"padding:0 20px 16px 20px; font-family:Arial, Helvetica, sans-serif; font-size:13px; line-height:18px; color:#4b5563;\">{startDate:MMM dd, yyyy} to {endDate:MMM dd, yyyy}</td></tr>");
            sb.AppendLine("<tr><td style=\"padding:0 20px 18px 20px;\">");
            sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" class=\"accent-line\" style=\"border-left:4px solid #0ea5e9;\">");
            sb.AppendLine($"<tr><td class=\"text-body\" style=\"padding:6px 0 6px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827;\"><strong>Total Count:</strong> {projects.Count}</td></tr>");
            sb.AppendLine($"<tr><td class=\"text-body\" style=\"padding:0 0 6px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827;\"><strong>Total Contract Value:</strong> {totalContract:C0}</td></tr>");
            sb.AppendLine("</table>");
            sb.AppendLine("</td></tr>");
            sb.AppendLine("</table>");
            sb.AppendLine("</td></tr>");

            if (projects.Count > 0)
            {
                sb.AppendLine("<tr><td>");

                foreach (var project in projects)
                {
                    sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"#ffffff\" class=\"bg-card border-soft\" style=\"background-color:#ffffff; border:1px solid #d9dee5; margin:0 0 12px 0;\">");
                    sb.AppendLine("<tr><td style=\"padding:14px 16px;\">");
                    sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" class=\"accent-line\" style=\"border-left:4px solid #0ea5e9;\">");
                    sb.AppendLine($"<tr><td width=\"130\" class=\"text-label\" style=\"width:130px; padding:5px 10px 5px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#1f2937; font-weight:700; vertical-align:top;\">PM:</td><td class=\"text-body\" style=\"padding:5px 0 5px 0; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827; vertical-align:top;\">{HtmlEncode(project.ProjectManager)}</td></tr>");
                    sb.AppendLine($"<tr><td width=\"130\" class=\"text-label\" style=\"width:130px; padding:5px 10px 5px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#1f2937; font-weight:700; vertical-align:top;\">Contact:</td><td class=\"text-body\" style=\"padding:5px 0 5px 0; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827; vertical-align:top;\">{HtmlEncode(project.Contact)}</td></tr>");
                    sb.AppendLine($"<tr><td width=\"130\" class=\"text-label\" style=\"width:130px; padding:5px 10px 5px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#1f2937; font-weight:700; vertical-align:top;\">Client:</td><td class=\"text-body\" style=\"padding:5px 0 5px 0; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827; vertical-align:top;\">{HtmlEncode(project.Client)}</td></tr>");
                    sb.AppendLine($"<tr><td width=\"130\" class=\"text-label\" style=\"width:130px; padding:5px 10px 5px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#1f2937; font-weight:700; vertical-align:top;\">Project:</td><td class=\"text-body\" style=\"padding:5px 0 5px 0; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827; vertical-align:top;\">{HtmlEncode(project.Project)}</td></tr>");
                    sb.AppendLine($"<tr><td width=\"130\" class=\"text-label\" style=\"width:130px; padding:5px 10px 5px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#1f2937; font-weight:700; vertical-align:top;\">Project Name:</td><td class=\"text-body\" style=\"padding:5px 0 5px 0; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827; vertical-align:top;\">{HtmlEncode(project.ProjectName)}</td></tr>");
                    sb.AppendLine($"<tr><td width=\"130\" class=\"text-label\" style=\"width:130px; padding:5px 10px 5px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#1f2937; font-weight:700; vertical-align:top;\">Location:</td><td class=\"text-body\" style=\"padding:5px 0 5px 0; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827; vertical-align:top;\">{HtmlEncode(project.Location)}</td></tr>");
                    sb.AppendLine($"<tr><td width=\"130\" class=\"text-label\" style=\"width:130px; padding:5px 10px 5px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#1f2937; font-weight:700; vertical-align:top;\">Contract:</td><td class=\"text-body\" style=\"padding:5px 0 5px 0; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827; vertical-align:top;\">{project.Contract:C0}</td></tr>");
                    sb.AppendLine($"<tr><td width=\"130\" class=\"text-label\" style=\"width:130px; padding:5px 10px 5px 14px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#1f2937; font-weight:700; vertical-align:top;\">Description:</td><td class=\"text-body\" style=\"padding:5px 0 5px 0; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827; vertical-align:top;\">{HtmlEncode(project.Description)}</td></tr>");
                    sb.AppendLine("</table>");
                    sb.AppendLine("</td></tr>");
                    sb.AppendLine("</table>");
                }

                sb.AppendLine("</td></tr>");
            }
            else
            {
                sb.AppendLine("<tr><td style=\"padding:0 0 12px 0;\">");
                sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"#ffffff\" class=\"bg-card border-soft\" style=\"background-color:#ffffff; border:1px solid #d9dee5;\">");
                sb.AppendLine($"<tr><td class=\"text-body\" style=\"padding:16px 20px; font-family:Arial, Helvetica, sans-serif; font-size:14px; line-height:20px; color:#111827;\">No {HtmlEncode(GetEntityLabel(reportLabel).ToLowerInvariant())} found matching your filters.</td></tr>");
                sb.AppendLine("</table>");
                sb.AppendLine("</td></tr>");
            }

            sb.AppendLine("<tr><td style=\"padding:8px 0 12px 0;\">");
            sb.AppendLine("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"><tr><td>");
            sb.AppendLine("<!--[if mso]>");
            sb.AppendLine($"<v:roundrect href=\"{projectsUrl}\" style=\"height:40px;v-text-anchor:middle;width:140px;\" arcsize=\"8%\" strokecolor=\"#0ea5e9\" fillcolor=\"#0ea5e9\">");
            sb.AppendLine("<w:anchorlock/>");
            sb.AppendLine("<center style=\"color:#ffffff;font-family:Arial, Helvetica, sans-serif;font-size:14px;font-weight:700;\">View Online</center>");
            sb.AppendLine("</v:roundrect>");
            sb.AppendLine("<![endif]-->");
            sb.AppendLine("<!--[if !mso]><!-- -->");
            sb.AppendLine($"<a href=\"{projectsUrl}\" class=\"btn-primary\" style=\"background-color:#0ea5e9; border:1px solid #0ea5e9; border-radius:3px; color:#ffffff; display:inline-block; font-family:Arial, Helvetica, sans-serif; font-size:14px; font-weight:700; line-height:40px; text-align:center; text-decoration:none; width:140px;\">View Online</a>");
            sb.AppendLine("<!--<![endif]-->");
            sb.AppendLine("</td></tr></table>");
            sb.AppendLine("</td></tr>");

            sb.AppendLine("<tr><td style=\"padding:0;\">");
            sb.AppendLine("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" bgcolor=\"#ffffff\" class=\"bg-card border-soft\" style=\"background-color:#ffffff; border:1px solid #d9dee5;\">");
            sb.AppendLine("<tr><td class=\"text-subtle border-soft\" style=\"padding:14px 20px; font-family:Arial, Helvetica, sans-serif; font-size:12px; line-height:18px; color:#6b7280; border-top:1px solid #e5e7eb;\">This is an automated report. To change your email subscription settings, please visit the Portal.</td></tr>");
            sb.AppendLine("</table>");
            sb.AppendLine("</td></tr>");

            sb.AppendLine("</table>");
            sb.AppendLine("<!--[if mso]>");
            sb.AppendLine("</td></tr>");
            sb.AppendLine("</table>");
            sb.AppendLine("<![endif]-->");
            sb.AppendLine("</td></tr>");
            sb.AppendLine("</table>");

            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            return sb.ToString();
        }

        private static string GetReportLabel(string? chargeType)
        {
            return string.Equals(chargeType?.Trim(), ProposalsChargeType, StringComparison.OrdinalIgnoreCase)
                ? "New Proposals"
                : "New Projects";
        }

        private static string GetEntityLabel(string reportLabel)
        {
            return string.Equals(reportLabel, "New Proposals", StringComparison.OrdinalIgnoreCase)
                ? "Proposals"
                : "Projects";
        }

        private static DateOnly GetLocalReportDate(string timeZoneId, long generatedAtUtc)
        {
            try
            {
                var timeZone = TZConvert.GetTimeZoneInfo(timeZoneId);
                var utcTimestamp = DateTimeOffset.FromUnixTimeMilliseconds(generatedAtUtc);
                return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utcTimestamp, timeZone).DateTime);
            }
            catch
            {
                return DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeMilliseconds(generatedAtUtc).UtcDateTime);
            }
        }

        private static string HtmlEncode(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            return System.Net.WebUtility.HtmlEncode(text);
        }
    }
}
