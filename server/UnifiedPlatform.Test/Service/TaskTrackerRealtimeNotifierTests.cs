using System.Net;
using System.Text.Json;
using Moq;
using Moq.Protected;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Service.Services;

namespace UnifiedPlatform.Test.Service;

[TestClass]
public class TaskTrackerRealtimeNotifierTests
{
    [TestMethod]
    public async Task NotifyTaskCreatedAsync_SendsExpectedRouteHeaderAndPayload()
    {
        HttpMethod? capturedMethod = null;
        string? capturedUrl = null;
        string? capturedApiKey = null;
        string? capturedPayload = null;
        var notifier = CreateNotifier(async request =>
        {
            capturedMethod = request.Method;
            capturedUrl = request.RequestUri?.ToString();
            capturedApiKey = request.Headers.GetValues("X-Api-Key").Single();
            capturedPayload = await request.Content!.ReadAsStringAsync();
        });

        await notifier.NotifyTaskCreatedAsync(42, 7, "Mailbox:shared@atwell.com", CancellationToken.None);

        Assert.AreEqual(HttpMethod.Post, capturedMethod);
        Assert.AreEqual("https://localhost:7188/task-tracker/internal/mailbox-events", capturedUrl);
        Assert.AreEqual("test-api-key", capturedApiKey);

        var payload = ReadPayload(capturedPayload);
        Assert.AreEqual(TaskTrackerMailboxEventTypes.TaskCreated, payload.EventType);
        Assert.AreEqual(42, payload.ProjectId);
        Assert.AreEqual(7, payload.TaskId);
        Assert.IsNull(payload.CommentId);
        Assert.AreEqual("Mailbox:shared@atwell.com", payload.TriggeredBy);
    }

    [TestMethod]
    public async Task NotifyCommentCreatedAsync_SendsExpectedRouteHeaderAndPayload()
    {
        string? capturedPayload = null;
        var notifier = CreateNotifier(async request =>
        {
            capturedPayload = await request.Content!.ReadAsStringAsync();
        });

        await notifier.NotifyCommentCreatedAsync(42, 7, 9, "Mailbox:shared@atwell.com", CancellationToken.None);

        var payload = ReadPayload(capturedPayload);
        Assert.AreEqual(TaskTrackerMailboxEventTypes.CommentCreated, payload.EventType);
        Assert.AreEqual(42, payload.ProjectId);
        Assert.AreEqual(7, payload.TaskId);
        Assert.AreEqual(9, payload.CommentId);
        Assert.AreEqual("Mailbox:shared@atwell.com", payload.TriggeredBy);
    }

    private static TaskTrackerRealtimeNotifier CreateNotifier(Func<HttpRequestMessage, Task> onRequest)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (request, _) =>
            {
                await onRequest(request);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            });

        var configurationService = new Mock<IConfigurationService>();
        configurationService.SetupGet(service => service.TaskTrackerRealtimeConfig).Returns(new TaskTrackerRealtimeConfig
        {
            ApiKey = "test-api-key",
            WebApiBaseUrl = "https://localhost:7188",
            RequestTimeoutSeconds = 30
        });

        var httpClient = new HttpClient(handler.Object)
        {
            BaseAddress = new Uri("https://localhost:7188/")
        };

        return new TaskTrackerRealtimeNotifier(httpClient, configurationService.Object);
    }

    private static TaskTrackerMailboxEventRequest ReadPayload(string? payload)
    {
        return JsonSerializer.Deserialize<TaskTrackerMailboxEventRequest>(payload!, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
