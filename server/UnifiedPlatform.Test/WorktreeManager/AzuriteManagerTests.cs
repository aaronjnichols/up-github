using System.Text.RegularExpressions;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class AzuriteManagerTests : WorktreeManagerTestBase
{
    private readonly AzuriteManager azuriteManager;

    public AzuriteManagerTests()
    {
        azuriteManager = new AzuriteManager();
    }

    #region BuildConnectionString Tests

    [TestMethod]
    public void BuildConnectionString_ReturnsNonEmptyString()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        Assert.IsFalse(string.IsNullOrWhiteSpace(result));
    }

    [TestMethod]
    public void BuildConnectionString_ContainsExpectedAccountName()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        StringAssert.Contains(result, "AccountName=devstoreaccount1");
    }

    [TestMethod]
    public void BuildConnectionString_ContainsExpectedAccountKey()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        StringAssert.Contains(result, "AccountKey=REDACTED");
    }

    [TestMethod]
    public void BuildConnectionString_ContainsHttpProtocol()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        StringAssert.Contains(result, "DefaultEndpointsProtocol=http");
    }

    [TestMethod]
    public void BuildConnectionString_ContainsBlobEndpointWithCorrectPort()
    {
        var instance = CreateInstanceRecord(basePort: 4400);

        var result = azuriteManager.BuildConnectionString(instance);

        // PortBlock.Create(4400) -> AzuriteBlobPort = 4400 + 3 = 4403
        var expectedBlobEndpoint = "BlobEndpoint=http://127.0.0.1:4403/devstoreaccount1";
        StringAssert.Contains(result, expectedBlobEndpoint);
    }

    [TestMethod]
    public void BuildConnectionString_ContainsQueueEndpointWithCorrectPort()
    {
        var instance = CreateInstanceRecord(basePort: 4400);

        var result = azuriteManager.BuildConnectionString(instance);

        // PortBlock.Create(4400) -> AzuriteQueuePort = 4400 + 4 = 4404
        var expectedQueueEndpoint = "QueueEndpoint=http://127.0.0.1:4404/devstoreaccount1";
        StringAssert.Contains(result, expectedQueueEndpoint);
    }

    [TestMethod]
    public void BuildConnectionString_ContainsTableEndpointWithCorrectPort()
    {
        var instance = CreateInstanceRecord(basePort: 4400);

        var result = azuriteManager.BuildConnectionString(instance);

        // PortBlock.Create(4400) -> AzuriteTablePort = 4400 + 5 = 4405
        var expectedTableEndpoint = "TableEndpoint=http://127.0.0.1:4405/devstoreaccount1";
        StringAssert.Contains(result, expectedTableEndpoint);
    }

    [TestMethod]
    public void BuildConnectionString_WithDifferentBasePort_UpdatesAllPorts()
    {
        var instance = CreateInstanceRecord(basePort: 5000);
        var expectedBlobPort = 5003;
        var expectedQueuePort = 5004;
        var expectedTablePort = 5005;

        var result = azuriteManager.BuildConnectionString(instance);

        StringAssert.Contains(result, $":{expectedBlobPort}/");
        StringAssert.Contains(result, $":{expectedQueuePort}/");
        StringAssert.Contains(result, $":{expectedTablePort}/");
    }

    [TestMethod]
    public void BuildConnectionString_EndsWithSemicolon()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        Assert.IsTrue(result.EndsWith(';'));
    }

    [TestMethod]
    public void BuildConnectionString_IsValidConnectionStringFormat()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        // Basic validation - should have semicolon-separated key=value pairs
        var parts = result.Split(';', StringSplitOptions.RemoveEmptyEntries);
        Assert.IsTrue(parts.Length >= 6); // At least 6 key-value pairs

        foreach (var part in parts)
        {
            var keyValue = part.Split('=', 2);
            Assert.AreEqual(2, keyValue.Length, $"Part '{part}' is not in key=value format");
            Assert.IsFalse(string.IsNullOrWhiteSpace(keyValue[0]), "Key should not be empty");
        }
    }

    [TestMethod]
    public void BuildConnectionString_ContainsLocalhostAddress()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        StringAssert.Contains(result, "127.0.0.1");
    }

    [TestMethod]
    public void BuildConnectionString_DoesNotContainProductionEndpoints()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        Assert.IsFalse(result.Contains("blob.core.windows.net"));
        Assert.IsFalse(result.Contains("queue.core.windows.net"));
        Assert.IsFalse(result.Contains("table.core.windows.net"));
    }

    [TestMethod]
    public void BuildConnectionString_UsesDefaultDevelopmentAccount()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        // Azurite default account
        StringAssert.Contains(result, "devstoreaccount1");
    }

    [TestMethod]
    public void BuildConnectionString_UsesWellKnownDevStoreKey()
    {
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        // This is the well-known Azure Storage Emulator / Azurite key
        StringAssert.Contains(result, "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==");
    }

    [TestMethod]
    public void BuildConnectionString_WithDefaultBasePort_UsesCorrectPorts()
    {
        // Default base port from CreateInstanceRecord is 4300
        var instance = CreateInstanceRecord();

        var result = azuriteManager.BuildConnectionString(instance);

        // 4300 + 3 = 4303 (Blob)
        // 4300 + 4 = 4304 (Queue)
        // 4300 + 5 = 4305 (Table)
        StringAssert.Contains(result, ":4303/");
        StringAssert.Contains(result, ":4304/");
        StringAssert.Contains(result, ":4305/");
    }

    #endregion

    #region Connection String Comparison Tests

    [TestMethod]
    public void BuildConnectionString_SameInstance_ReturnsSameString()
    {
        var instance = CreateInstanceRecord();

        var result1 = azuriteManager.BuildConnectionString(instance);
        var result2 = azuriteManager.BuildConnectionString(instance);

        Assert.AreEqual(result1, result2);
    }

    [TestMethod]
    public void BuildConnectionString_DifferentInstances_DifferentConnectionStrings()
    {
        var instance1 = CreateInstanceRecord(basePort: 4300);
        var instance2 = CreateInstanceRecord(basePort: 4400);

        var result1 = azuriteManager.BuildConnectionString(instance1);
        var result2 = azuriteManager.BuildConnectionString(instance2);

        Assert.AreNotEqual(result1, result2);
    }

    [TestMethod]
    public void BuildConnectionString_DifferentInstances_DifferByPort()
    {
        var instance1 = CreateInstanceRecord(basePort: 4300);
        var instance2 = CreateInstanceRecord(basePort: 4400);

        var result1 = azuriteManager.BuildConnectionString(instance1);
        var result2 = azuriteManager.BuildConnectionString(instance2);

        // Port difference should be 100 (4400 - 4300)
        // But in connection string, ports are +3, +4, +5 offset
        Assert.AreNotEqual(result1, result2);
    }

    #endregion

    #region Instance Port Configuration Tests

    [TestMethod]
    public void BuildConnectionString_UsesInstancePortBlockConfiguration()
    {
        var instance = new ManagedInstanceRecord
        {
            Id = "test",
            LocalBranch = "feature/test",
            WorktreePath = "C:\\test",
            DatabaseName = "TestDB",
            Ports = new PortBlock
            {
                BasePort = 4500,
                ClientPort = 4500,
                WebApiHttpPort = 4501,
                WebApiHttpsPort = 4502,
                AzuriteBlobPort = 4503,
                AzuriteQueuePort = 4504,
                AzuriteTablePort = 4505,
            },
        };

        var result = azuriteManager.BuildConnectionString(instance);

        StringAssert.Contains(result, ":4503");
        StringAssert.Contains(result, ":4504");
        StringAssert.Contains(result, ":4505");
    }

    #endregion

    #region Edge Case Tests

    [TestMethod]
    public void BuildConnectionString_WithMinimumValidPort_Works()
    {
        var instance = new ManagedInstanceRecord
        {
            Id = "test",
            LocalBranch = "feature/test",
            WorktreePath = "C:\\test",
            DatabaseName = "TestDB",
            Ports = new PortBlock
            {
                BasePort = 1024, // Minimum non-system port
                ClientPort = 1024,
                WebApiHttpPort = 1025,
                WebApiHttpsPort = 1026,
                AzuriteBlobPort = 1027,
                AzuriteQueuePort = 1028,
                AzuriteTablePort = 1029,
            },
        };

        var result = azuriteManager.BuildConnectionString(instance);

        Assert.IsNotNull(result);
        StringAssert.Contains(result, ":1027");
        StringAssert.Contains(result, ":1028");
        StringAssert.Contains(result, ":1029");
    }

    [TestMethod]
    public void BuildConnectionString_WithHighPort_Works()
    {
        var instance = new ManagedInstanceRecord
        {
            Id = "test",
            LocalBranch = "feature/test",
            WorktreePath = "C:\\test",
            DatabaseName = "TestDB",
            Ports = new PortBlock
            {
                BasePort = 65000, // High ephemeral port
                ClientPort = 65000,
                WebApiHttpPort = 65001,
                WebApiHttpsPort = 65002,
                AzuriteBlobPort = 65003,
                AzuriteQueuePort = 65004,
                AzuriteTablePort = 65005,
            },
        };

        var result = azuriteManager.BuildConnectionString(instance);

        Assert.IsNotNull(result);
        StringAssert.Contains(result, ":65003");
        StringAssert.Contains(result, ":65004");
        StringAssert.Contains(result, ":65005");
    }

    [TestMethod]
    public void BuildConnectionString_PortsMatchPortBlockValues()
    {
        var instance = CreateInstanceRecord(basePort: 4300);

        var result = azuriteManager.BuildConnectionString(instance);

        // Verify ports match the PortBlock configuration
        Assert.AreEqual(4303, instance.Ports.AzuriteBlobPort);
        Assert.AreEqual(4304, instance.Ports.AzuriteQueuePort);
        Assert.AreEqual(4305, instance.Ports.AzuriteTablePort);

        // And they appear in the connection string
        StringAssert.Contains(result, "BlobEndpoint=http://127.0.0.1:4303");
        StringAssert.Contains(result, "QueueEndpoint=http://127.0.0.1:4304");
        StringAssert.Contains(result, "TableEndpoint=http://127.0.0.1:4305");
    }

    #endregion

    #region Pattern Validation Tests

    [TestMethod]
    public void BuildConnectionString_MatchesExpectedPattern()
    {
        var instance = CreateInstanceRecord(basePort: 4300);

        var result = azuriteManager.BuildConnectionString(instance);

        // Expected format:
        // AccountName=devstoreaccount1;AccountKey=REDACTED;DefaultEndpointsProtocol=http;
        // BlobEndpoint=http://127.0.0.1:4303/devstoreaccount1;
        // QueueEndpoint=http://127.0.0.1:4304/devstoreaccount1;
        // TableEndpoint=http://127.0.0.1:4305/devstoreaccount1;

        var expectedPattern = @"^AccountName=devstoreaccount1;" +
                             @"AccountKey=REDACTED;" +
                             @"DefaultEndpointsProtocol=http;" +
                             @"BlobEndpoint=http://127\.0\.0\.1:\d+/devstoreaccount1;" +
                             @"QueueEndpoint=http://127\.0\.0\.1:\d+/devstoreaccount1;" +
                             @"TableEndpoint=http://127\.0\.0\.1:\d+/devstoreaccount1;$";

        var regex = new Regex(expectedPattern);
        Assert.IsTrue(regex.IsMatch(result), $"Connection string '{result}' does not match expected pattern");
    }

    #endregion

    #region Multiple Calls Consistency

    [TestMethod]
    public void BuildConnectionString_MultipleCalls_ReturnConsistentResults()
    {
        var instance = CreateInstanceRecord(basePort: 5000);

        var results = new List<string>();
        for (var i = 0; i < 10; i++)
        {
            results.Add(azuriteManager.BuildConnectionString(instance));
        }

        // All results should be identical
        Assert.IsTrue(results.All(r => r == results[0]));
    }

    #endregion
}
