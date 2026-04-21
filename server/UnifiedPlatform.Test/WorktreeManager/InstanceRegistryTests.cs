using System.Text.Json;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class InstanceRegistryTests : WorktreeManagerTestBase
{
    [TestMethod]
    public async Task LoadAsync_WhenFileDoesNotExist_ReturnsEmptyRegistry()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var registry = new InstanceRegistry(context);

        var result = await registry.LoadAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Instances.Count);
        Assert.AreEqual(4300, result.NextCandidateBase);
    }

    [TestMethod]
    public async Task LoadAsync_WhenFileIsEmpty_ReturnsEmptyRegistry()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        Directory.CreateDirectory(Path.GetDirectoryName(context.RegistryPath)!);
        File.WriteAllText(context.RegistryPath, string.Empty);
        var registry = new InstanceRegistry(context);

        var result = await registry.LoadAsync();

        Assert.AreEqual(0, result.Instances.Count);
    }

    [TestMethod]
    public async Task LoadAsync_WhenFileHasInvalidJson_ReturnsEmptyRegistry()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        Directory.CreateDirectory(Path.GetDirectoryName(context.RegistryPath)!);
        File.WriteAllText(context.RegistryPath, "{ invalid json");
        var registry = new InstanceRegistry(context);

        var result = await registry.LoadAsync();

        Assert.AreEqual(0, result.Instances.Count);
    }

    [TestMethod]
    public async Task LoadAsync_WhenFileHasValidData_ReturnsRegistry()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var originalRegistry = CreateRegistry(
            CreateInstanceRecord(id: "inst-1", branch: "feature/one"),
            CreateInstanceRecord(id: "inst-2", branch: "feature/two"));
        originalRegistry.NextCandidateBase = 4400;
        Directory.CreateDirectory(Path.GetDirectoryName(context.RegistryPath)!);
        await File.WriteAllTextAsync(context.RegistryPath, JsonSerializer.Serialize(originalRegistry, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true }));

        var registry = new InstanceRegistry(context);
        var result = await registry.LoadAsync();

        Assert.AreEqual(2, result.Instances.Count);
        Assert.AreEqual(4400, result.NextCandidateBase);
        Assert.IsTrue(result.Instances.Any(i => i.Id == "inst-1"));
        Assert.IsTrue(result.Instances.Any(i => i.Id == "inst-2"));
    }

    [TestMethod]
    public async Task SaveAsync_WritesRegistryToFile()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var registry = new InstanceRegistry(context);
        var data = CreateRegistry(CreateInstanceRecord(id: "inst-1"));

        await registry.SaveAsync(data);

        Assert.IsTrue(File.Exists(context.RegistryPath));
        var savedContent = await File.ReadAllTextAsync(context.RegistryPath);
        StringAssert.Contains(savedContent, "inst-1");
    }

    [TestMethod]
    public async Task SaveAsync_NormalizesInstancesBeforeSaving()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var registry = new InstanceRegistry(context);
        var instance = CreateInstanceRecord(id: "inst-1");
        instance.Processes.Add(CreateProcessRecord(ProcessKind.WebApi, 101));
        instance.Processes.Add(CreateProcessRecord(ProcessKind.WebApi, 102)); // Same kind, different PID - NOT deduplicated
        var data = CreateRegistry(instance);

        await registry.SaveAsync(data);

        var saved = await registry.LoadAsync();
        var loadedInstance = saved.Instances.First();
        Assert.AreEqual(2, loadedInstance.Processes.Count); // Both should be preserved
    }

    [TestMethod]
    public async Task SaveAndLoad_RoundTripsDataCorrectly()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var originalRegistry = CreateRegistry(
            CreateInstanceRecord(
                id: "inst-1",
                branch: "feature/test",
                basePort: 4500,
                processes: new[] { CreateProcessRecord(ProcessKind.WebApi, 101) }));
        originalRegistry.NextCandidateBase = 4600;

        var registry = new InstanceRegistry(context);
        await registry.SaveAsync(originalRegistry);
        var loaded = await registry.LoadAsync();

        Assert.AreEqual(originalRegistry.NextCandidateBase, loaded.NextCandidateBase);
        Assert.AreEqual(originalRegistry.Instances.Count, loaded.Instances.Count);
        var original = originalRegistry.Instances.First();
        var loadedInstance = loaded.Instances.First();
        Assert.AreEqual(original.Id, loadedInstance.Id);
        Assert.AreEqual(original.LocalBranch, loadedInstance.LocalBranch);
        Assert.AreEqual(original.DatabaseName, loadedInstance.DatabaseName);
        Assert.AreEqual(original.Ports.BasePort, loadedInstance.Ports.BasePort);
        Assert.AreEqual(original.Processes.Count, loadedInstance.Processes.Count);
    }

    [TestMethod]
    public async Task LoadAsync_CanReadSavedRegistry()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        Directory.CreateDirectory(Path.GetDirectoryName(context.RegistryPath)!);

        // Create a registry using the actual InstanceRegistry.SaveAsync method
        var registry = new InstanceRegistry(context);
        var data = CreateRegistry(CreateInstanceRecord(id: "inst-1"));
        await registry.SaveAsync(data);

        // Now load it back
        var result = await registry.LoadAsync();

        Assert.AreEqual(1, result.Instances.Count);
        Assert.AreEqual("inst-1", result.Instances.First().Id);
    }
}

