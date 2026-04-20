using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using UnifiedPlatform.NetworkMonitor.Collector.Configuration;
using UnifiedPlatform.NetworkMonitor.Collector.Models;
using UnifiedPlatform.NetworkMonitor.Collector.Services;

namespace UnifiedPlatform.Test.NetworkMonitorCollector;

[TestClass]
public class CollectorIdentityStoreTests
{
    [TestMethod]
    public async Task GetOrCreateCollectorIdentifierAsync_WhenStateDoesNotExist_CreatesStateFile()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var store = CreateStore(tempDirectory);

            var collectorIdentifier = await store.GetOrCreateCollectorIdentifierAsync();
            var stateOptions = store.GetStateOptions();

            Assert.IsTrue(Guid.TryParse(collectorIdentifier, out _));
            Assert.IsTrue(File.Exists(stateOptions.StateFilePath));
        }
        finally
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    [TestMethod]
    public async Task GetOrCreateCollectorIdentifierAsync_WhenStateExists_ReusesIdentifier()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var store = CreateStore(tempDirectory);

            var firstIdentifier = await store.GetOrCreateCollectorIdentifierAsync();
            var secondIdentifier = await store.GetOrCreateCollectorIdentifierAsync();

            Assert.AreEqual(firstIdentifier, secondIdentifier);
        }
        finally
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    [TestMethod]
    public async Task GetOrCreateStateAsync_WhenStateContainsInvalidGuid_CreatesNewState()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var stateFilePath = Path.Combine(tempDirectory, "collector-state.json");
            await File.WriteAllTextAsync(stateFilePath, """{"collectorIdentifier":"not-a-guid"}""");
            var store = CreateStore(tempDirectory);

            var state = await store.GetOrCreateStateAsync();

            Assert.IsTrue(Guid.TryParse(state.CollectorIdentifier, out _));
            Assert.AreNotEqual("not-a-guid", state.CollectorIdentifier);
        }
        finally
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    [TestMethod]
    public async Task SaveStateAsync_PersistsToken()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var store = CreateStore(tempDirectory);
            var state = new CollectorLocalState
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                CollectorToken = "test-token",
                CollectorTokenIssuedUtc = 1234567890
            };

            await store.SaveStateAsync(state);
            var loadedState = await store.GetOrCreateStateAsync();

            Assert.AreEqual(state.CollectorIdentifier, loadedState.CollectorIdentifier);
            Assert.AreEqual(state.CollectorToken, loadedState.CollectorToken);
            Assert.AreEqual(state.CollectorTokenIssuedUtc, loadedState.CollectorTokenIssuedUtc);
        }
        finally
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    [TestMethod]
    public async Task ClearCollectorTokenAsync_ClearsTokenButPreservesIdentifier()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var store = CreateStore(tempDirectory);
            var state = new CollectorLocalState
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                CollectorToken = "test-token",
                CollectorTokenIssuedUtc = 1234567890
            };
            await store.SaveStateAsync(state);

            await store.ClearCollectorTokenAsync();
            var loadedState = await store.GetOrCreateStateAsync();

            Assert.AreEqual(state.CollectorIdentifier, loadedState.CollectorIdentifier);
            Assert.IsNull(loadedState.CollectorToken);
            Assert.IsNull(loadedState.CollectorTokenIssuedUtc);
        }
        finally
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    [TestMethod]
    public async Task ClearCollectorTokenAsync_WhenNoTokenPresent_DoesNothing()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var store = CreateStore(tempDirectory);
            var state = new CollectorLocalState
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D")
            };
            await store.SaveStateAsync(state);

            await store.ClearCollectorTokenAsync();
            var loadedState = await store.GetOrCreateStateAsync();

            Assert.AreEqual(state.CollectorIdentifier, loadedState.CollectorIdentifier);
            Assert.IsNull(loadedState.CollectorToken);
        }
        finally
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    private static CollectorIdentityStore CreateStore(string tempDirectory)
    {
        return new CollectorIdentityStore(
            Options.Create(new NetworkMonitorCollectorOptions
            {
                StateDirectory = tempDirectory
            }),
            NullLogger<CollectorIdentityStore>.Instance);
    }

    private static string CreateTempDirectory()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), $"{nameof(CollectorIdentityStoreTests)}_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);
        return tempDirectory;
    }
}
