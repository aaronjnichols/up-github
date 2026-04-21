using Moq;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Comprehensive tests for DoctorService - environment validation.
/// </summary>
[TestClass]
public class DoctorServiceTests : WorktreeManagerTestBase
{
    private Mock<IProcessRunner> mockProcessRunner = null!;
    private StartupContext startupContext = null!;
    private DatabaseProvisioner databaseProvisioner = null!;
    private DoctorService doctorService = null!;

    [TestInitialize]
    public void Setup()
    {
        var tempDir = GetTempDirectory();
        startupContext = CreateStartupContext(tempDir);
        Directory.CreateDirectory(startupContext.RepoRoot);
        Directory.CreateDirectory(Path.Combine(startupContext.RepoRoot, ".git"));
        Directory.CreateDirectory(Path.Combine(startupContext.RepoRoot, "client"));
        Directory.CreateDirectory(Path.Combine(startupContext.RepoRoot, "server"));
        File.WriteAllText(Path.Combine(startupContext.RepoRoot, "client", "package.json"), "{}");
        File.WriteAllText(Path.Combine(startupContext.RepoRoot, "server", "UnifiedPlatform.sln"), "");
        CreateAppSettingsFile(startupContext.RepoRoot, "Data Source=localhost;Initial Catalog=UnifiedPlatform;Integrated Security=True;TrustServerCertificate=True;");

        mockProcessRunner = CreateMockProcessRunner(SuccessResult());
        databaseProvisioner = new DatabaseProvisioner(startupContext, mockProcessRunner.Object);
        doctorService = new DoctorService(
            startupContext,
            mockProcessRunner.Object,
            databaseProvisioner,
            () => Task.FromResult(new SqlConnectivityResult(true, "localhost")));
    }

    #region RunAsync Tests

    [TestMethod]
    public async Task RunAsync_WithAllToolsAvailable_ReturnsAllSuccess()
    {
        mockProcessRunner
            .Setup(r => r.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SuccessResult("version 1.0.0"));

        var result = await doctorService.RunAsync();

        Assert.IsNotNull(result);
        Assert.IsFalse(result.HasFailures);
        Assert.IsTrue(result.Checks.Count > 0);
        Assert.IsTrue(result.Checks.All(c => c.IsSuccess));
    }

    [TestMethod]
    public async Task RunAsync_WithAllToolsFailing_ReturnsFailures()
    {
        mockProcessRunner
            .Setup(r => r.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(FailureResult(1, "command not found"));

        var result = await doctorService.RunAsync();

        Assert.IsNotNull(result);
        Assert.IsTrue(result.HasFailures);
        Assert.IsTrue(result.Checks.Count > 0);
        Assert.IsTrue(result.Checks.Any(c => !c.IsSuccess));
    }

    [TestMethod]
    public async Task RunAsync_ReturnsCorrectNumberOfChecks()
    {
        var versionChecks = DoctorService.GetVersionChecks();

        var result = await doctorService.RunAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual(versionChecks.Count + 1, result.Checks.Count);
    }

    [TestMethod]
    public async Task RunAsync_CheckNames_AreCorrect()
    {
        mockProcessRunner
            .Setup(r => r.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SuccessResult("version 1.0.0"));

        var result = await doctorService.RunAsync();

        var checkNames = result.Checks.Select(c => c.Name).ToList();
        CollectionAssert.Contains(checkNames, "git");
        CollectionAssert.Contains(checkNames, "dotnet");
        CollectionAssert.Contains(checkNames, "node");
        CollectionAssert.Contains(checkNames, "npm");
        CollectionAssert.Contains(checkNames, "az");
        CollectionAssert.Contains(checkNames, "azurite");
        CollectionAssert.Contains(checkNames, "sql");
    }

    [TestMethod]
    public async Task RunAsync_WithMixedResults_HasPartialFailures()
    {
        var callCount = 0;
        mockProcessRunner
            .Setup(r => r.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                return callCount % 2 == 0
                    ? SuccessResult("version 1.0.0")
                    : FailureResult(1, "not found");
            });

        var result = await doctorService.RunAsync();

        Assert.IsNotNull(result);
        Assert.IsTrue(result.HasFailures);
        Assert.IsTrue(result.Checks.Any(c => c.IsSuccess));
        Assert.IsTrue(result.Checks.Any(c => !c.IsSuccess));
    }