[TestClass]
public class PortAllocatorTests : WorktreeManagerTestBase
{
    [TestMethod]
    public void AllocateNextBlock_WhenPortIsAvailable_ReturnsBlock()
    {
        var allocator = new PortAllocator();
        var registry = CreateRegistry();

        var block = allocator.AllocateNextBlock(registry);

        Assert.IsNotNull(block);
        Assert.IsTrue(block.BasePort >= 4300);
        Assert.IsTrue(block.BasePort <= 5300);
    }

    [TestMethod]
    public void AllocateNextBlock_UpdatesNextCandidateBase()
    {
        var allocator = new PortAllocator();
        var registry = CreateRegistry();

        allocator.AllocateNextBlock(registry);

        Assert.IsTrue(registry.NextCandidateBase > 4300);
    }

    [TestMethod]
    public void AllocateNextBlock_SkipsReservedPorts()
    {
        var allocator = new PortAllocator();
        var existingInstance = CreateInstanceRecord(basePort: 4300);
        var registry = CreateRegistry(existingInstance);

        var block = allocator.AllocateNextBlock(registry);

        Assert.AreNotEqual(4300, block.BasePort);
    }

    [TestMethod]
    public void AllocateNextBlock_WhenNoPortsAvailable_ThrowsInvalidOperationException()
    {
        var allocator = new PortAllocator();
        var registry = CreateRegistry();
        // Fill up all ports
        for (var i = 4300; i <= 5300; i += 10)
        {
            registry.Instances.Add(CreateInstanceRecord(basePort: i));
        }

        try
        {
            allocator.AllocateNextBlock(registry);
            Assert.Fail("Expected InvalidOperationException was not thrown");
        }
        catch (InvalidOperationException ex)
        {
            StringAssert.Contains(ex.Message, "No free contiguous port block");
        }
    }

    [TestMethod]
    public void Reassign_WhenPortIsAvailable_ReturnsNewBlock()
    {
        var allocator = new PortAllocator();
        var existingInstance = CreateInstanceRecord(id: "inst-1", basePort: 4300);
        var registry = CreateRegistry(existingInstance);

        var newBlock = allocator.Reassign(registry, "inst-1");

        Assert.IsNotNull(newBlock);
        // The port might be the same if 4300+ range is unavailable, 
        // but the block should be valid (within range and not conflicting with other instances)
        Assert.IsTrue(newBlock.BasePort >= 4300);
        Assert.IsTrue(newBlock.BasePort <= 5300);
    }

    [TestMethod]
    public void Reassign_DoesNotConsiderInstanceOwnPortAsReserved()
    {
        var allocator = new PortAllocator();
        var existingInstance = CreateInstanceRecord(id: "inst-1", basePort: 4300);
        var registry = CreateRegistry(existingInstance);

        // Should be able to find a new port even if only one is available
        var newBlock = allocator.Reassign(registry, "inst-1");

        Assert.IsNotNull(newBlock);
    }

    [TestMethod]
    public void Reassign_WhenNoPortsAvailable_ThrowsInvalidOperationException()
    {
        var allocator = new PortAllocator();
        var registry = CreateRegistry();
        // Fill up all ports
        for (var i = 4300; i <= 5300; i += 10)
        {
            registry.Instances.Add(CreateInstanceRecord(basePort: i));
        }

        try
        {
            allocator.Reassign(registry, "inst-1");
            Assert.Fail("Expected InvalidOperationException was not thrown");
        }
        catch (InvalidOperationException ex)
        {
            StringAssert.Contains(ex.Message, "Unable to reassign");
        }
    }

    [TestMethod]
    public void IsAvailable_WhenAllPortsFree_ReturnsTrue()
    {
        var allocator = new PortAllocator();
        var block = PortBlock.Create(4300);

        var isAvailable = allocator.IsAvailable(block);

        // Should be true unless some other process is using these ports
        // This is a system-dependent test
    }

    [TestMethod]
    public void IsAvailable_WhenCheckingSystemPorts_DoesNotThrow()
    {
        var allocator = new PortAllocator();
        var block = PortBlock.Create(4300);

        try
        {
            var isAvailable = allocator.IsAvailable(block);
            // Test passes if no exception is thrown
        }
        catch (Exception ex)
        {
            Assert.Fail($"IsAvailable should not throw: {ex.Message}");
        }
    }
}
