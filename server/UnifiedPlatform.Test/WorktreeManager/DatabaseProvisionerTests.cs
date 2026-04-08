using System.Text.Json;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Tests for DatabaseProvisioner class.
/// Tests focus on connection string building and SQL connectivity validation.
/// </summary>
[TestClass]
public class DatabaseProvisionerTests : WorktreeManagerTestBase
{
    #region SqlConnectivityResult Tests

    [TestMethod]
    public void SqlConnectivityResult_ConstructedWithSuccess_HasCorrectProperties()
    {
        var result = new SqlConnectivityResult(true, "localhost");

        Assert.IsTrue(result.IsAvailable);
        Assert.AreEqual("localhost", result.DataSource);
        Assert.IsNull(result.Error);
    }

    [TestMethod]
    public void SqlConnectivityResult_ConstructedWithFailure_HasCorrectProperties()
    {
        var error = "Connection failed";
        var result = new SqlConnectivityResult(false, "localhost", error);

        Assert.IsFalse(result.IsAvailable);
        Assert.AreEqual("localhost", result.DataSource);
        Assert.AreEqual(error, result.Error);
    }

    [TestMethod]
    public void SqlConnectivityResult_WithNullError_SuccessCase()
    {
        var result = new SqlConnectivityResult(true, "testserver", null);
        Assert.IsNull(result.Error);
        Assert.IsTrue(result.IsAvailable);
    }

    [TestMethod]
    public void SqlConnectivityResult_Equality_BasedOnProperties()
    {
        var result1 = new SqlConnectivityResult(true, "localhost", null);
        var result2 = new SqlConnectivityResult(true, "localhost", null);
        var result3 = new SqlConnectivityResult(false, "localhost", "error");

        Assert.AreEqual(result1.IsAvailable, result2.IsAvailable);
        Assert.AreEqual(result1.DataSource, result2.DataSource);
        Assert.AreNotEqual(result1.IsAvailable, result3.IsAvailable);
    }

    #endregion

    #region WorktreeConnectionStrings Tests

    [TestMethod]
    public void ReadBaseConnectionString_WithValidAppSettings_ReturnsConnectionString()
    {
        var tempDir = GetTempDirectory();
        var serverRoot = Path.Combine(tempDir, "server");
        var expectedConnectionString = "Data Source=testserver;Initial Catalog=TestDB;Integrated Security=True;";
        CreateAppSettingsFile(serverRoot, expectedConnectionString);

        var result = WorktreeConnectionStrings.ReadBaseConnectionString(tempDir);

        Assert.AreEqual(expectedConnectionString, result);
    }

    [TestMethod]
    public void ReadBaseConnectionString_WithMissingAppSettings_ReturnsDefaultConnectionString()
    {
        var tempDir = GetTempDirectory();

        var result = WorktreeConnectionStrings.ReadBaseConnectionString(tempDir);

        StringAssert.Contains(result, "Data Source=localhost");
        StringAssert.Contains(result, "Initial Catalog=UnifiedPlatform");
    }

    [TestMethod]
    public void ReadBaseConnectionString_WithFallback_UsesFallbackWhenPrimaryNotFound()
    {
        var primaryDir = GetTempDirectory();
        var fallbackDir = GetTempDirectory();
        var expectedConnectionString = "Data Source=fallbackserver;Initial Catalog=FallbackDB;Integrated Security=True;";
        CreateAppSettingsFile(Path.Combine(fallbackDir, "server"), expectedConnectionString);

        var result = WorktreeConnectionStrings.ReadBaseConnectionString(primaryDir, fallbackDir);

        Assert.AreEqual(expectedConnectionString, result);
    }

    [TestMethod]
    public void ReadBaseConnectionString_WithEmptyFallback_UsesDefault()
    {
        var primaryDir = GetTempDirectory();

        var result = WorktreeConnectionStrings.ReadBaseConnectionString(primaryDir, null);

        StringAssert.Contains(result, "Data Source=localhost");
    }

    [TestMethod]
    public void ReadBaseConnectionString_WithWhitespaceFallback_UsesDefault()
    {
        var primaryDir = GetTempDirectory();

        var result = WorktreeConnectionStrings.ReadBaseConnectionString(primaryDir, "   ");

        StringAssert.Contains(result, "Data Source=localhost");
    }

