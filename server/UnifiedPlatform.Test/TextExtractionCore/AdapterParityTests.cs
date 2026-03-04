using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using UnifiedPlatform.Common.Services.TextExtraction;
using UnifiedPlatform.TextExtraction.Core;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Adapters;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class AdapterParityTests
{
    [TestMethod]
    public void OpenAiCompatiblePayload_MapsOpenRouterReasoningAndJsonSchema()
    {
        var request = BuildRequest(
            url: "https://openrouter.ai/api/v1",
            responseFormat: "json_schema",
            reasoningEffort: "high");

        var payload = InvokePayloadBuilder(typeof(OpenAiCompatibleAdapter), "BuildPayload", [request]);

        Assert.AreEqual("test-model", payload["model"]?.GetValue<string>());
        Assert.AreEqual(321, payload["max_tokens"]?.GetValue<int>());
        Assert.AreEqual(0.25d, payload["temperature"]?.GetValue<double>());
        Assert.AreEqual("json_schema", payload["response_format"]?["type"]?.GetValue<string>());
        Assert.AreEqual("runsheet_response", payload["response_format"]?["json_schema"]?["name"]?.GetValue<string>());
        Assert.AreEqual(true, payload["extra_body"]?["reasoning"]?["enabled"]?.GetValue<bool>());
        Assert.AreEqual("high", payload["extra_body"]?["reasoning"]?["effort"]?.GetValue<string>());
    }

    [TestMethod]
    public void AzurePayload_MapsFallbackTokenAndTemperatureCompatibilityModes()
    {
        var request = BuildRequest(
            url: "https://example-resource.openai.azure.com",
            responseFormat: "json_schema",
            reasoningEffort: "minimal");

        var defaultPayload = InvokePayloadBuilder(typeof(AzureOpenAiSdkAdapter), "BuildPayload", [request, false, false]);
        Assert.AreEqual(321, defaultPayload["max_tokens"]?.GetValue<int>());
        Assert.IsNull(defaultPayload["max_completion_tokens"]);
        Assert.AreEqual(0.25d, defaultPayload["temperature"]?.GetValue<double>());
        Assert.AreEqual("minimal", defaultPayload["reasoning_effort"]?.GetValue<string>());
        Assert.AreEqual("json_schema", defaultPayload["response_format"]?["type"]?.GetValue<string>());

        var fallbackPayload = InvokePayloadBuilder(typeof(AzureOpenAiSdkAdapter), "BuildPayload", [request, true, true]);
        Assert.AreEqual(321, fallbackPayload["max_completion_tokens"]?.GetValue<int>());
        Assert.IsNull(fallbackPayload["max_tokens"]);
        Assert.AreEqual(1d, fallbackPayload["temperature"]?.GetValue<double>());
    }

    [TestMethod]
    public void GooglePayload_MapsReasoningEffortToThinkingLevelAndSchemaMode()
    {
        var request = BuildRequest(
            url: "https://generativelanguage.googleapis.com",
            responseFormat: "json_schema",
            reasoningEffort: "high");

        var payload = InvokePayloadBuilder(typeof(GoogleGenAiAdapter), "BuildPayload", [request]);

        Assert.AreEqual("HIGH", payload["thinkingConfig"]?["thinkingLevel"]?.GetValue<string>());
        Assert.AreEqual("application/json", payload["generationConfig"]?["responseMimeType"]?.GetValue<string>());
        Assert.AreEqual(321, payload["generationConfig"]?["maxOutputTokens"]?.GetValue<int>());
        Assert.AreEqual(0.25d, payload["generationConfig"]?["temperature"]?.GetValue<double>());
        Assert.IsNotNull(payload["generationConfig"]?["responseSchema"]);
    }

    [TestMethod]
    public void AdapterRegistry_ResolvesAllPythonCompatibleAliases()
    {
        var services = new ServiceCollection();
        services.AddTextExtractionCore();
        using var provider = services.BuildServiceProvider();

        var registry = provider.GetRequiredService<IAdapterRegistry>();

        Assert.IsInstanceOfType<OpenAiCompatibleAdapter>(registry.Resolve("openai_compatible"));
        Assert.IsInstanceOfType<OpenAiCompatibleAdapter>(registry.Resolve("lmstudio_openai_compatible"));
        Assert.IsInstanceOfType<OpenAiCompatibleAdapter>(registry.Resolve("openai_compatible_api"));

        Assert.IsInstanceOfType<AzureOpenAiSdkAdapter>(registry.Resolve("azure_openai_sdk"));
        Assert.IsInstanceOfType<AzureOpenAiSdkAdapter>(registry.Resolve("azure_openai_openai_sdk"));

        Assert.IsInstanceOfType<GoogleGenAiAdapter>(registry.Resolve("google_genai"));
        Assert.IsInstanceOfType<GoogleGenAiAdapter>(registry.Resolve("gemini_google_genai"));
        Assert.IsInstanceOfType<GoogleGenAiAdapter>(registry.Resolve("google_gemini_sdk"));
    }

    [TestMethod]
    public void ErrorTaxonomy_NormalizesIntoCanonicalContractValues()
    {
        var classifierType = typeof(OpenAiCompatibleAdapter).Assembly.GetType("UnifiedPlatform.TextExtraction.Core.Adapters.AdapterErrorClassifier")
            ?? throw new InvalidOperationException("AdapterErrorClassifier type not found.");
        var normalize = classifierType.GetMethod("NormalizeErrorType", BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("NormalizeErrorType method not found.");

        Assert.AreEqual("input_too_large", (string?)normalize.Invoke(null, ["input_too_large", "too large"]) ?? string.Empty);
        Assert.AreEqual("input_too_large", (string?)normalize.Invoke(null, [null, "payload too large"]) ?? string.Empty);
        Assert.AreEqual("provider_error", (string?)normalize.Invoke(null, ["client_error", "oops"]) ?? string.Empty);
        Assert.AreEqual("network_error", (string?)normalize.Invoke(null, ["network_error", "timeout"]) ?? string.Empty);
        Assert.AreEqual("parse_error", (string?)normalize.Invoke(null, ["response_json_error", "invalid json"]) ?? string.Empty);
    }

    private static AdapterRequest BuildRequest(string url, string responseFormat, string reasoningEffort) => new()
    {
        Url = url,
        ApiKey = "test-api-key",
        ModelId = "test-model",
        RequestTimeoutSeconds = 30,
        SystemPrompt = "system prompt",
        TaskPrompt = "task prompt",
        OutputJsonSchema = "{\"type\":\"object\",\"properties\":{\"records\":{\"type\":\"array\"}},\"required\":[\"records\"]}",
        Images =
        [
            new TextExtractionImage
            {
                Data = [1, 2, 3, 4],
                MediaType = "image/png"
            }
        ],
        ResponseFormat = responseFormat,
        ReasoningEffort = reasoningEffort,
        MaxTokens = 321,
        Temperature = 0.25
    };

    private static JsonObject InvokePayloadBuilder(Type type, string methodName, object?[] args)
    {
        var method = type.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"{type.Name}.{methodName} was not found.");
        var payload = method.Invoke(null, args)
            ?? throw new InvalidOperationException($"{type.Name}.{methodName} returned null.");

        var node = JsonNode.Parse(JsonSerializer.Serialize(payload)) as JsonObject;
        return node ?? throw new InvalidOperationException("Unable to serialize payload to JsonObject.");
    }
}
