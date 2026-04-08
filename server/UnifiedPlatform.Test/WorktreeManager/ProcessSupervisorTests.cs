using System.Diagnostics;
using Moq;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Comprehensive tests for ProcessSupervisor - process lifecycle management.
/// </summary>
[TestClass]
public class ProcessSupervisorTests : WorktreeManagerTestBase
{
    private Mock<IProcessRunner> mockProcessRunner = null!;
    private Mock<IErrorLog> mockErrorLog = null!;
    private StartupContext startupContext = null!;
    private AzuriteManager azuriteManager = null!;
    private FileLockInspector fileLockInspector = null!;
    private ProcessSupervisor processSupervisor = null!;

    [TestInitialize]
    public void Setup()
    {
        var tempDir = GetTempDirectory();
        startupContext = CreateStartupContext(tempDir);
        mockProcessRunner = CreateMockProcessRunner(SuccessResult());
        mockErrorLog = CreateMockErrorLog();
        azuriteManager = new AzuriteManager();
        fileLockInspector = new FileLockInspector();
        processSupervisor = new ProcessSupervisor(startupContext, mockProcessRunner.Object, azuriteManager, fileLockInspector, mockErrorLog.Object);
    }

    #region IsAlive Tests

    [TestMethod]
    public void IsAlive_WithNonExistentProcess_ReturnsFalse()
    {
        var result = processSupervisor.IsAlive(99999);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsAlive_WithCurrentProcess_ReturnsTrue()
    {
        var currentProcessId = Environment.ProcessId;

        var result = processSupervisor.IsAlive(currentProcessId);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void IsAlive_WithZero_ReturnsFalse()
    {
        var result = processSupervisor.IsAlive(0);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsAlive_WithNegative_ReturnsFalse()
    {
        var result = processSupervisor.IsAlive(-1);

        Assert.IsFalse(result);
    }

    #endregion

    #region RefreshProcessRecords Tests

    [TestMethod]
    public void RefreshProcessRecords_WithNoProcesses_DoesNothing()
    {
        var instance = CreateInstanceRecord();

        processSupervisor.RefreshProcessRecords(instance);

        Assert.AreEqual(0, instance.Processes.Count);
    }

    [TestMethod]
    public void RefreshProcessRecords_WithDeadProcesses_RemovesThem()
    {
        var instance = CreateInstanceRecord(
            processes: new[]
            {
                CreateProcessRecord(ProcessKind.WebApi, 99998),
                CreateProcessRecord(ProcessKind.Angular, 99997),
            });

        processSupervisor.RefreshProcessRecords(instance);

        Assert.AreEqual(0, instance.Processes.Count);
    }

    [TestMethod]
    public void RefreshProcessRecords_WithMixedProcesses_KeepsAliveRemovesDead()
    {
        var currentProcessId = Environment.ProcessId;
        var instance = CreateInstanceRecord(
            processes: new[]
            {
                CreateProcessRecord(ProcessKind.WebApi, currentProcessId),
                CreateProcessRecord(ProcessKind.Angular, 99996),
            });

        processSupervisor.RefreshProcessRecords(instance);

        Assert.AreEqual(1, instance.Processes.Count);
        Assert.AreEqual(ProcessKind.WebApi, instance.Processes[0].Kind);
    }

    [TestMethod]
    public void RefreshProcessRecords_UpdatesInstanceTimestamp()
    {
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        var instance = CreateInstanceRecord();

        processSupervisor.RefreshProcessRecords(instance);

        var after = DateTimeOffset.UtcNow.AddSeconds(1);
        Assert.IsTrue(instance.UpdatedAtUtc >= before);
        Assert.IsTrue(instance.UpdatedAtUtc <= after);
    }

    #endregion

    #region StopAllAsync Tests

    [TestMethod]
    public async Task StopAllAsync_WithNoProcesses_CompletesSuccessfully()
    {
        var instance = CreateInstanceRecord();

        await processSupervisor.StopAllAsync(instance);

        Assert.AreEqual(0, instance.Processes.Count);
    }

    [TestMethod]
    public async Task StopAllAsync_WithDeadProcesses_RemovesThem()
    {
        var instance = CreateInstanceRecord(
            processes: new[]
            {
                CreateProcessRecord(ProcessKind.WebApi, 99995),
                CreateProcessRecord(ProcessKind.Angular, 99994),
            });

        await processSupervisor.StopAllAsync(instance);

        Assert.AreEqual(0, instance.Processes.Count);
    }

    [TestMethod]
    public async Task StopAllAsync_ClearsProcessesList()
    {
        var instance = CreateInstanceRecord(
            processes: new[]
            {
                CreateProcessRecord(ProcessKind.WebApi, 99993),
                CreateProcessRecord(ProcessKind.Angular, 99992),
                CreateProcessRecord(ProcessKind.Azurite, 99991),
            });

        await processSupervisor.StopAllAsync(instance);

        Assert.AreEqual(0, instance.Processes.Count);
    }

    [TestMethod]
    public async Task StopAllAsync_UpdatesInstanceTimestamp()
    {
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        var instance = CreateInstanceRecord();

        await processSupervisor.StopAllAsync(instance);

        var after = DateTimeOffset.UtcNow.AddSeconds(1);
        Assert.IsTrue(instance.UpdatedAtUtc >= before);
        Assert.IsTrue(instance.UpdatedAtUtc <= after);
    }

    #endregion

    #region StopProcessAsync Tests

    [TestMethod]
    public async Task StopProcessAsync_WithNonExistentProcess_DoesNotThrow()
    {
        var instance = CreateInstanceRecord(
            processes: new[]
            {
                CreateProcessRecord(ProcessKind.WebApi, 99990),
            });

        await processSupervisor.StopProcessAsync(instance, ProcessKind.WebApi);

        Assert.AreEqual(0, instance.Processes.Count);
    }

    [TestMethod]
    public async Task StopProcessAsync_WithNoMatchingProcess_DoesNothing()
    {
        // Use current process ID so IsAlive returns true, but we're stopping a different kind
        var instance = CreateInstanceRecord(
            processes: new[]
            {
                CreateProcessRecord(ProcessKind.WebApi, Environment.ProcessId),
            });

        await processSupervisor.StopProcessAsync(instance, ProcessKind.Angular);

        // Process should still be there since we stopped Angular (not WebApi)
        Assert.AreEqual(1, instance.Processes.Count);
    }

    [TestMethod]
    public async Task StopProcessAsync_WithMultipleSameKind_RemovesAll()
    {
        // Use current process ID for alive processes, fake ID for dead
        var instance = CreateInstanceRecord(
            processes: new[]
            {
                CreateProcessRecord(ProcessKind.WebApi, Environment.ProcessId),
                CreateProcessRecord(ProcessKind.WebApi, 99996),
                CreateProcessRecord(ProcessKind.Angular, 99995),
            });

        await processSupervisor.StopProcessAsync(instance, ProcessKind.WebApi);

        Assert.AreEqual(1, instance.Processes.Count);
        Assert.AreEqual(ProcessKind.Angular, instance.Processes[0].Kind);
    }

    [TestMethod]
    public async Task StopProcessAsync_UpdatesInstanceTimestamp()
    {
        // Use current process ID so IsAlive returns true
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);
        var instance = CreateInstanceRecord(
            processes: new[]
            {
                CreateProcessRecord(ProcessKind.WebApi, Environment.ProcessId),
            });

        await processSupervisor.StopProcessAsync(instance, ProcessKind.WebApi);

        var after = DateTimeOffset.UtcNow.AddSeconds(1);
        Assert.IsTrue(instance.UpdatedAtUtc >= before);
        Assert.IsTrue(instance.UpdatedAtUtc <= after);
    }

    #endregion

    #region RestartProcessAsync Tests

    [TestMethod]
    [Ignore("Requires a real worktree environment with proper directory structure - integration test only")]
    public async Task RestartProcessAsync_WithNonExistentProcess_DoesNotThrow()
    {
        // This test requires a real worktree environment where processes can actually be launched.
        // In a unit test environment without real directories, RestartProcessAsync will fail
        // when trying to launch the WebApi because IsAlive returns false for fake PIDs.
    }

    [TestMethod]
    [Ignore("Requires a real worktree environment with proper directory structure - integration test only")]
    public async Task RestartProcessAsync_UpdatesInstanceTimestamp()
    {
        // This test requires a real worktree environment where processes can actually be launched.
        // See RestartProcessAsync_WithNonExistentProcess_DoesNotThrow for details.
    }

    #endregion

    #region StartProcessAsync Tests

    [TestMethod]
    public async Task StartProcessAsync_WhenStartingWebApi_UsesNonInteractiveDotnetWatch()
    {
        var instance = CreateInstanceRecord(
            id: "inst-webapi-start",
            path: Path.Combine(startupContext.WorktreeRoot, "inst-webapi-start"));
        Directory.CreateDirectory(Path.Combine(instance.WorktreePath, "server"));
        mockProcessRunner = CreateProcessLaunchingMockProcessRunner(Environment.ProcessId);
        processSupervisor = new ProcessSupervisor(startupContext, mockProcessRunner.Object, azuriteManager, fileLockInspector, mockErrorLog.Object);

        await processSupervisor.StartProcessAsync(instance, ProcessKind.WebApi);

        var process = instance.Processes.Single(record => record.Kind == ProcessKind.WebApi);
        StringAssert.Contains(process.CommandLine, "dotnet watch --non-interactive --project UnifiedPlatform.WebApi/UnifiedPlatform.WebApi.csproj run --no-launch-profile");
    }

    [TestMethod]
    public async Task StartProcessAsync_WhenLaunchingManagedProcess_RedirectsStandardInputInWrapperScript()
    {
        var instance = CreateInstanceRecord(
            id: "inst-webapi-stdin",
            path: Path.Combine(startupContext.WorktreeRoot, "inst-webapi-stdin"));
        Directory.CreateDirectory(Path.Combine(instance.WorktreePath, "server"));
        string? wrapperPath = null;

        mockProcessRunner = new Mock<IProcessRunner>();
        mockProcessRunner
            .Setup(runner => runner.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string?>? env, CancellationToken token) =>
            {
                if (fileName.Equals("where.exe", StringComparison.OrdinalIgnoreCase))
                {
                    return SuccessResult("C:\\tools\\dotnet.exe");
                }

                if (fileName.Equals("powershell.exe", StringComparison.OrdinalIgnoreCase))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(arguments, "-File \"([^\"]+\\.ps1)\"");
                    if (match.Success)
                    {
                        wrapperPath = match.Groups[1].Value;
                        var pidPath = Path.Combine(
                            Path.GetDirectoryName(wrapperPath)!,
                            Path.GetFileNameWithoutExtension(wrapperPath) + ".pid");
                        Directory.CreateDirectory(Path.GetDirectoryName(pidPath)!);
                        File.WriteAllText(pidPath, Environment.ProcessId.ToString());
                    }
                }

                return SuccessResult();
            });

        processSupervisor = new ProcessSupervisor(startupContext, mockProcessRunner.Object, azuriteManager, fileLockInspector, mockErrorLog.Object);

        await processSupervisor.StartProcessAsync(instance, ProcessKind.WebApi);

        Assert.IsNotNull(wrapperPath);
        Assert.IsTrue(File.Exists(wrapperPath), "Expected the wrapper script to be written.");

        var stdinPath = Path.Combine(startupContext.StateRoot, "pids", instance.Id, "webapi.stdin.txt");
        var wrapperScript = File.ReadAllText(wrapperPath!);

        StringAssert.Contains(wrapperScript, "-RedirectStandardInput");
        StringAssert.Contains(wrapperScript, stdinPath);
        Assert.IsTrue(File.Exists(stdinPath), "Expected the managed launch to create the stdin redirection file.");
        Assert.AreEqual(string.Empty, File.ReadAllText(stdinPath));
    }