    [TestMethod]
    public async Task RunAsync_WithException_ReturnsFailureCheck()
    {
        mockProcessRunner
            .Setup(r => r.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Process failed to start"));

        var result = await doctorService.RunAsync();

        Assert.IsNotNull(result);
        Assert.IsTrue(result.HasFailures);
    }

    #endregion

    #region GetVersionChecks Tests

    [TestMethod]
    public void GetVersionChecks_ReturnsExpectedTools()
    {
        var checks = DoctorService.GetVersionChecks();

        Assert.AreEqual(6, checks.Count);
        Assert.IsTrue(checks.Any(c => c.DisplayName == "git"));
        Assert.IsTrue(checks.Any(c => c.DisplayName == "dotnet"));
        Assert.IsTrue(checks.Any(c => c.DisplayName == "node"));
        Assert.IsTrue(checks.Any(c => c.DisplayName == "npm"));
        Assert.IsTrue(checks.Any(c => c.DisplayName == "az"));
        Assert.IsTrue(checks.Any(c => c.DisplayName == "azurite"));
    }

    [TestMethod]
    public void GetVersionChecks_HasCorrectCommands()
    {
        var checks = DoctorService.GetVersionChecks();

        var gitCheck = checks.First(c => c.DisplayName == "git");
        Assert.AreEqual("git", gitCheck.Executable);
        Assert.AreEqual("--version", gitCheck.Arguments);

        var dotnetCheck = checks.First(c => c.DisplayName == "dotnet");
        Assert.AreEqual("dotnet", dotnetCheck.Executable);
        Assert.AreEqual("--version", dotnetCheck.Arguments);
    }

    [TestMethod]
    public void GetVersionChecks_HasPlatformSpecificNpm()
    {
        var checks = DoctorService.GetVersionChecks();
        var npmCheck = checks.First(c => c.DisplayName == "npm");

        Assert.IsTrue(npmCheck.Executable == "cmd.exe" || npmCheck.Executable == "npm");
    }

    #endregion

    #region DoctorResult Tests

    [TestMethod]
    public void DoctorResult_WithNoChecks_HasNoFailures()
    {
        var result = new DoctorResult(new List<DoctorCheck>());

        Assert.IsFalse(result.HasFailures);
    }

    [TestMethod]
    public void DoctorResult_WithAllPassing_HasNoFailures()
    {
        var checks = new List<DoctorCheck>
        {
            new("git", true, "git version 2.0.0"),
            new("dotnet", true, "6.0.0"),
            new("node", true, "v16.0.0"),
        };
        var result = new DoctorResult(checks);

        Assert.IsFalse(result.HasFailures);
    }

    [TestMethod]
    public void DoctorResult_WithOneFailing_HasFailures()
    {
        var checks = new List<DoctorCheck>
        {
            new("git", true, "git version 2.0.0"),
            new("dotnet", false, "not found"),
            new("node", true, "v16.0.0"),
        };
        var result = new DoctorResult(checks);

        Assert.IsTrue(result.HasFailures);
    }

    [TestMethod]
    public void DoctorResult_WithAllFailing_HasFailures()
    {
        var checks = new List<DoctorCheck>
        {
            new("git", false, "not found"),
            new("dotnet", false, "not found"),
            new("node", false, "not found"),
        };
        var result = new DoctorResult(checks);

        Assert.IsTrue(result.HasFailures);
    }

    #endregion

    #region DoctorCheck Tests

    [TestMethod]
    public void DoctorCheck_SuccessProperties_AreCorrect()
    {
        var check = new DoctorCheck("git", true, "git version 2.34.0");

        Assert.AreEqual("git", check.Name);
        Assert.IsTrue(check.IsSuccess);
        Assert.AreEqual("git version 2.34.0", check.Detail);
    }

    [TestMethod]
    public void DoctorCheck_FailureProperties_AreCorrect()
    {
        var check = new DoctorCheck("sql", false, "connection refused");

        Assert.AreEqual("sql", check.Name);
        Assert.IsFalse(check.IsSuccess);
        Assert.AreEqual("connection refused", check.Detail);
    }

    [TestMethod]
    public void DoctorCheck_WithEmptyDetail_IsValid()
    {
        var check = new DoctorCheck("test", true, "");

        Assert.AreEqual("test", check.Name);
        Assert.IsTrue(check.IsSuccess);
        Assert.AreEqual("", check.Detail);
    }

    [TestMethod]
    public void DoctorCheck_WithNullDetail_IsValid()
    {
        var check = new DoctorCheck("test", false, null!);

        Assert.AreEqual("test", check.Name);
        Assert.IsFalse(check.IsSuccess);
    }

    #endregion

    #region SqlConnectivity Tests

    [TestMethod]
    public async Task RunAsync_SqlCheck_WithMockedConnection_ReturnsResult()
    {
        var result = await doctorService.RunAsync();

        var sqlCheck = result.Checks.FirstOrDefault(c => c.Name == "sql");
        Assert.IsNotNull(sqlCheck);
    }

    [TestMethod]
    public async Task RunAsync_SqlCheck_HasCorrectName()
    {
        var result = await doctorService.RunAsync();

        var sqlCheck = result.Checks.FirstOrDefault(c => c.Name == "sql");
        Assert.IsNotNull(sqlCheck);
        Assert.AreEqual("sql", sqlCheck.Name);
    }

    #endregion

    #region ToolVersionCheck Tests

    [TestMethod]
    public void ToolVersionCheck_Properties_AreSetCorrectly()
    {
        var check = new ToolVersionCheck("git", "--version", "Git");

        Assert.AreEqual("git", check.Executable);
        Assert.AreEqual("--version", check.Arguments);
        Assert.AreEqual("Git", check.DisplayName);
    }

    [TestMethod]
    public void ToolVersionCheck_WithEmptyValues_IsValid()
    {
        var check = new ToolVersionCheck("", "", "");

        Assert.AreEqual("", check.Executable);
        Assert.AreEqual("", check.Arguments);
        Assert.AreEqual("", check.DisplayName);
    }

    #endregion
}
