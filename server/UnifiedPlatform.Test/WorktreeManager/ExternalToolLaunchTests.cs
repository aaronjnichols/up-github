using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class ExternalToolLaunchTests : WorktreeManagerTestBase
{
    #region ExternalToolLaunchSpec Tests

    [TestMethod]
    public void ToProcessStartInfo_WithMinimalValues_SetsFileName()
    {
        var spec = new ExternalToolLaunchSpec("test.exe", [], null, true);

        var startInfo = spec.ToProcessStartInfo();

        Assert.AreEqual("test.exe", startInfo.FileName);
        Assert.IsTrue(startInfo.UseShellExecute);
    }

    [TestMethod]
    public void ToProcessStartInfo_WithWorkingDirectory_SetsWorkingDirectory()
    {
        var spec = new ExternalToolLaunchSpec("test.exe", [], "C:\\work", true);

        var startInfo = spec.ToProcessStartInfo();

        Assert.AreEqual("C:\\work", startInfo.WorkingDirectory);
    }

    [TestMethod]
    public void ToProcessStartInfo_WithNullWorkingDirectory_DoesNotSetWorkingDirectory()
    {
        var spec = new ExternalToolLaunchSpec("test.exe", [], null, true);

        var startInfo = spec.ToProcessStartInfo();

        Assert.IsTrue(string.IsNullOrEmpty(startInfo.WorkingDirectory));
    }

    [TestMethod]
    public void ToProcessStartInfo_WithEmptyWorkingDirectory_DoesNotSetWorkingDirectory()
    {
        var spec = new ExternalToolLaunchSpec("test.exe", [], "   ", true);

        var startInfo = spec.ToProcessStartInfo();

        Assert.IsTrue(string.IsNullOrEmpty(startInfo.WorkingDirectory));
    }

    [TestMethod]
    public void ToProcessStartInfo_WithArguments_AddsToArgumentList()
    {
        var spec = new ExternalToolLaunchSpec("test.exe", ["arg1", "arg2", "arg3"]);

        var startInfo = spec.ToProcessStartInfo();

        Assert.AreEqual(3, startInfo.ArgumentList.Count);
        Assert.AreEqual("arg1", startInfo.ArgumentList[0]);
        Assert.AreEqual("arg2", startInfo.ArgumentList[1]);
        Assert.AreEqual("arg3", startInfo.ArgumentList[2]);
    }

    [TestMethod]
    public void ToProcessStartInfo_WithEmptyArguments_CreatesEmptyArgumentList()
    {
        var spec = new ExternalToolLaunchSpec("test.exe", []);

        var startInfo = spec.ToProcessStartInfo();

        Assert.AreEqual(0, startInfo.ArgumentList.Count);
    }

    [TestMethod]
    public void ToProcessStartInfo_WithUseShellExecuteFalse_SetsUseShellExecute()
    {
        var spec = new ExternalToolLaunchSpec("test.exe", [], null, false);

        var startInfo = spec.ToProcessStartInfo();

        Assert.IsFalse(startInfo.UseShellExecute);
    }

    #endregion

    #region ExternalToolLaunchBuilder.Build Tests - Browser

    [TestMethod]
    public void Build_ForBrowser_ReturnsCorrectLaunchSpec()
    {
        var instance = CreateInstanceRecord(path: "C:\\worktrees\\test", basePort: 4400);

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.Browser, false);

        Assert.AreEqual("http://localhost:4400", spec.FileName);
        Assert.AreEqual(0, spec.Arguments.Count);
        Assert.IsNull(spec.WorkingDirectory);
        Assert.IsTrue(spec.UseShellExecute);
    }

    [TestMethod]
    public void Build_ForBrowser_WithDifferentPort_UsesCorrectPort()
    {
        var instance = CreateInstanceRecord(path: "C:\\worktrees\\test", basePort: 5000);

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.Browser, false);

        Assert.AreEqual("http://localhost:5000", spec.FileName);
    }

    #endregion

    #region ExternalToolLaunchBuilder.Build Tests - Shell

    [TestMethod]
    public void Build_ForShell_ReturnsPowerShellLaunchSpec()
    {
        var instance = CreateInstanceRecord(path: "C:\\worktrees\\test");

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.Shell, false);

        Assert.AreEqual("powershell.exe", spec.FileName);
        Assert.AreEqual(0, spec.Arguments.Count);
        Assert.AreEqual("C:\\worktrees\\test", spec.WorkingDirectory);
        Assert.IsTrue(spec.UseShellExecute);
    }

    [TestMethod]
    public void Build_ForShell_SetsWorkingDirectoryToWorktreePath()
    {
        var instance = CreateInstanceRecord(path: "C:\\custom\\path");

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.Shell, false);

        Assert.AreEqual("C:\\custom\\path", spec.WorkingDirectory);
    }

    #endregion

    #region ExternalToolLaunchBuilder.Build Tests - Explorer

    [TestMethod]
    public void Build_ForExplorer_ReturnsExplorerLaunchSpec()
    {
        var instance = CreateInstanceRecord(path: "C:\\worktrees\\test");

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.Explorer, false);

        Assert.AreEqual("explorer.exe", spec.FileName);
        Assert.AreEqual(1, spec.Arguments.Count);
        Assert.AreEqual("C:\\worktrees\\test", spec.Arguments[0]);
        Assert.IsNull(spec.WorkingDirectory);
    }

    #endregion

    #region ExternalToolLaunchBuilder.Build Tests - VsCode

    [TestMethod]
    public void Build_ForVsCode_WithWorkspaceFile_UsesWorkspacePath()
    {
        var tempDir = GetTempDirectory();
        var worktreePath = Path.Combine(tempDir, "worktree");
        Directory.CreateDirectory(worktreePath);
        var workspacePath = Path.Combine(worktreePath, "Atwell.UnifiedPlatform.code-workspace");
        File.WriteAllText(workspacePath, "{}");

        var instance = CreateInstanceRecord(path: worktreePath);

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.VsCode, false);

        Assert.AreEqual("code", spec.FileName);
        Assert.AreEqual(1, spec.Arguments.Count);
        Assert.AreEqual(workspacePath, spec.Arguments[0]);
    }

    [TestMethod]
    public void Build_ForVsCode_WithoutWorkspaceFile_UsesWorktreePath()
    {
        var tempDir = GetTempDirectory();
        var worktreePath = Path.Combine(tempDir, "worktree");
        Directory.CreateDirectory(worktreePath);

        var instance = CreateInstanceRecord(path: worktreePath);

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.VsCode, false);

        Assert.AreEqual("code", spec.FileName);
        Assert.AreEqual(1, spec.Arguments.Count);
        Assert.AreEqual(worktreePath, spec.Arguments[0]);
    }

    #endregion

    #region ExternalToolLaunchBuilder.Build Tests - VisualStudio

    [TestMethod]
    public void Build_ForVisualStudio_ReturnsDevenvLaunchSpec()
    {
        var tempDir = GetTempDirectory();
        var worktreePath = Path.Combine(tempDir, "worktree");
        var serverPath = Path.Combine(worktreePath, "server");
        Directory.CreateDirectory(serverPath);

        var instance = CreateInstanceRecord(path: worktreePath);

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.VisualStudio, false);

        Assert.AreEqual("devenv.exe", spec.FileName);
        Assert.AreEqual(1, spec.Arguments.Count);
        Assert.AreEqual(Path.Combine(worktreePath, "server", "UnifiedPlatform.sln"), spec.Arguments[0]);
    }

    #endregion

    #region ExternalToolLaunchBuilder.Build Tests - Invalid Target

    [TestMethod]
    public void Build_WithInvalidTarget_ThrowsInvalidOperationException()
    {
        var instance = CreateInstanceRecord();

        try
        {
            ExternalToolLaunchBuilder.Build(instance, (OpenTarget)999, false);
            Assert.Fail("Expected InvalidOperationException was not thrown");
        }
        catch (InvalidOperationException ex)
        {
            Assert.IsTrue(ex.Message.Contains("Unknown open target"));
        }
    }

    #endregion

    #region ExecutableLocator Tests - IsAvailable

    [TestMethod]
    public void IsAvailable_WithNull_ReturnsFalse()
    {
        var result = ExecutableLocator.IsAvailable(null!);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsAvailable_WithEmptyString_ReturnsFalse()
    {
        var result = ExecutableLocator.IsAvailable("");

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsAvailable_WithWhitespace_ReturnsFalse()
    {
        var result = ExecutableLocator.IsAvailable("   ");

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsAvailable_WithRootedPathToExistingFile_ReturnsTrue()
    {
        var tempFile = CreateTempFile("test content", ".exe");

        var result = ExecutableLocator.IsAvailable(tempFile);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsAvailable_WithRootedPathToNonExistingFile_ReturnsFalse()
    {
        var result = ExecutableLocator.IsAvailable("C:\\NonExistent\\Path\\file.exe");

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsAvailable_WithFileInPath_ReturnsTrue()
    {
        var result = ExecutableLocator.IsAvailable("cmd.exe");

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsAvailable_WithFileWithoutExtension_FindsExeInPath()
    {
        var result = ExecutableLocator.IsAvailable("cmd");

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsAvailable_WithNonExistingFileInPath_ReturnsFalse()
    {
        var result = ExecutableLocator.IsAvailable("nonexistent_tool_xyz.exe");

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsAvailable_WithNonExistingFileWithoutExtension_ReturnsFalse()
    {
        var result = ExecutableLocator.IsAvailable("nonexistent_tool_xyz");

        Assert.IsFalse(result);
    }

    #endregion

    #region Integration Tests - Process Launching

    [TestMethod]
    public void LaunchSpec_ForBrowser_CanBeConvertedToProcessStartInfo()
    {
        var instance = CreateInstanceRecord(basePort: 4500);
        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.Browser, false);

        var startInfo = spec.ToProcessStartInfo();

        Assert.IsNotNull(startInfo);
        Assert.AreEqual("http://localhost:4500", startInfo.FileName);
    }

    [TestMethod]
    public void LaunchSpec_ForVsCode_WithArguments_CreatesValidStartInfo()
    {
        var tempDir = GetTempDirectory();
        var worktreePath = Path.Combine(tempDir, "worktree");
        Directory.CreateDirectory(worktreePath);
        var instance = CreateInstanceRecord(path: worktreePath);

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.VsCode, false);
        var startInfo = spec.ToProcessStartInfo();

        Assert.AreEqual(1, startInfo.ArgumentList.Count);
        Assert.AreEqual(worktreePath, startInfo.ArgumentList[0]);
    }

    [TestMethod]
    public void LaunchSpec_ForVisualStudio_CreatesValidStartInfo()
    {
        var tempDir = GetTempDirectory();
        var worktreePath = Path.Combine(tempDir, "worktree");
        Directory.CreateDirectory(Path.Combine(worktreePath, "server"));
        var instance = CreateInstanceRecord(path: worktreePath);

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.VisualStudio, false);
        var startInfo = spec.ToProcessStartInfo();

        Assert.AreEqual("devenv.exe", startInfo.FileName);
        Assert.IsTrue(startInfo.ArgumentList[0].EndsWith("UnifiedPlatform.sln"));
    }

    [TestMethod]
    public void LaunchSpec_ForExplorer_CreatesValidStartInfo()
    {
        var instance = CreateInstanceRecord(path: "C:\\worktrees\\test-instance");

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.Explorer, false);
        var startInfo = spec.ToProcessStartInfo();

        Assert.AreEqual("explorer.exe", startInfo.FileName);
        Assert.AreEqual("C:\\worktrees\\test-instance", startInfo.ArgumentList[0]);
    }

    [TestMethod]
    public void LaunchSpec_ForShell_CreatesValidStartInfo()
    {
        var instance = CreateInstanceRecord(path: "C:\\worktrees\\test-shell");

        var spec = ExternalToolLaunchBuilder.Build(instance, OpenTarget.Shell, false);
        var startInfo = spec.ToProcessStartInfo();

        Assert.AreEqual("powershell.exe", startInfo.FileName);
        Assert.AreEqual("C:\\worktrees\\test-shell", startInfo.WorkingDirectory);
        Assert.AreEqual(0, startInfo.ArgumentList.Count);
    }

    #endregion

    #region OpenTarget Enum Tests

    [TestMethod]
    public void OpenTarget_EnumValues_AreDefined()
    {
        Assert.IsTrue(Enum.IsDefined(typeof(OpenTarget), OpenTarget.Browser));
        Assert.IsTrue(Enum.IsDefined(typeof(OpenTarget), OpenTarget.Shell));
        Assert.IsTrue(Enum.IsDefined(typeof(OpenTarget), OpenTarget.Explorer));
        Assert.IsTrue(Enum.IsDefined(typeof(OpenTarget), OpenTarget.VsCode));
        Assert.IsTrue(Enum.IsDefined(typeof(OpenTarget), OpenTarget.VisualStudio));
    }


    #endregion
}