    [TestMethod]
    public void ReadBaseConnectionString_WithDuplicateRoots_UsesUniquePaths()
    {
        var tempDir = GetTempDirectory();
        var expectedConnectionString = "Data Source=unique;Initial Catalog=Unique;";
        CreateAppSettingsFile(Path.Combine(tempDir, "server"), expectedConnectionString);

        // Passing same directory twice should still only try it once
        var result = WorktreeConnectionStrings.ReadBaseConnectionString(tempDir, tempDir);

        Assert.AreEqual(expectedConnectionString, result);
    }

    [TestMethod]
    public void ReadBaseConnectionString_WithEmptyConnectionStringInConfig_UsesDefault()
    {
        var tempDir = GetTempDirectory();
        var configPath = Path.Combine(tempDir, "server", "UnifiedPlatform.WebApi", "appsettings.Development.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        var json = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["ConnectionStrings"] = new Dictionary<string, string>
            {
                ["unifiedPlatformConnectionString"] = "   ",
            },
        });
        File.WriteAllText(configPath, json);

        var result = WorktreeConnectionStrings.ReadBaseConnectionString(tempDir);

        StringAssert.Contains(result, "Data Source=localhost");
    }

    [TestMethod]
    public void BuildInstanceConnectionString_ModifiesInitialCatalog()
    {
        var instance = CreateInstanceRecord();
        instance.DatabaseName = "TestDatabase_123";
        var tempDir = GetTempDirectory();
        var connectionString = "Data Source=localhost;Initial Catalog=Master;Integrated Security=True;TrustServerCertificate=True;";
        CreateAppSettingsFile(Path.Combine(tempDir, "server"), connectionString);

        var result = WorktreeConnectionStrings.BuildInstanceConnectionString(instance, tempDir);

        StringAssert.Contains(result, "Initial Catalog=TestDatabase_123");
        Assert.IsFalse(result.Contains("Initial Catalog=Master"));
    }

    [TestMethod]
    public void BuildInstanceConnectionString_WithFallbackUsesFallback()
    {
        var instance = CreateInstanceRecord();
        instance.DatabaseName = "TestDB";
        var primaryDir = GetTempDirectory();
        var fallbackDir = GetTempDirectory();
        var connectionString = "Data Source=fallback;Initial Catalog=Master;";
        CreateAppSettingsFile(Path.Combine(fallbackDir, "server"), connectionString);

        var result = WorktreeConnectionStrings.BuildInstanceConnectionString(instance, primaryDir, fallbackDir);

        StringAssert.Contains(result, "Data Source=fallback");
    }

    #endregion

    #region SqlPackage Publish Options Tests (Reflection)

    [TestMethod]
    public void SqlPackagePublishOptions_ContainsExpectedOptions()
    {
        // Access the constant via reflection to verify it contains expected options
        var type = typeof(DatabaseProvisioner);
        var field = type.GetField("SqlPackagePublishOptions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        Assert.IsNotNull(field);

        var options = field.GetValue(null) as string;
        Assert.IsNotNull(options);

        StringAssert.Contains(options, "BlockOnPossibleDataLoss=False");
        StringAssert.Contains(options, "TreatVerificationErrorsAsWarnings=True");
        StringAssert.Contains(options, "GenerateSmartDefaults=True");
        StringAssert.Contains(options, "IgnoreWhitespace=True");
        StringAssert.Contains(options, "IgnoreAnsiNulls=True");
        StringAssert.Contains(options, "IgnoreQuotedIdentifiers=True");
        StringAssert.Contains(options, "IgnoreComments=True");
    }

    #endregion

    #region Connection String Builder Tests

    [TestMethod]
    public void SqlConnectionStringBuilder_ModifiesInitialCatalog()
    {
        var builder = new SqlConnectionStringBuilder("Data Source=localhost;Initial Catalog=Original;Integrated Security=True;")
        {
            InitialCatalog = "Modified",
        };

        StringAssert.Contains(builder.ConnectionString, "Initial Catalog=Modified");
        Assert.IsFalse(builder.ConnectionString.Contains("Initial Catalog=Original"));
    }

    [TestMethod]
    public void SqlConnectionStringBuilder_WithMasterDatabase_Modifiable()
    {
        var builder = new SqlConnectionStringBuilder("Data Source=localhost;Initial Catalog=master;Integrated Security=True;");
        Assert.AreEqual("master", builder.InitialCatalog);

        builder.InitialCatalog = "TestDB";
        Assert.AreEqual("TestDB", builder.InitialCatalog);
    }

    #endregion
}
