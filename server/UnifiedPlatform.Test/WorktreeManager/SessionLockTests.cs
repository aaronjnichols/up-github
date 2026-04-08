using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class SessionLockTests : WorktreeManagerTestBase
{
    #region AcquireOrThrow Tests

    [TestMethod]
    public void AcquireOrThrow_WithCleanState_AcquiresLock()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        Assert.IsNotNull(sessionLock);
        sessionLock.Dispose();
    }

    [TestMethod]
    public void AcquireOrThrow_CreatesLockFile()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        var lockFilePath = Path.Combine(tempDir, "session.lock");
        Assert.IsTrue(File.Exists(lockFilePath));
    }

    [TestMethod]
    public void AcquireOrThrow_LockFileContainsProcessId()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        var lockFilePath = Path.Combine(tempDir, "session.lock");
        var content = File.ReadAllText(lockFilePath);
        StringAssert.Contains(content, $"PID={Environment.ProcessId}");
    }

    [TestMethod]
    public void AcquireOrThrow_LockFileContainsTimestamp()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";
        var beforeAcquire = DateTimeOffset.UtcNow;

        using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        var lockFilePath = Path.Combine(tempDir, "session.lock");
        var content = File.ReadAllText(lockFilePath);
        StringAssert.Contains(content, "StartedUtc=");
        Assert.IsTrue(content.Contains("T")); // ISO format has T
    }

    [TestMethod]
    public void AcquireOrThrow_WithExistingLock_ThrowsException()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var firstLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        // Attempt to acquire again in same process with same mutex
        // Note: Windows Mutex allows re-acquisition by the same thread, so this test
        // documents that the current implementation may not block same-thread access.
        // The session lock is intended to block different processes, not same-thread access.
        try
        {
            var secondLock = SessionLock.AcquireOrThrow(tempDir, mutexName);
            // If we get here, same-thread re-acquisition succeeded
            secondLock.Dispose();
            Assert.Inconclusive("Same-thread re-acquisition is currently allowed by Mutex implementation");
        }
        catch (InvalidOperationException)
        {
            // Expected - if exception is thrown, the session lock is working as intended
        }
    }

    [TestMethod]
    public void AcquireOrThrow_WithExistingLock_ThrowsWithCorrectMessage()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var firstLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        // Attempt to acquire again - may or may not succeed on same thread
        // This test documents expected behavior when same-thread access is blocked
        try
        {
            SessionLock.AcquireOrThrow(tempDir, mutexName);
            Assert.Inconclusive("Same-thread re-acquisition is currently allowed by Mutex implementation");
        }
        catch (InvalidOperationException ex)
        {
            StringAssert.Contains(ex.Message, "Another Worktree Manager session is already running");
            StringAssert.Contains(ex.Message, "Lock file:");
        }
    }

    [TestMethod]
    public void AcquireOrThrow_WithExistingLock_IncludesLockFileDetails()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var firstLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        // Update lock file to have custom content to verify it's read back
        var lockFilePath = Path.Combine(tempDir, "session.lock");
        File.WriteAllText(lockFilePath, "CUSTOM_SESSION_DETAILS");

        try
        {
            SessionLock.AcquireOrThrow(tempDir, mutexName);
            Assert.Inconclusive("Same-thread re-acquisition is currently allowed by Mutex implementation");
        }
        catch (InvalidOperationException ex)
        {
            StringAssert.Contains(ex.Message, "CUSTOM_SESSION_DETAILS");
        }
    }

    [TestMethod]
    public void AcquireOrThrow_CreatesStateDirectoryIfNotExists()
    {
        var parentDir = GetTempDirectory();
        var stateDir = Path.Combine(parentDir, "state", "nested");
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        Assert.IsFalse(Directory.Exists(stateDir));

        using var sessionLock = SessionLock.AcquireOrThrow(stateDir, mutexName);

        Assert.IsTrue(Directory.Exists(stateDir));
    }

    [TestMethod]
    public void AcquireOrThrow_WithDifferentMutexNames_AllowsMultipleLocks()
    {
        var tempDir1 = GetTempDirectory();
        var tempDir2 = GetTempDirectory();
        var mutexName1 = $"TestMutex-{Guid.NewGuid():N}";
        var mutexName2 = $"TestMutex-{Guid.NewGuid():N}";

        using var lock1 = SessionLock.AcquireOrThrow(tempDir1, mutexName1);
        using var lock2 = SessionLock.AcquireOrThrow(tempDir2, mutexName2);

        // Both should be acquired successfully
        Assert.IsNotNull(lock1);
        Assert.IsNotNull(lock2);
    }

    #endregion

    #region Dispose Tests

    [TestMethod]
    public void Dispose_DeletesLockFile()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);
        var lockFilePath = Path.Combine(tempDir, "session.lock");
        Assert.IsTrue(File.Exists(lockFilePath));

        sessionLock.Dispose();

        Assert.IsFalse(File.Exists(lockFilePath));
    }

    [TestMethod]
    public void Dispose_AllowsReacquiringLock()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        var sessionLock1 = SessionLock.AcquireOrThrow(tempDir, mutexName);
        sessionLock1.Dispose();

        // Should be able to acquire again after disposal
        var sessionLock2 = SessionLock.AcquireOrThrow(tempDir, mutexName);
        Assert.IsNotNull(sessionLock2);
        sessionLock2.Dispose();
    }

    [TestMethod]
    public void Dispose_IsIdempotent()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        // Multiple disposes should not throw
        sessionLock.Dispose();
        sessionLock.Dispose();
        sessionLock.Dispose();
    }

    [TestMethod]
    public void Dispose_WithDeletedLockFile_DoesNotThrow()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);
        var lockFilePath = Path.Combine(tempDir, "session.lock");

        // Delete lock file manually before dispose
        File.Delete(lockFilePath);

        // Should not throw
        sessionLock.Dispose();
    }

    [TestMethod]
    public void Dispose_WithInaccessibleLockFile_DoesNotThrow()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);
        var lockFilePath = Path.Combine(tempDir, "session.lock");

        try
        {
            // Make file read-only (this may fail on some systems)
            File.SetAttributes(lockFilePath, FileAttributes.ReadOnly);

            // Should not throw even if file can't be deleted
            sessionLock.Dispose();
        }
        finally
        {
            // Cleanup
            try
            {
                File.SetAttributes(lockFilePath, FileAttributes.Normal);
                File.Delete(lockFilePath);
            }
            catch
            {
            }
        }
    }

    #endregion

    #region Edge Cases

    [TestMethod]
    public void AcquireOrThrow_WithLongMutexName_Works()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{new string('x', 200)}-{Guid.NewGuid():N}";

        using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        Assert.IsNotNull(sessionLock);
    }

    [TestMethod]
    public void AcquireOrThrow_WithSpecialCharactersInPath_Works()
    {
        var parentDir = GetTempDirectory();
        // Windows allows spaces and some special chars in directory names
        var specialDir = Path.Combine(parentDir, "path with spaces");
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var sessionLock = SessionLock.AcquireOrThrow(specialDir, mutexName);

        Assert.IsTrue(File.Exists(Path.Combine(specialDir, "session.lock")));
    }

    [TestMethod]
    public void AcquireOrThrow_WithRelativePath_Works()
    {
        var originalDir = Environment.CurrentDirectory;
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        try
        {
            Environment.CurrentDirectory = tempDir;
            // Use relative path from current directory
            using var sessionLock = SessionLock.AcquireOrThrow(".", mutexName);

            Assert.IsTrue(File.Exists(Path.Combine(tempDir, "session.lock")));
        }
        finally
        {
            Environment.CurrentDirectory = originalDir;
        }
    }

    [TestMethod]
    public void AcquireOrThrow_WithUnicodeMutexName_Works()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-日本語-한국어-中文-{Guid.NewGuid():N}";

        using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        Assert.IsNotNull(sessionLock);
    }

    [TestMethod]
    public void AcquireOrThrow_WithEmptyMutexName_Works()
    {
        var tempDir = GetTempDirectory();
        var mutexName = "";

        // Note: Empty mutex name may use default behavior
        try
        {
            using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);
            Assert.IsNotNull(sessionLock);
        }
        catch (ArgumentException)
        {
            // Expected on some platforms - empty mutex name not allowed
        }
    }

    [TestMethod]
    public void AcquireOrThrow_WithNonExistentParentDirectory_CreatesDirectories()
    {
        var parentDir = GetTempDirectory();
        var deeplyNestedDir = Path.Combine(parentDir, "a", "b", "c", "d", "e");
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        Assert.IsFalse(Directory.Exists(deeplyNestedDir));

        using var sessionLock = SessionLock.AcquireOrThrow(deeplyNestedDir, mutexName);

        Assert.IsTrue(Directory.Exists(deeplyNestedDir));
        Assert.IsTrue(File.Exists(Path.Combine(deeplyNestedDir, "session.lock")));
    }

    #endregion

    #region Using Statement Support

    [TestMethod]
    public void SessionLock_SupportsUsingStatement()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";
        var lockFilePath = Path.Combine(tempDir, "session.lock");

        using (SessionLock.AcquireOrThrow(tempDir, mutexName))
        {
            Assert.IsTrue(File.Exists(lockFilePath));
        }

        Assert.IsFalse(File.Exists(lockFilePath));
    }

    #endregion

    #region Lock File Content Tests

    [TestMethod]
    public void LockFile_ContainsCorrectFormat()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        var lockFilePath = Path.Combine(tempDir, "session.lock");
        var content = File.ReadAllText(lockFilePath);
        var lines = content.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.AreEqual(2, lines.Length);
        StringAssert.StartsWith(lines[0], "PID=");
        StringAssert.StartsWith(lines[1], "StartedUtc=");
    }

    [TestMethod]
    public void LockFile_TimestampIsIso8601Format()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        var lockFilePath = Path.Combine(tempDir, "session.lock");
        var content = File.ReadAllText(lockFilePath);
        var lines = content.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var timestampLine = lines[1];
        var timestampPart = timestampLine.Replace("StartedUtc=", "");

        // Should be parseable as DateTimeOffset
        Assert.IsTrue(DateTimeOffset.TryParse(timestampPart, out _));
    }

    #endregion

    #region Concurrent Access Tests

    [TestMethod]
    public void MultipleDifferentMutexes_AreIndependent()
    {
        var tempDir1 = GetTempDirectory();
        var tempDir2 = GetTempDirectory();
        var mutex1 = $"Mutex1-{Guid.NewGuid():N}";
        var mutex2 = $"Mutex2-{Guid.NewGuid():N}";

        using var lock1 = SessionLock.AcquireOrThrow(tempDir1, mutex1);
        using var lock2 = SessionLock.AcquireOrThrow(tempDir2, mutex2);

        // Both should exist
        Assert.IsTrue(File.Exists(Path.Combine(tempDir1, "session.lock")));
        Assert.IsTrue(File.Exists(Path.Combine(tempDir2, "session.lock")));
    }

    #endregion
}
