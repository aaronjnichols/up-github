using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class ErrorLogTests : WorktreeManagerTestBase
{
    private InMemoryErrorLog _errorLog = null!;

    [TestInitialize]
    public void Setup()
    {
        _errorLog = new InMemoryErrorLog(GetTempDirectory());
    }

    [TestCleanup]
    public void Cleanup()
    {
        _errorLog.Dispose();
    }

    #region Constructor Tests

    [TestMethod]
    public void StateRootPath_ReturnsProvidedTempPath()
    {
        var tempDir = GetTempDirectory();
        var errorLog = new InMemoryErrorLog(tempDir);

        var stateRoot = errorLog.StateRootPath;

        Assert.AreEqual(tempDir, stateRoot);
    }

    [TestMethod]
    public void StateRootPath_WithNullPath_GeneratesUniqueTestPath()
    {
        var errorLog = new InMemoryErrorLog();

        var stateRoot = errorLog.StateRootPath;

        StringAssert.Contains(stateRoot, "errorlog-test");
    }

    [TestMethod]
    public void LogPath_EndsWithErrorLog()
    {
        var logPath = _errorLog.LogPath;

        Assert.IsTrue(logPath.EndsWith("error.log"));
    }

    [TestMethod]
    public void LogPath_IsWithinStateRootPath()
    {
        var logPath = _errorLog.LogPath;
        var stateRoot = _errorLog.StateRootPath;

        Assert.IsTrue(logPath.StartsWith(stateRoot));
    }

    #endregion

    #region Write Method Tests

    [TestMethod]
    public void Write_AddsEntryToEntries()
    {
        var testException = new Exception("Test exception");

        _errorLog.Write("Test context", testException, "/test/path");

        Assert.AreEqual(1, _errorLog.Entries.Count);
        Assert.AreEqual("Test context", _errorLog.Entries[0].Context);
    }

    [TestMethod]
    public void Write_WithNullWorkingDirectory_ShowsUnknown()
    {
        var testException = new Exception("Test exception");

        _errorLog.Write("NullWorkingDirTest", testException, null);

        Assert.AreEqual("(unknown)", _errorLog.Entries[0].WorkingDirectory);
    }

    [TestMethod]
    public void Write_StoresExceptionDetails()
    {
        var testException = new InvalidOperationException("Test operation failed");

        _errorLog.Write("TestContext", testException, "/test/path");

        Assert.AreEqual("Test operation failed", _errorLog.Entries[0].Exception.Message);
    }

    [TestMethod]
    public void Write_DoesNotThrowOnMultipleCalls()
    {
        var testException = new Exception("Test exception");

        _errorLog.Write("First", testException, "/path1");
        _errorLog.Write("Second", testException, "/path2");
        _errorLog.Write("Third", testException, "/path3");

        Assert.AreEqual(3, _errorLog.Entries.Count);
    }

    #endregion

    #region Clear Method Tests

    [TestMethod]
    public void Clear_RemovesAllEntries()
    {
        var testException = new Exception("Test exception");
        _errorLog.Write("Test", testException, "/path");

        _errorLog.Clear();

        Assert.AreEqual(0, _errorLog.Entries.Count);
    }

    #endregion

    #region RegisterGlobalHandlers Tests

    [TestMethod]
    public void RegisterGlobalHandlers_DoesNotThrow()
    {
        var tempDir = GetTempDirectory();

        try
        {
            _errorLog.RegisterGlobalHandlers(tempDir);
        }
        catch
        {
            Assert.Fail("RegisterGlobalHandlers should not throw");
        }
    }

    [TestMethod]
    public void RegisterGlobalHandlers_WithNullWorkingDirectory_DoesNotThrow()
    {
        try
        {
            _errorLog.RegisterGlobalHandlers(null);
        }
        catch
        {
            Assert.Fail("RegisterGlobalHandlers should not throw with null");
        }
    }

    #endregion

    #region Interface Tests

    [TestMethod]
    public void InMemoryErrorLog_ImplementsIErrorLog()
    {
        IErrorLog interfaceRef = _errorLog;

        Assert.IsNotNull(interfaceRef);
    }

    [TestMethod]
    public void InMemoryErrorLog_IsAccessibleFromTestAssembly()
    {
        var stateRoot = _errorLog.StateRootPath;
        var logPath = _errorLog.LogPath;

        Assert.IsFalse(string.IsNullOrEmpty(stateRoot));
        Assert.IsFalse(string.IsNullOrEmpty(logPath));
    }

    #endregion
}
