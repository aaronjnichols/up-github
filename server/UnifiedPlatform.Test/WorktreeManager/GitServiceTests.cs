using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class GitServiceTests : WorktreeManagerTestBase
{
    #region BuildCreateWorktreeArgumentCandidates Tests

    [TestMethod]
    public void BuildCreateWorktreeArgumentCandidates_ReturnsExpectedPatterns()
    {
        var candidates = GitService.BuildCreateWorktreeArgumentCandidates(
            "C:\\worktrees\\feature",
            "feature/local",
            "origin/feature/remote");

        Assert.AreEqual(3, candidates.Count);
        StringAssert.Contains(candidates[0], "worktree add -b");
        StringAssert.Contains(candidates[0], "feature/local");
        StringAssert.Contains(candidates[0], "origin/feature/remote");
    }

    [TestMethod]
    public void BuildCreateWorktreeArgumentCandidates_EscapesQuotes()
    {
        var candidates = GitService.BuildCreateWorktreeArgumentCandidates(
            "C:\\worktrees\\feature\"path",
            "feature\"local",
            "origin/feature\"remote");

        Assert.IsTrue(candidates[0].Contains("\\\""));
    }

    [TestMethod]
    public void BuildCreateWorktreeArgumentCandidates_ContainsAllThreePatterns()
    {
        var candidates = GitService.BuildCreateWorktreeArgumentCandidates(
            "C:\\worktrees\\test",
            "local-branch",
            "remote-branch");

        // First pattern: worktree add -b <local> <path> origin/<remote>
        StringAssert.Contains(candidates[0], "worktree add -b \"local-branch\" \"C:\\worktrees\\test\" \"origin/remote-branch\"");

        // Second pattern: worktree add -b <local> <path> <remote>
        StringAssert.Contains(candidates[1], "worktree add -b \"local-branch\" \"C:\\worktrees\\test\" \"remote-branch\"");

        // Third pattern: worktree add <path> <local>
        StringAssert.Contains(candidates[2], "worktree add \"C:\\worktrees\\test\" \"local-branch\"");
    }

    #endregion

    #region Git Output Parsing Tests (via GetStatus)

    [TestMethod]
    public void BuildGitWorktreeListOutput_CreatesValidPorcelainFormat()
    {
        var output = BuildGitWorktreeListOutput(
            ("C:\\repo", "main"),
            ("C:\\worktrees\\feature", "feature/test"));

        StringAssert.Contains(output, "worktree C:\\repo");
        StringAssert.Contains(output, "branch refs/heads/main");
        StringAssert.Contains(output, "worktree C:\\worktrees\\feature");
        StringAssert.Contains(output, "branch refs/heads/feature/test");
    }

    [TestMethod]
    public void BuildGitStatusOutput_CreatesValidShortFormat()
    {
        var output = BuildGitStatusOutput(
            branch: "feature/test",
            trackingBranch: "origin/feature/test",
            ahead: 2,
            behind: 1,
            staged: 3,
            modified: 2,
            untracked: 5);

        StringAssert.Contains(output, "## feature/test...origin/feature/test [ahead 2, behind 1]");
        StringAssert.Contains(output, "A  file0");
        StringAssert.Contains(output, "A  file1");
        StringAssert.Contains(output, "A  file2");
        StringAssert.Contains(output, " M file0");
        StringAssert.Contains(output, " M file1");
        StringAssert.Contains(output, "?? file0");
        StringAssert.Contains(output, "?? file4");
    }

    [TestMethod]
    public void BuildGitStatusOutput_WithNoTrackingBranch_OmitsTrackingInfo()
    {
        var output = BuildGitStatusOutput(
            branch: "main",
            trackingBranch: null);

        StringAssert.Contains(output, "## main");
        StringAssert.DoesNotMatch(output, new System.Text.RegularExpressions.Regex(@"\.\.\."));
    }

    [TestMethod]
    public void BuildGitStatusOutput_WithZeroCounts_OmitsCountInfo()
    {
        var output = BuildGitStatusOutput(
            branch: "main",
            ahead: 0,
            behind: 0);

        StringAssert.DoesNotMatch(output, new System.Text.RegularExpressions.Regex(@"ahead|behind"));
    }

    [TestMethod]
    public void BuildRemoteBranchesOutput_CreatesBranchList()
    {
        var output = BuildRemoteBranchesOutput("main", "develop", "feature/test");

        // Use string comparison to handle line ending differences
        Assert.IsTrue(output.Contains("origin/main"));
        Assert.IsTrue(output.Contains("origin/develop"));
        Assert.IsTrue(output.Contains("origin/feature/test"));
    }

    #endregion
}
