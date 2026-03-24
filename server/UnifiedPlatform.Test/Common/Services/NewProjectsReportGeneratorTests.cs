using Moq;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Models.NewProjects;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test.Common.Services;

[TestClass]
public class NewProjectsReportGeneratorTests
{
    [TestMethod]
    public async Task GenerateReportAsync_UsesPreviousCompletedRollingWindow()
    {
        DateOnly? capturedStartDate = null;
        DateOnly? capturedEndDate = null;

        var newProjectsVisionServiceMock = new Mock<INewProjectsVisionService>();
        newProjectsVisionServiceMock
            .Setup(x => x.GetProjectSummariesForDateRangeAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .Callback<DateOnly, DateOnly>((startDate, endDate) =>
            {
                capturedStartDate = startDate;
                capturedEndDate = endDate;
            })
            .ReturnsAsync(Result.Success(new List<ProjectSummary>()));
        newProjectsVisionServiceMock
            .Setup(x => x.GetFlattenedOrgCodesAsync())
            .ReturnsAsync(Result.Success(new List<FlattenedOrgCode>()));

        var configurationServiceMock = new Mock<IConfigurationService>();
        configurationServiceMock
            .SetupGet(x => x.NotificationConfig)
            .Returns(new NotificationConfig
            {
                SystemSenderEmail = "portal@atwell.com",
                InAppSenderIdentifier = "system",
                ClientAppUrl = "https://portal.atwell.com",
            });

        var reportGenerator = new NewProjectsReportGenerator(
            newProjectsVisionServiceMock.Object,
            configurationServiceMock.Object);
        var generatedAtUtc = new DateTimeOffset(2026, 3, 9, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

        await reportGenerator.GenerateReportAsync(
            "{\"chargeType\":\"R\"}",
            7,
            "Test User",
            "Etc/UTC",
            generatedAtUtc);

        Assert.IsTrue(capturedStartDate.HasValue);
        Assert.IsTrue(capturedEndDate.HasValue);
        Assert.AreEqual(new DateOnly(2026, 3, 2), capturedStartDate.Value);
        Assert.AreEqual(new DateOnly(2026, 3, 8), capturedEndDate.Value);
    }

    [TestMethod]
    public async Task GenerateReportAsync_AppliesDescriptionFilter()
    {
        var newProjectsVisionServiceMock = new Mock<INewProjectsVisionService>();
        newProjectsVisionServiceMock
            .Setup(x => x.GetProjectSummariesForDateRangeAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .ReturnsAsync(Result.Success(new List<ProjectSummary>
            {
                new()
                {
                    ProfitCenter = "100",
                    ProjectManager = "Smith, Jane",
                    Contact = "Jones, John",
                    Client = "Client A",
                    Project = "P-100",
                    ProjectName = "Alpha",
                    Location = "Austin, TX",
                    Contract = 10000m,
                    Description = "Bridge replacement",
                    StageDate = new DateOnly(2026, 3, 8),
                    ChargeType = "R",
                    SeniorVP = "",
                    RegionalVP = "",
                    SeniorDirector = "",
                    Director = "",
                },
                new()
                {
                    ProfitCenter = "100",
                    ProjectManager = "Smith, Jane",
                    Contact = "Jones, John",
                    Client = "Client B",
                    Project = "P-200",
                    ProjectName = "Beta",
                    Location = "Dallas, TX",
                    Contract = 12000m,
                    Description = "Waterline",
                    StageDate = new DateOnly(2026, 3, 8),
                    ChargeType = "R",
                    SeniorVP = "",
                    RegionalVP = "",
                    SeniorDirector = "",
                    Director = "",
                },
            }));
        newProjectsVisionServiceMock
            .Setup(x => x.GetFlattenedOrgCodesAsync())
            .ReturnsAsync(Result.Success(new List<FlattenedOrgCode>()));

        var configurationServiceMock = new Mock<IConfigurationService>();
        configurationServiceMock
            .SetupGet(x => x.NotificationConfig)
            .Returns(new NotificationConfig
            {
                SystemSenderEmail = "portal@atwell.com",
                InAppSenderIdentifier = "system",
                ClientAppUrl = "https://portal.atwell.com",
            });

        var reportGenerator = new NewProjectsReportGenerator(
            newProjectsVisionServiceMock.Object,
            configurationServiceMock.Object);

        var result = await reportGenerator.GenerateReportAsync(
            """
            {
              "chargeType": "R",
              "agGridFilterModel": {
                "description": {
                  "filterType": "text",
                  "type": "contains",
                  "filter": "Bridge"
                }
              }
            }
            """,
            1,
            "Test User",
            "Etc/UTC",
            new DateTimeOffset(2026, 3, 9, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds());

        Assert.AreEqual(1, result.MatchingRecordCount);
        StringAssert.Contains(result.HtmlBody, "Bridge replacement");
        Assert.IsFalse(result.HtmlBody.Contains("Waterline", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task GenerateReportAsync_UsesProposalDeepLinkForProposalReports()
    {
        var newProjectsVisionServiceMock = new Mock<INewProjectsVisionService>();
        newProjectsVisionServiceMock
            .Setup(x => x.GetProjectSummariesForDateRangeAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .ReturnsAsync(Result.Success(new List<ProjectSummary>()));
        newProjectsVisionServiceMock
            .Setup(x => x.GetFlattenedOrgCodesAsync())
            .ReturnsAsync(Result.Success(new List<FlattenedOrgCode>()));

        var configurationServiceMock = new Mock<IConfigurationService>();
        configurationServiceMock
            .SetupGet(x => x.NotificationConfig)
            .Returns(new NotificationConfig
            {
                SystemSenderEmail = "portal@atwell.com",
                InAppSenderIdentifier = "system",
                ClientAppUrl = "https://portal.atwell.com",
            });

        var reportGenerator = new NewProjectsReportGenerator(
            newProjectsVisionServiceMock.Object,
            configurationServiceMock.Object);

        var result = await reportGenerator.GenerateReportAsync(
            "{\"chargeType\":\"P\"}",
            7,
            "Test User",
            "Etc/UTC",
            new DateTimeOffset(2026, 3, 9, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds());

        StringAssert.Contains(result.HtmlBody, "/new-projects?view=proposals");
    }

    [TestMethod]
    public async Task GenerateReportAsync_WhenProjectLookupFails_Throws()
    {
        var newProjectsVisionServiceMock = new Mock<INewProjectsVisionService>();
        newProjectsVisionServiceMock
            .Setup(x => x.GetProjectSummariesForDateRangeAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .ReturnsAsync(Result.Failure<List<ProjectSummary>>(Error.Internal("Vision unavailable")));

        var configurationServiceMock = new Mock<IConfigurationService>();
        configurationServiceMock
            .SetupGet(x => x.NotificationConfig)
            .Returns(new NotificationConfig
            {
                SystemSenderEmail = "portal@atwell.com",
                InAppSenderIdentifier = "system",
                ClientAppUrl = "https://portal.atwell.com",
            });

        var reportGenerator = new NewProjectsReportGenerator(
            newProjectsVisionServiceMock.Object,
            configurationServiceMock.Object);

        try
        {
            await reportGenerator.GenerateReportAsync(
                "{\"chargeType\":\"R\"}",
                1,
                "Test User",
                "Etc/UTC",
                new DateTimeOffset(2026, 3, 9, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds());
            Assert.Fail("Expected GenerateReportAsync to throw when the project lookup fails.");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Error retrieving projects: Vision unavailable", ex.Message);
        }
    }

    [TestMethod]
    public async Task GenerateReportAsync_UsesSameOrgLevelValuesAsGridFiltering()
    {
        var newProjectsVisionServiceMock = new Mock<INewProjectsVisionService>();
        newProjectsVisionServiceMock
            .Setup(x => x.GetProjectSummariesForDateRangeAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .ReturnsAsync(Result.Success(new List<ProjectSummary>
            {
                new()
                {
                    ProfitCenter = "100.200",
                    ProjectManager = "Smith, Jane",
                    Contact = "Jones, John",
                    Client = "Client A",
                    Project = "P-100",
                    ProjectName = "Alpha",
                    Location = "Austin, TX",
                    Contract = 10000m,
                    Description = "Bridge replacement",
                    StageDate = new DateOnly(2026, 3, 8),
                    ChargeType = "R",
                    SeniorVP = "",
                    RegionalVP = "",
                    SeniorDirector = "",
                    Director = "",
                },
            }));
        newProjectsVisionServiceMock
            .Setup(x => x.GetFlattenedOrgCodesAsync())
            .ReturnsAsync(Result.Success(new List<FlattenedOrgCode>
            {
                new()
                {
                    Code = "100",
                    ParentCode = null,
                    FullCode = "100",
                    Name = "Transportation",
                    FullName = "Operations / Transportation",
                    Level = 1,
                    LevelLabel = "Level 1",
                    Status = "A",
                },
                new()
                {
                    Code = "200",
                    ParentCode = "100",
                    FullCode = "100.200",
                    Name = "Bridges",
                    FullName = "Operations / Transportation / Bridges",
                    Level = 2,
                    LevelLabel = "Level 2",
                    Status = "A",
                },
            }));

        var configurationServiceMock = new Mock<IConfigurationService>();
        configurationServiceMock
            .SetupGet(x => x.NotificationConfig)
            .Returns(new NotificationConfig
            {
                SystemSenderEmail = "portal@atwell.com",
                InAppSenderIdentifier = "system",
                ClientAppUrl = "https://portal.atwell.com",
            });

        var reportGenerator = new NewProjectsReportGenerator(
            newProjectsVisionServiceMock.Object,
            configurationServiceMock.Object);

        var result = await reportGenerator.GenerateReportAsync(
            """
            {
              "chargeType": "R",
              "agGridFilterModel": {
                "level2": {
                  "filterType": "set",
                  "values": ["Bridges"]
                }
              }
            }
            """,
            1,
            "Test User",
            "Etc/UTC",
            new DateTimeOffset(2026, 3, 9, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds());

        Assert.AreEqual(1, result.MatchingRecordCount);
        StringAssert.Contains(result.HtmlBody, "Bridge replacement");
    }

    [TestMethod]
    public async Task GenerateReportAsync_OrgLevelCodeFilterMatchesExactCodeOnly()
    {
        var newProjectsVisionServiceMock = new Mock<INewProjectsVisionService>();
        newProjectsVisionServiceMock
            .Setup(x => x.GetProjectSummariesForDateRangeAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .ReturnsAsync(Result.Success(new List<ProjectSummary>
            {
                new()
                {
                    ProfitCenter = "100.10",
                    ProjectManager = "Smith, Jane",
                    Contact = "Jones, John",
                    Client = "Client A",
                    Project = "P-100",
                    ProjectName = "Alpha",
                    Location = "Austin, TX",
                    Contract = 10000m,
                    Description = "Exact level code match",
                    StageDate = new DateOnly(2026, 3, 8),
                    ChargeType = "R",
                    SeniorVP = "",
                    RegionalVP = "",
                    SeniorDirector = "",
                    Director = "",
                },
                new()
                {
                    ProfitCenter = "100.110",
                    ProjectManager = "Smith, Jane",
                    Contact = "Jones, John",
                    Client = "Client B",
                    Project = "P-200",
                    ProjectName = "Beta",
                    Location = "Dallas, TX",
                    Contract = 12000m,
                    Description = "Suffix-only code should not match",
                    StageDate = new DateOnly(2026, 3, 8),
                    ChargeType = "R",
                    SeniorVP = "",
                    RegionalVP = "",
                    SeniorDirector = "",
                    Director = "",
                },
            }));
        newProjectsVisionServiceMock
            .Setup(x => x.GetFlattenedOrgCodesAsync())
            .ReturnsAsync(Result.Success(new List<FlattenedOrgCode>
            {
                new()
                {
                    Code = "100",
                    ParentCode = null,
                    FullCode = "100",
                    Name = "Transportation",
                    FullName = "Operations / Transportation",
                    Level = 1,
                    LevelLabel = "Level 1",
                    Status = "A",
                },
                new()
                {
                    Code = "10",
                    ParentCode = "100",
                    FullCode = "100.10",
                    Name = "Bridges",
                    FullName = "Operations / Transportation / Bridges",
                    Level = 2,
                    LevelLabel = "Level 2",
                    Status = "A",
                },
                new()
                {
                    Code = "110",
                    ParentCode = "100",
                    FullCode = "100.110",
                    Name = "Roads",
                    FullName = "Operations / Transportation / Roads",
                    Level = 2,
                    LevelLabel = "Level 2",
                    Status = "A",
                },
            }));

        var configurationServiceMock = new Mock<IConfigurationService>();
        configurationServiceMock
            .SetupGet(x => x.NotificationConfig)
            .Returns(new NotificationConfig
            {
                SystemSenderEmail = "portal@atwell.com",
                InAppSenderIdentifier = "system",
                ClientAppUrl = "https://portal.atwell.com",
            });

        var reportGenerator = new NewProjectsReportGenerator(
            newProjectsVisionServiceMock.Object,
            configurationServiceMock.Object);

        var result = await reportGenerator.GenerateReportAsync(
            """
            {
              "chargeType": "R",
              "orgLevels": {
                "2": [
                  {
                    "code": "10",
                    "label": "Bridges"
                  }
                ]
              }
            }
            """,
            1,
            "Test User",
            "Etc/UTC",
            new DateTimeOffset(2026, 3, 9, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds());

        Assert.AreEqual(1, result.MatchingRecordCount);
        StringAssert.Contains(result.HtmlBody, "Exact level code match");
        Assert.IsFalse(result.HtmlBody.Contains("Suffix-only code should not match", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task GenerateReportAsync_NormalizesBlankLeadershipFieldsForBlankFilters()
    {
        var newProjectsVisionServiceMock = new Mock<INewProjectsVisionService>();
        newProjectsVisionServiceMock
            .Setup(x => x.GetProjectSummariesForDateRangeAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .ReturnsAsync(Result.Success(new List<ProjectSummary>
            {
                new()
                {
                    ProfitCenter = "100",
                    ProjectManager = "Smith, Jane",
                    Contact = "Jones, John",
                    Client = "Client A",
                    Project = "P-100",
                    ProjectName = "Alpha",
                    Location = "Austin, TX",
                    Contract = 10000m,
                    Description = "Bridge replacement",
                    StageDate = new DateOnly(2026, 3, 8),
                    ChargeType = "R",
                    SeniorVP = ", ",
                    RegionalVP = ", ",
                    SeniorDirector = ", ",
                    Director = ", ",
                },
            }));
        newProjectsVisionServiceMock
            .Setup(x => x.GetFlattenedOrgCodesAsync())
            .ReturnsAsync(Result.Success(new List<FlattenedOrgCode>()));

        var configurationServiceMock = new Mock<IConfigurationService>();
        configurationServiceMock
            .SetupGet(x => x.NotificationConfig)
            .Returns(new NotificationConfig
            {
                SystemSenderEmail = "portal@atwell.com",
                InAppSenderIdentifier = "system",
                ClientAppUrl = "https://portal.atwell.com",
            });

        var reportGenerator = new NewProjectsReportGenerator(
            newProjectsVisionServiceMock.Object,
            configurationServiceMock.Object);

        var result = await reportGenerator.GenerateReportAsync(
            """
            {
              "chargeType": "R",
              "agGridFilterModel": {
                "seniorVP": {
                  "filterType": "text",
                  "type": "blank"
                }
              }
            }
            """,
            1,
            "Test User",
            "Etc/UTC",
            new DateTimeOffset(2026, 3, 9, 12, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds());

        Assert.AreEqual(1, result.MatchingRecordCount);
        StringAssert.Contains(result.HtmlBody, "Bridge replacement");
    }
}
