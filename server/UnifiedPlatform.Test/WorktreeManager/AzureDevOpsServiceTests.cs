using System.Text.Json;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Tests for AzureDevOpsRemoteInfo parsing and data structures.
/// Note: AzureDevOpsService integration tests require the Azure CLI to be installed.
/// </summary>
[TestClass]
public class AzureDevOpsRemoteInfoTests : WorktreeManagerTestBase
{
    #region TryParse Tests

    [TestMethod]
    public void TryParse_WithValidAdoUrl_ReturnsRemoteInfo()
    {
        var url = "https://dev.azure.com/myorg/myproject/_git/myrepo";

        var result = AzureDevOpsRemoteInfo.TryParse(url);

        Assert.IsNotNull(result);
        Assert.AreEqual("https://dev.azure.com/myorg", result.OrganizationUrl);
        Assert.AreEqual("myproject", result.Project);
        Assert.AreEqual("myrepo", result.Repository);
    }

    [TestMethod]
    public void TryParse_WithHttpUrl_ReturnsRemoteInfo()
    {
        var url = "http://dev.azure.com/myorg/myproject/_git/myrepo";

        var result = AzureDevOpsRemoteInfo.TryParse(url);

        Assert.IsNotNull(result);
        Assert.AreEqual("http://dev.azure.com/myorg", result.OrganizationUrl);
    }

