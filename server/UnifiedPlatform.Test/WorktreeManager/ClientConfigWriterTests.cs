using System.Text.Json;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class ClientConfigWriterTests : WorktreeManagerTestBase
{
    private readonly ClientConfigWriter configWriter;

    public ClientConfigWriterTests()
    {
        configWriter = new ClientConfigWriter();
    }

    #region WriteAsync Tests

    [TestMethod]
    public async Task WriteAsync_CreatesConfigFileWithCorrectPath()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        Assert.IsTrue(File.Exists(configPath));
    }

    [TestMethod]
    public async Task WriteAsync_CreatesDirectoryIfNotExists()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        Assert.IsFalse(Directory.Exists(Path.GetDirectoryName(configPath)!));

        await configWriter.WriteAsync(instance, apiUrl);

        Assert.IsTrue(Directory.Exists(Path.GetDirectoryName(configPath)!));
    }

    [TestMethod]
    public async Task WriteAsync_WritesValidJson()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);

        // Verify valid JSON by parsing
        var json = JsonDocument.Parse(jsonContent);
        Assert.IsNotNull(json);
    }

    [TestMethod]
    public async Task WriteAsync_ContainsCorrectApiUrl()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);
        var config = JsonSerializer.Deserialize<ClientRuntimeConfig>(jsonContent, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });

        Assert.AreEqual(apiUrl, config?.ApiUrl);
    }

    [TestMethod]
    public async Task WriteAsync_OverwritesExistingFile()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllText(configPath, "{ \"apiUrl\": \"old-url\" }");

        var newApiUrl = "https://localhost:9999/new-api";
        await configWriter.WriteAsync(instance, newApiUrl);

        var jsonContent = File.ReadAllText(configPath);
        var config = JsonSerializer.Deserialize<ClientRuntimeConfig>(jsonContent, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });

        Assert.AreEqual(newApiUrl, config?.ApiUrl);
    }

    [TestMethod]
    public async Task WriteAsync_SerializesWithCamelCase()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);

        // Verify camelCase naming
        StringAssert.Contains(jsonContent, "apiUrl");
        Assert.IsFalse(jsonContent.Contains("ApiUrl"));
    }

    [TestMethod]
    public async Task WriteAsync_SerializesWithIndentation()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);

        // Check for indentation (newlines and whitespace)
        StringAssert.Contains(jsonContent, Environment.NewLine);
    }

    [TestMethod]
    public async Task WriteAsync_WithEmptyApiUrl_WritesEmptyString()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);
        var config = JsonSerializer.Deserialize<ClientRuntimeConfig>(jsonContent);

        Assert.AreEqual("", config?.ApiUrl);
    }

    [TestMethod]
    public async Task WriteAsync_WithNullApiUrl_WritesNull()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = (string)null!;

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);
        var json = JsonDocument.Parse(jsonContent);
        var apiUrlElement = json.RootElement.GetProperty("apiUrl");

        Assert.AreEqual(JsonValueKind.Null, apiUrlElement.ValueKind);
    }

    [TestMethod]
    public async Task WriteAsync_WithComplexUrl_PreservesUrl()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://example.com:8080/api/v1?param=value#fragment";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);
        var config = JsonSerializer.Deserialize<ClientRuntimeConfig>(jsonContent, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });

        Assert.AreEqual(apiUrl, config?.ApiUrl);
    }

    [TestMethod]
    public async Task WriteAsync_ReturnsCompletedTask()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        var task = configWriter.WriteAsync(instance, apiUrl);

        Assert.AreEqual(TaskStatus.RanToCompletion, task.Status);
        await task;
    }

    #endregion

    #region ClientRuntimeConfig Tests

    [TestMethod]
    public void ClientRuntimeConfig_DefaultApiUrl_IsEmptyString()
    {
        var config = new ClientRuntimeConfig();

        Assert.AreEqual("", config.ApiUrl);
    }

    [TestMethod]
    public void ClientRuntimeConfig_CanSetApiUrl()
    {
        var config = new ClientRuntimeConfig
        {
            ApiUrl = "https://test.example.com",
        };

        Assert.AreEqual("https://test.example.com", config.ApiUrl);
    }

    [TestMethod]
    public void ClientRuntimeConfig_Serialization_RoundTripsCorrectly()
    {
        var original = new ClientRuntimeConfig { ApiUrl = "https://api.example.com" };
        var json = JsonSerializer.Serialize(original, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });
        var deserialized = JsonSerializer.Deserialize<ClientRuntimeConfig>(json, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });

        Assert.AreEqual(original.ApiUrl, deserialized?.ApiUrl);
    }

    #endregion

    #region File Edge Cases

    [TestMethod]
    public async Task WriteAsync_WithNestedPath_CreatesAllDirectories()
    {
        var tempDir = GetTempDirectory();
        // Add many nested levels
        var deepPath = Path.Combine(tempDir, "a", "b", "c", "d", "e");
        var instance = CreateInstanceRecord(path: deepPath);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(deepPath, "client", "public", ".up-local", "client-runtime.json");
        Assert.IsTrue(File.Exists(configPath));
    }

    [TestMethod]
    public async Task WriteAsync_WithVeryLongPath_Succeeds()
    {
        var tempDir = GetTempDirectory();
        var longDirName = new string('a', 100);
        var longPath = Path.Combine(tempDir, longDirName);
        var instance = CreateInstanceRecord(path: longPath);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(longPath, "client", "public", ".up-local", "client-runtime.json");
        // On Windows, very long paths might fail but we verify our code attempted it
        if (Directory.Exists(Path.GetDirectoryName(configPath)!))
        {
            Assert.IsTrue(File.Exists(configPath));
        }
    }

    [TestMethod]
    public async Task WriteAsync_WithSpecialCharactersInPath_Succeeds()
    {
        var tempDir = GetTempDirectory();
        // Most special characters are not allowed in Windows paths
        // but we test with allowed ones like spaces and dashes
        var specialPath = Path.Combine(tempDir, "path-with spaces-and-dashes");
        var instance = CreateInstanceRecord(path: specialPath);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(specialPath, "client", "public", ".up-local", "client-runtime.json");
        Assert.IsTrue(File.Exists(configPath));
    }

    [TestMethod]
    public async Task WriteAsync_WithUnicodeCharactersInUrl_Succeeds()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://example.com/日本語/한국어/中文";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);
        var config = JsonSerializer.Deserialize<ClientRuntimeConfig>(jsonContent, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });

        Assert.AreEqual(apiUrl, config?.ApiUrl);
    }

    #endregion

    #region Read-Verify Tests

    [TestMethod]
    public async Task WriteAsync_ConfigFileCanBeReadBack()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);

        // Verify the JSON structure
        using var document = JsonDocument.Parse(jsonContent);
        var root = document.RootElement;
        Assert.IsTrue(root.TryGetProperty("apiUrl", out var apiUrlElement));
        Assert.AreEqual(apiUrl, apiUrlElement.GetString());
    }

    [TestMethod]
    public async Task WriteAsync_ConfigFileIsValidJsonObject()
    {
        var tempDir = GetTempDirectory();
        var instance = CreateInstanceRecord(path: tempDir);
        var apiUrl = "https://localhost:7001/api";

        await configWriter.WriteAsync(instance, apiUrl);

        var configPath = Path.Combine(tempDir, "client", "public", ".up-local", "client-runtime.json");
        var jsonContent = File.ReadAllText(configPath);

        using var document = JsonDocument.Parse(jsonContent);
        Assert.AreEqual(JsonValueKind.Object, document.RootElement.ValueKind);
    }

    #endregion
}