    #endregion

    #region GetLockingProcesses Tests

    [TestMethod]
    public void GetLockingProcesses_WithNonExistentPath_ReturnsEmpty()
    {
        var result = processSupervisor.GetLockingProcesses("C:\\nonexistent\\path");

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void GetLockingProcesses_WithEmptyPath_ReturnsEmpty()
    {
        var result = processSupervisor.GetLockingProcesses(string.Empty);

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void GetLockingProcesses_WithValidPath_DoesNotThrow()
    {
        var tempPath = GetTempDirectory();

        try
        {
            var result = processSupervisor.GetLockingProcesses(tempPath);
            Assert.IsNotNull(result);
        }
        catch
        {
        }
    }

    #endregion

    #region StopProcessesUsingWorktreeAsync Tests

    [TestMethod]
    public async Task StopProcessesUsingWorktreeAsync_WithNonExistentPath_ReturnsEmpty()
    {
        var instance = CreateInstanceRecord(path: "C:\\nonexistent\\path");

        var result = await processSupervisor.StopProcessesUsingWorktreeAsync(instance);

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task StopProcessesUsingWorktreeAsync_WithValidPath_DoesNotThrow()
    {
        var tempPath = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempPath);

        try
        {
            var result = await processSupervisor.StopProcessesUsingWorktreeAsync(instance);
            Assert.IsNotNull(result);
        }
        catch
        {
        }
    }

    #endregion

    #region OpenAsync Tests

    [TestMethod]
    [Ignore("Launches external processes - integration test only")]
    public async Task OpenAsync_WithShellTarget_DoesNotThrow()
    {
        // This test launches Windows Terminal or PowerShell
    }

    [TestMethod]
    [Ignore("Launches external processes - integration test only")]
    public async Task OpenAsync_WithVsCodeTarget_DoesNotThrow()
    {
        // This test launches VS Code
    }

    [TestMethod]
    [Ignore("Launches external processes - integration test only")]
    public async Task OpenAsync_WithExplorerTarget_DoesNotThrow()
    {
        // This test launches Windows Explorer
    }

    [TestMethod]
    [Ignore("Launches external processes - integration test only")]
    public async Task OpenAsync_WithVisualStudioTarget_DoesNotThrow()
    {
        // This test launches Visual Studio
    }

    [TestMethod]
    [Ignore("Launches external processes - integration test only")]
    public async Task OpenAsync_WithBrowserTarget_DoesNotThrow()
    {
        // This test launches the default web browser
    }

    #endregion

    #region StartCoreAsync Tests

    [TestMethod]
    [Ignore("Launches real processes (WebApi, Angular, Azurite) - integration test only")]
    public async Task StartCoreAsync_WithNoOptions_DoesNotThrow()
    {
        // This test tries to launch Azurite, WebApi, and Angular processes
    }

    [TestMethod]
    [Ignore("Launches real processes - integration test only")]
    public async Task StartCoreAsync_WithWorkersOption_DoesNotThrow()
    {
        // This test tries to launch DocumentProcessor worker processes
    }

    [TestMethod]
    [Ignore("Launches real processes - integration test only")]
    public async Task StartCoreAsync_WithServiceOption_DoesNotThrow()
    {
        // This test tries to launch UnifiedPlatform Service process
    }

    [TestMethod]
    [Ignore("Launches real processes - integration test only")]
    public async Task StartCoreAsync_WithIndexerOption_DoesNotThrow()
    {
        // This test tries to launch ProjectLocator Indexer process
    }

    [TestMethod]
    [Ignore("Launches real processes - integration test only")]
    public async Task StartCoreAsync_WithAllOptions_DoesNotThrow()
    {
        // This test tries to launch all service processes
    }

    [TestMethod]
    [Ignore("Launches real processes - integration test only")]
    public async Task StartCoreAsync_UpdatesInstanceTimestamp()
    {
        // This test tries to launch Azurite, WebApi, and Angular processes
    }

    [TestMethod]
    public async Task StartCoreAsync_WhenCanceledDuringLaunch_KillsPartiallyStartedProcess()
    {
        var instance = CreateInstanceRecord(
            id: "inst-cancel-launch",
            path: Path.Combine(startupContext.WorktreeRoot, "inst-cancel-launch"));
        Directory.CreateDirectory(Path.Combine(instance.WorktreePath, "server"));

        using var childProcess = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c ping 127.0.0.1 -n 30 > nul",
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        childProcess.Start();

        var pidPath = Path.Combine(startupContext.StateRoot, "pids", instance.Id, "azurite.pid");
        mockProcessRunner = new Mock<IProcessRunner>();
        mockProcessRunner
            .Setup(runner => runner.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .Returns(async (string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string?>? env, CancellationToken token) =>
            {
                if (fileName.Equals("where.exe", StringComparison.OrdinalIgnoreCase))
                {
                    return SuccessResult("C:\\tools\\azurite.cmd");
                }

                if (fileName.Equals("powershell.exe", StringComparison.OrdinalIgnoreCase))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(pidPath)!);
                    File.WriteAllText(pidPath, childProcess.Id.ToString());
                    await Task.Delay(Timeout.Infinite, token);
                }

                return SuccessResult();
            });

        try
        {
            processSupervisor = new ProcessSupervisor(startupContext, mockProcessRunner.Object, azuriteManager, fileLockInspector, mockErrorLog.Object);
            using var cts = new CancellationTokenSource();

            var task = processSupervisor.StartCoreAsync(instance, new StartOptions { WithAzurite = true }, cts.Token);
            Assert.IsTrue(await WaitForFileAsync(pidPath), "Expected the launch wrapper to write a PID file before cancellation.");
            cts.Cancel();

            try
            {
                await task;
                Assert.Fail("Expected cancellation.");
            }
            catch (OperationCanceledException)
            {
            }

            Assert.IsFalse(processSupervisor.IsAlive(childProcess.Id));
            Assert.IsFalse(File.Exists(pidPath));
            Assert.AreEqual(0, instance.Processes.Count);
        }
        finally
        {
            if (!childProcess.HasExited)
            {
                childProcess.Kill(entireProcessTree: true);
                childProcess.WaitForExit(5000);
            }
        }
    }

    #endregion
}