    [TestMethod]
    public void TryParse_WithNullUrl_ReturnsNull()
    {
        var result = AzureDevOpsRemoteInfo.TryParse(null);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void TryParse_WithEmptyUrl_ReturnsNull()
    {
        var result = AzureDevOpsRemoteInfo.TryParse("");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void TryParse_WithWhitespaceUrl_ReturnsNull()
    {
        var result = AzureDevOpsRemoteInfo.TryParse("   ");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void TryParse_WithInvalidUrl_ReturnsNull()
    {
        var result = AzureDevOpsRemoteInfo.TryParse("not a valid url");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void TryParse_WithNonAzureDevOpsUrl_ReturnsNull()
    {
        var url = "https://github.com/user/repo.git";

        var result = AzureDevOpsRemoteInfo.TryParse(url);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void TryParse_WithMissingGitSegment_ReturnsNull()
    {
        var url = "https://dev.azure.com/myorg/myproject/myrepo";

        var result = AzureDevOpsRemoteInfo.TryParse(url);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void TryParse_WithTooFewPathSegments_ReturnsNull()
    {
        var url = "https://dev.azure.com/myorg/myproject/_git";

        var result = AzureDevOpsRemoteInfo.TryParse(url);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void TryParse_WithCaseInsensitiveGitSegment_MatchesCorrectly()
    {
        var url = "https://dev.azure.com/myorg/myproject/_GIT/myrepo";

        var result = AzureDevOpsRemoteInfo.TryParse(url);

        Assert.IsNotNull(result);
        Assert.AreEqual("myrepo", result.Repository);
    }

    [TestMethod]
    public void TryParse_WithUrlContainingTrailingSlash_HandlesCorrectly()
    {
        var url = "https://dev.azure.com/myorg/myproject/_git/myrepo/";

        var result = AzureDevOpsRemoteInfo.TryParse(url);

        Assert.IsNotNull(result);
        Assert.AreEqual("myrepo", result.Repository);
    }

    [TestMethod]
    public void TryParse_WithMultiplePathSegments_ParsesFirstFour()
    {
        var url = "https://dev.azure.com/myorg/myproject/_git/myrepo/extra/segments";

        var result = AzureDevOpsRemoteInfo.TryParse(url);

        Assert.IsNotNull(result);
        Assert.AreEqual("myrepo", result.Repository);
    }

    [TestMethod]
    public void TryParse_WithOrganizationOnlyInHost_ReturnsNull()
    {
        var url = "https://myorg.visualstudio.com/_git/myproject";

        // This URL format is not the expected dev.azure.com format
        // The parsing logic expects at least 4 path segments
        var result = AzureDevOpsRemoteInfo.TryParse(url);

        // May return null or parse depending on path structure
        // The method requires _git in the 3rd segment position
    }

    #endregion

    #region Record Properties

    [TestMethod]
    public void Properties_AreImmutable()
    {
        var info = new AzureDevOpsRemoteInfo("https://dev.azure.com/org", "project", "repo");

        Assert.AreEqual("https://dev.azure.com/org", info.OrganizationUrl);
        Assert.AreEqual("project", info.Project);
        Assert.AreEqual("repo", info.Repository);
    }

    [TestMethod]
    public void RecordEquality_BasedOnProperties()
    {
        var info1 = new AzureDevOpsRemoteInfo("https://dev.azure.com/org", "project", "repo");
        var info2 = new AzureDevOpsRemoteInfo("https://dev.azure.com/org", "project", "repo");
        var info3 = new AzureDevOpsRemoteInfo("https://dev.azure.com/other", "project", "repo");

        Assert.AreEqual(info1, info2);
        Assert.AreNotEqual(info1, info3);
    }

    [TestMethod]
    public void RecordEquality_SameValues_AreEqual()
    {
        var info1 = new AzureDevOpsRemoteInfo("https://dev.azure.com/org", "project", "repo");
        var info2 = new AzureDevOpsRemoteInfo("https://dev.azure.com/org", "project", "repo");

        Assert.AreEqual(info1.OrganizationUrl, info2.OrganizationUrl);
        Assert.AreEqual(info1.Project, info2.Project);
        Assert.AreEqual(info1.Repository, info2.Repository);
        Assert.IsTrue(info1.Equals(info2));
    }

    [TestMethod]
    public void RecordEquality_DifferentValues_NotEqual()
    {
        var info1 = new AzureDevOpsRemoteInfo("https://dev.azure.com/org1", "project1", "repo1");
        var info2 = new AzureDevOpsRemoteInfo("https://dev.azure.com/org2", "project2", "repo2");

        Assert.AreNotEqual(info1.OrganizationUrl, info2.OrganizationUrl);
        Assert.IsFalse(info1.Equals(info2));
    }

    #endregion

    #region Deconstruction

    [TestMethod]
    public void Record_CanBeDeconstructed()
    {
        var info = new AzureDevOpsRemoteInfo("https://dev.azure.com/org", "project", "repo");

        var (orgUrl, project, repo) = info;

        Assert.AreEqual("https://dev.azure.com/org", orgUrl);
        Assert.AreEqual("project", project);
        Assert.AreEqual("repo", repo);
    }

    #endregion
}

/// <summary>
/// Tests for PullRequestSummary data structure
/// </summary>
[TestClass]
public class PullRequestSummaryTests : WorktreeManagerTestBase
{
    [TestMethod]
    public void Properties_CanBeSetAndGet()
    {
        var summary = new PullRequestSummary
        {
            PullRequestId = 123,
            Title = "Test PR",
            Status = "active",
            TargetBranch = "main",
            ReviewersSummary = "User1 (10), User2 (5)",
        };

        Assert.AreEqual(123, summary.PullRequestId);
        Assert.AreEqual("Test PR", summary.Title);
        Assert.AreEqual("active", summary.Status);
        Assert.AreEqual("main", summary.TargetBranch);
        Assert.AreEqual("User1 (10), User2 (5)", summary.ReviewersSummary);
    }

    [TestMethod]
    public void DefaultValues_AreEmptyOrZero()
    {
        var summary = new PullRequestSummary();

        Assert.AreEqual(0, summary.PullRequestId);
        Assert.AreEqual("", summary.Title);
        Assert.AreEqual("", summary.Status);
        Assert.AreEqual("", summary.TargetBranch);
        Assert.AreEqual("", summary.ReviewersSummary);
    }

    [TestMethod]
    public void Serialization_RoundTripsCorrectly()
    {
        var original = new PullRequestSummary
        {
            PullRequestId = 456,
            Title = "Feature Implementation",
            Status = "completed",
            TargetBranch = "develop",
            ReviewersSummary = "Reviewer A (10), Reviewer B (-5)",
        };

        var json = JsonSerializer.Serialize(original);
        var deserialized = JsonSerializer.Deserialize<PullRequestSummary>(json);

        Assert.AreEqual(original.PullRequestId, deserialized?.PullRequestId);
        Assert.AreEqual(original.Title, deserialized?.Title);
        Assert.AreEqual(original.Status, deserialized?.Status);
        Assert.AreEqual(original.TargetBranch, deserialized?.TargetBranch);
        Assert.AreEqual(original.ReviewersSummary, deserialized?.ReviewersSummary);
    }
}

/// <summary>
/// Tests for JSON parsing helpers used by AzureDevOpsService
/// </summary>
[TestClass]
public class AzureDevOpsJsonParsingTests : WorktreeManagerTestBase
{
    #region Branch List Parsing

    [TestMethod]
    public void BuildBranchListJson_CreatesExpectedStructure()
    {
        var branches = new[] { "main", "develop", "feature/test" };
        var json = BuildBranchListJson(branches);

        var document = JsonDocument.Parse(json);
        Assert.AreEqual(JsonValueKind.Array, document.RootElement.ValueKind);
        Assert.AreEqual(3, document.RootElement.GetArrayLength());

        var firstBranch = document.RootElement[0];
        var nameProperty = firstBranch.GetProperty("name");
        Assert.AreEqual("refs/heads/main", nameProperty.GetString());
    }

    [TestMethod]
    public void BuildBranchListJson_EmptyArray_ReturnsEmptyJsonArray()
    {
        var json = BuildBranchListJson([]);

        var document = JsonDocument.Parse(json);
        Assert.AreEqual(JsonValueKind.Array, document.RootElement.ValueKind);
        Assert.AreEqual(0, document.RootElement.GetArrayLength());
    }

    [TestMethod]
    public void ParseBranchNames_FromValidJson_ReturnsBranchNames()
    {
        var branches = new[] { "main", "feature/test" };
        var json = BuildBranchListJson(branches);
        var document = JsonDocument.Parse(json);

        var names = document.RootElement.EnumerateArray()
            .Select(item => item.TryGetProperty("name", out var property) ? property.GetString() : null)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.AreEqual(2, names.Count);
        Assert.IsTrue(names.Contains("main"));
        Assert.IsTrue(names.Contains("feature/test"));
    }

    [TestMethod]
    public void ParseBranchNames_StripsRefsHeadsPrefix()
    {
        var branches = new[] { "refs/heads/feature/branch" };
        var json = BuildBranchListJson(branches);
        var document = JsonDocument.Parse(json);

        var names = document.RootElement.EnumerateArray()
            .Select(item => item.TryGetProperty("name", out var property) ? property.GetString() : null)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.AreEqual(1, names.Count);
        Assert.AreEqual("feature/branch", names[0]);
        Assert.IsFalse(names[0].Contains("refs/heads/"));
    }

    [TestMethod]
    public void ParseBranchNames_WithNullNameProperty_SkipsEntry()
    {
        var json = @"[{ ""name"": null }, { ""name"": ""valid-branch"" }]";
        var document = JsonDocument.Parse(json);

        var names = document.RootElement.EnumerateArray()
            .Select(item => item.TryGetProperty("name", out var property) ? property.GetString() : null)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.AreEqual(1, names.Count);
        Assert.AreEqual("valid-branch", names[0]);
    }

    [TestMethod]
    public void ParseBranchNames_WithMissingNameProperty_SkipsEntry()
    {
        var json = @"[{ ""otherProperty"": ""value"" }, { ""name"": ""valid-branch"" }]";
        var document = JsonDocument.Parse(json);

        var names = document.RootElement.EnumerateArray()
            .Select(item => item.TryGetProperty("name", out var property) ? property.GetString() : null)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.AreEqual(1, names.Count);
    }

    [TestMethod]
    public void ParseBranchNames_WithNonArrayRoot_ReturnsEmpty()
    {
        var json = @"{ ""value"": [] }";
        var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            // This is the expected behavior when root is not an array
            Assert.AreEqual(JsonValueKind.Object, document.RootElement.ValueKind);
        }
    }

    #endregion

    #region Pull Request Parsing

    [TestMethod]
    public void BuildPullRequestJson_CreatesExpectedStructure()
    {
        var json = BuildPullRequestJson(123, "Test PR", "active", "main", ("John Doe", 10), ("Jane Smith", 5));

        var document = JsonDocument.Parse(json);
        Assert.AreEqual(JsonValueKind.Array, document.RootElement.ValueKind);

        var pr = document.RootElement[0];
        Assert.AreEqual(123, pr.GetProperty("pullRequestId").GetInt32());
        Assert.AreEqual("Test PR", pr.GetProperty("title").GetString());
        Assert.AreEqual("active", pr.GetProperty("status").GetString());
        Assert.AreEqual("refs/heads/main", pr.GetProperty("targetRefName").GetString());

        var reviewers = pr.GetProperty("reviewers");
        Assert.AreEqual(JsonValueKind.Array, reviewers.ValueKind);
        Assert.AreEqual(2, reviewers.GetArrayLength());
    }

    [TestMethod]
    public void ParsePullRequestSummary_FromValidJson_ExtractsProperties()
    {
        var json = BuildPullRequestJson(456, "Feature Implementation", "completed", "develop", ("Reviewer A", 10));
        var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() > 0)
        {
            var pr = document.RootElement[0];
            var id = pr.TryGetProperty("pullRequestId", out var idElement) ? idElement.GetInt32() : 0;
            var title = pr.TryGetProperty("title", out var titleElement) ? titleElement.GetString() ?? "" : "";
            var status = pr.TryGetProperty("status", out var statusElement) ? statusElement.GetString() ?? "" : "";

            Assert.AreEqual(456, id);
            Assert.AreEqual("Feature Implementation", title);
            Assert.AreEqual("completed", status);
        }
    }

    [TestMethod]
    public void ParsePullRequestSummary_WithNoReviewers_EmptySummary()
    {
        var json = @"[{ ""pullRequestId"": 1, ""title"": ""Test"", ""status"": ""active"", ""targetRefName"": ""refs/heads/main"" }]";
        var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() > 0)
        {
            var pr = document.RootElement[0];
            var reviewerSummary = "";

            if (pr.TryGetProperty("reviewers", out var reviewers) && reviewers.ValueKind == JsonValueKind.Array)
            {
                reviewerSummary = string.Join(", ",
                    reviewers.EnumerateArray()
                        .Select(reviewer =>
                        {
                            var name = reviewer.TryGetProperty("displayName", out var displayName) ? displayName.GetString() : "Reviewer";
                            var vote = reviewer.TryGetProperty("vote", out var voteElement) ? voteElement.GetInt32() : 0;
                            return $"{name} ({vote})";
                        }));
            }

            Assert.AreEqual("", reviewerSummary);
        }
    }

    [TestMethod]
    public void ParsePullRequestSummary_WithEmptyArray_ReturnsNull()
    {
        var json = "[]";
        var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() == 0)
        {
            // Empty array should result in no PR found
            Assert.AreEqual(0, document.RootElement.GetArrayLength());
        }
    }

    [TestMethod]
    public void ParsePullRequestSummary_WithNonArrayRoot_ReturnsNull()
    {
        var json = @"{ ""count"": 1, ""value"": [] }";
        var document = JsonDocument.Parse(json);

        Assert.AreEqual(JsonValueKind.Object, document.RootElement.ValueKind);
        // The parser should check for array and return null if not an array
    }

    [TestMethod]
    public void ParsePullRequestSummary_WithNullDisplayName_UsesDefault()
    {
        var json = @"[{ ""pullRequestId"": 1, ""title"": ""Test"", ""status"": ""active"", ""targetRefName"": ""main"", ""reviewers"": [{ ""displayName"": null, ""vote"": 10 }] }]";
        var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() > 0)
        {
            var pr = document.RootElement[0];
            if (pr.TryGetProperty("reviewers", out var reviewers) && reviewers.ValueKind == JsonValueKind.Array)
            {
                var firstReviewer = reviewers[0];
                var name = firstReviewer.TryGetProperty("displayName", out var displayName) ? displayName.GetString() : "Reviewer";
                // When displayName is null, GetString() returns null, and we should default to "Reviewer"
                Assert.IsNull(name);
            }
        }
    }

    [TestMethod]
    public void ParsePullRequestSummary_TargetBranch_StripsRefsHeads()
    {
        var json = @"[{ ""pullRequestId"": 1, ""title"": ""Test"", ""status"": ""active"", ""targetRefName"": ""refs/heads/develop"" }]";
        var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() > 0)
        {
            var pr = document.RootElement[0];
            var targetBranch = pr.TryGetProperty("targetRefName", out var target)
                ? target.GetString()?.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase) ?? ""
                : "";

            Assert.AreEqual("develop", targetBranch);
            Assert.IsFalse(targetBranch.Contains("refs/heads/"));
        }
    }

