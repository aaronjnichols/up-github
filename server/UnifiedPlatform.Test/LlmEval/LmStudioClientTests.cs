using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using UnifiedPlatform.LlmEval.Services;

namespace UnifiedPlatform.Test.LlmEval;

[TestClass]
public class LmStudioClientTests
{
    [TestMethod]
    public async Task CompleteWithImagesAsync_SendsTextAndAllImagesInOrder()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-client-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var firstImage = Path.Combine(root, "page-001.png");
        var secondImage = Path.Combine(root, "page-002.png");
        File.WriteAllBytes(firstImage, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));
        File.WriteAllBytes(secondImage, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));

        try
        {
            var handler = new RecordingHandler();
            var client = new LmStudioClient("http://localhost:1234/v1", null, TimeSpan.FromSeconds(10), handler);

            var completion = await client.CompleteWithImagesAsync(
                "vision-model",
                "system prompt",
                "user prompt",
                new[] { firstImage, secondImage },
                0,
                2000,
                TimeSpan.FromSeconds(10),
                CancellationToken.None);

            using var request = JsonDocument.Parse(handler.RequestBody);
            var messages = request.RootElement.GetProperty("messages");
            var content = messages[1].GetProperty("content");

            Assert.AreEqual("user prompt", content[0].GetProperty("text").GetString());
            Assert.AreEqual(3, content.GetArrayLength());
            StringAssert.StartsWith(content[1].GetProperty("image_url").GetProperty("url").GetString(), "data:image/png;base64,");
            StringAssert.StartsWith(content[2].GetProperty("image_url").GetProperty("url").GetString(), "data:image/png;base64,");
            Assert.AreEqual("{}", completion.Content);
            Assert.AreEqual(50, completion.TotalTokens);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public async Task CompleteWithImagesAsync_SendsStructuredResponseFormatWhenProvided()
    {
        var root = Path.Combine(Path.GetTempPath(), "llmeval-client-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var image = Path.Combine(root, "page-001.png");
        File.WriteAllBytes(image, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));

        try
        {
            var handler = new RecordingHandler();
            var client = new LmStudioClient("http://localhost:1234/v1", null, TimeSpan.FromSeconds(10), handler);

            await client.CompleteWithImagesAsync(
                "vision-model",
                "system prompt",
                "user prompt",
                new[] { image },
                0,
                2000,
                TimeSpan.FromSeconds(10),
                CancellationToken.None,
                new
                {
                    type = "json_schema",
                    json_schema = new
                    {
                        name = "vision_schema",
                        strict = true,
                        schema = new
                        {
                            type = "object"
                        }
                    }
                });

            using var request = JsonDocument.Parse(handler.RequestBody);
            var responseFormat = request.RootElement.GetProperty("response_format");

            Assert.AreEqual("json_schema", responseFormat.GetProperty("type").GetString());
            Assert.AreEqual("vision_schema", responseFormat.GetProperty("json_schema").GetProperty("name").GetString());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public async Task CompleteAsync_RetriesTransientFailuresAndSucceeds()
    {
        var handler = new RetryThenSuccessHandler();
        var client = new LmStudioClient("http://localhost:1234/v1", null, TimeSpan.FromSeconds(10), handler);

        var completion = await client.CompleteAsync(
            "vision-model",
            "system prompt",
            "user prompt",
            0,
            2000,
            TimeSpan.FromSeconds(10),
            CancellationToken.None);

        Assert.AreEqual(3, handler.AttemptCount);
        Assert.AreEqual("{\"ok\":true}", completion.Content);
        Assert.AreEqual(50, completion.TotalTokens);
    }

    [TestMethod]
    public async Task CompleteAsync_ReturnsRawJsonWhenMessageContentIsObject()
    {
        var handler = new ObjectContentHandler();
        var client = new LmStudioClient("http://localhost:1234/v1", null, TimeSpan.FromSeconds(10), handler);

        var completion = await client.CompleteAsync(
            "vision-model",
            "system prompt",
            "user prompt",
            0,
            2000,
            TimeSpan.FromSeconds(10),
            CancellationToken.None);

        using var document = JsonDocument.Parse(completion.Content);
        Assert.AreEqual("Deed", document.RootElement.GetProperty("instrumentType").GetString());
        Assert.AreEqual("123", document.RootElement.GetProperty("bookNumber").GetString());
        Assert.AreEqual(50, completion.TotalTokens);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "choices": [
                        {
                          "message": {
                            "content": "{}"
                          }
                        }
                      ],
                      "usage": {
                        "prompt_tokens": 30,
                        "completion_tokens": 20,
                        "total_tokens": 50
                      }
                    }
                    """,
                    Encoding.UTF8,
                    "application/json")
            };
        }
    }

    private sealed class RetryThenSuccessHandler : HttpMessageHandler
    {
        public int AttemptCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            AttemptCount++;
            if (AttemptCount < 3)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent(
                        """
                        {
                          "error": {
                            "message": "temporary outage"
                          }
                        }
                        """,
                        Encoding.UTF8,
                        "application/json")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "choices": [
                        {
                          "message": {
                            "content": "{\"ok\":true}"
                          }
                        }
                      ],
                      "usage": {
                        "prompt_tokens": 30,
                        "completion_tokens": 20,
                        "total_tokens": 50
                      }
                    }
                    """,
                    Encoding.UTF8,
                    "application/json")
            });
        }
    }

    private sealed class ObjectContentHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "choices": [
                        {
                          "message": {
                            "content": {
                              "instrumentType": "Deed",
                              "bookNumber": "123"
                            }
                          }
                        }
                      ],
                      "usage": {
                        "prompt_tokens": 30,
                        "completion_tokens": 20,
                        "total_tokens": 50
                      }
                    }
                    """,
                    Encoding.UTF8,
                    "application/json")
            });
        }
    }
}
