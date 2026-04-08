using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class WorktreeCliArgumentsTests
{
    [TestMethod]
    public void Normalize_WhenNoArguments_AndTerminalIsInteractive_AppliesTuiDefault()
    {
        var normalized = WorktreeCliArguments.Normalize([], requiresInteractiveTerminal: false);

        CollectionAssert.AreEqual(new[] { "tui" }, normalized);
    }

    [TestMethod]
    public void Normalize_WhenNoArguments_AndTerminalIsRedirected_AppliesSnapshotDefault()
    {
        var normalized = WorktreeCliArguments.Normalize([], requiresInteractiveTerminal: true);

        CollectionAssert.AreEqual(new[] { "snapshot" }, normalized);
    }

    [TestMethod]
    public void Normalize_WhenArgumentsExist_PreservesThem()
    {
        var normalized = WorktreeCliArguments.Normalize(["doctor", "--json"], requiresInteractiveTerminal: false);

        CollectionAssert.AreEqual(new[] { "doctor", "--json" }, normalized);
    }
}