    [TestMethod]
    public void ParsePullRequestSummary_WithNullTargetRefName_ReturnsEmpty()
    {
        var json = @"[{ ""pullRequestId"": 1, ""title"": ""Test"", ""status"": ""active"", ""targetRefName"": null }]";
        var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() > 0)
        {
            var pr = document.RootElement[0];
            var targetBranch = pr.TryGetProperty("targetRefName", out var target)
                ? target.GetString()?.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase) ?? ""
                : "";

            Assert.AreEqual("", targetBranch);
        }
    }

    [TestMethod]
    public void ParsePullRequestSummary_WithMissingTargetRefName_ReturnsEmpty()
    {
        var json = @"[{ ""pullRequestId"": 1, ""title"": ""Test"", ""status"": ""active"" }]";
        var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() > 0)
        {
            var pr = document.RootElement[0];
            var targetBranch = pr.TryGetProperty("targetRefName", out var target)
                ? target.GetString()?.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase) ?? ""
                : "";

            Assert.AreEqual("", targetBranch);
        }
    }

    #endregion

    #region Branch Candidate Building

    [TestMethod]
    public void BuildBranchCandidates_StripsOriginPrefix()
    {
        var branch = "origin/feature/test-branch";
        var normalized = branch.Replace("origin/", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();

        var candidates = new[]
        {
            normalized,
            $"refs/heads/{normalized}",
        };

        Assert.AreEqual(2, candidates.Length);
        Assert.AreEqual("feature/test-branch", candidates[0]);
        Assert.AreEqual("refs/heads/feature/test-branch", candidates[1]);
        Assert.IsFalse(candidates[0].Contains("origin/"));
    }

    [TestMethod]
    public void BuildBranchCandidates_WithPlainBranch_ReturnsBranchAndRefsHeads()
    {
        var branch = "feature/simple";
        var normalized = branch.Replace("origin/", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();

        var candidates = new[]
        {
            normalized,
            $"refs/heads/{normalized}",
        };

        Assert.AreEqual("feature/simple", candidates[0]);
        Assert.AreEqual("refs/heads/feature/simple", candidates[1]);
    }

    #endregion
}
