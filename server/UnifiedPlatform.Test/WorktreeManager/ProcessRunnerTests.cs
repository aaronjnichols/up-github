using System.Diagnostics;
using System.Globalization;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class ProcessRunnerTests : WorktreeManagerTestBase
{
    [TestMethod]
    public async Task ReadCapturedOutputForTesting_WhenReadAlreadyCompleted_ReturnsOutput()
    {
        var result = await ProcessRunner.ReadCapturedOutputForTesting(Task.FromResult("ready"));

        Assert.AreEqual("ready", result);
    }

    [TestMethod]
    public async Task ReadCapturedOutputForTesting_WhenReadNeverCompletes_ReturnsEmptyString()
    {
        var pendingRead = new TaskCompletionSource<string>();

        var startedAtUtc = DateTime.UtcNow;
        var result = await ProcessRunner.ReadCapturedOutputForTesting(pendingRead.Task);
        var elapsed = DateTime.UtcNow - startedAtUtc;

        Assert.AreEqual(string.Empty, result);
        Assert.IsTrue(elapsed < TimeSpan.FromSeconds(5), $"Expected the drain to return promptly, but it took {elapsed}.");
    }

    [TestMethod]
    public async Task RunAsync_WhenCanceled_KillsStartedProcess()
    {
        var processRunner = new ProcessRunner();
        var workingDirectory = GetTempDirectory();
        var pidPath = Path.Combine(workingDirectory, "process-runner.pid");
        var escapedPidPath = pidPath.Replace("'", "''", StringComparison.Ordinal);
        using var cts = new CancellationTokenSource();

        var task = processRunner.RunAsync(
            "powershell.exe",
            $"-NoLogo -NoProfile -Command \"$PID | Set-Content -LiteralPath '{escapedPidPath}'; Start-Sleep -Seconds 30\"",
            workingDirectory,
            cancellationToken: cts.Token);

        Assert.IsTrue(await WaitForFileAsync(pidPath), "Expected the launched process to record its PID.");
        var processId = int.Parse(File.ReadAllText(pidPath).Trim(), CultureInfo.InvariantCulture);
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await task);
        Assert.IsTrue(await WaitForProcessExitAsync(processId), $"Expected process {processId} to exit after cancellation.");
    }

    [TestMethod]
    public async Task RunAsync_WhenCommandReadsFromStandardInput_ReturnsImmediateEof()
    {
        var processRunner = new ProcessRunner();
        var workingDirectory = GetTempDirectory();
        var startedAtUtc = DateTime.UtcNow;

        var result = await processRunner.RunAsync(
            "powershell.exe",
            "-NoLogo -NoProfile -Command \"$line = [Console]::In.ReadLine(); if ($null -eq $line) { Write-Output 'EOF' } else { Write-Output ('LINE:' + $line) }\"",
            workingDirectory);

        var elapsed = DateTime.UtcNow - startedAtUtc;
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("EOF", result.StandardOutput.Trim());
        Assert.IsTrue(elapsed < TimeSpan.FromSeconds(5), $"Expected EOF immediately, but the process took {elapsed}.");
    }

    private static async Task<bool> WaitForProcessExitAsync(int processId, int timeoutMilliseconds = 5000)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMilliseconds)
        {
            if (!IsProcessAlive(processId))
            {
                return true;
            }

            await Task.Delay(50);
        }

        return !IsProcessAlive(processId);
    }

    private static bool IsProcessAlive(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch
        {
            return false;
        }
    }
}
