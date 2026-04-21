using Microsoft.AspNetCore.Http;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.Test.WebApi.Modules.TaskTracker.Endpoints;

[TestClass]
public class InternalMailboxEventsEndpointsTests
{
    private Mock<ITaskService> _taskService = null!;
    private Mock<ICommentService> _commentService = null!;
    private Mock<ITaskTrackerNotificationService> _notificationService = null!;

    [TestInitialize]
    public void Setup()
    {
        _taskService = new Mock<ITaskService>();
        _commentService = new Mock<ICommentService>();
        _notificationService = new Mock<ITaskTrackerNotificationService>();
    }

    [TestMethod]
    public async Task HandleMailboxEventAsync_WhenTaskCreatedRequestIsValid_ReturnsNoContent()
    {
        var request = new TaskTrackerMailboxEventRequest
        {
            EventType = TaskTrackerMailboxEventTypes.TaskCreated,
            ProjectId = 42,
            TaskId = 7,
            TriggeredBy = "Mailbox:shared@atwell.com"
        };
        var task = new TaskViewModel { Id = 7, ProjectId = 42, Title = "Created from email" };

        _taskService.Setup(service => service.GetTaskByIdAsync(7)).ReturnsAsync(task);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(InternalMailboxEventsEndpoints),
            "HandleMailboxEventAsync",
            request,
            _taskService.Object,
            _commentService.Object,
            _notificationService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status204NoContent, status.StatusCode);
        _notificationService.Verify(
            service => service.NotifyTaskCreatedAsync(42, task, "Mailbox:shared@atwell.com"),
            Times.Once);
    }

    [TestMethod]
    public async Task HandleMailboxEventAsync_WhenCommentCreatedRequestIsValid_ReturnsNoContent()
    {
        var request = new TaskTrackerMailboxEventRequest
        {
            EventType = TaskTrackerMailboxEventTypes.CommentCreated,
            ProjectId = 42,
            TaskId = 7,
            CommentId = 9,
            TriggeredBy = "Mailbox:shared@atwell.com"
        };
        var comment = new TaskCommentViewModel
        {
            Id = 9,
            TaskId = 7,
            Content = "Email reply",
            Author = new UserInfoViewModel { DisplayName = "Mailbox" }
        };

        _commentService.Setup(service => service.GetCommentByIdAsync(9)).ReturnsAsync(comment);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(InternalMailboxEventsEndpoints),
            "HandleMailboxEventAsync",
            request,
            _taskService.Object,
            _commentService.Object,
            _notificationService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status204NoContent, status.StatusCode);
        _notificationService.Verify(
            service => service.NotifyCommentCreatedAsync(42, 7, comment, "Mailbox:shared@atwell.com"),
            Times.Once);
    }

    [TestMethod]
    public async Task HandleMailboxEventAsync_WhenTaskIsMissing_ReturnsNotFound()
    {
        var request = new TaskTrackerMailboxEventRequest
        {
            EventType = TaskTrackerMailboxEventTypes.TaskCreated,
            ProjectId = 42,
            TaskId = 7,
            TriggeredBy = "Mailbox:shared@atwell.com"
        };

        _taskService.Setup(service => service.GetTaskByIdAsync(7)).ReturnsAsync((TaskViewModel?)null);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(InternalMailboxEventsEndpoints),
            "HandleMailboxEventAsync",
            request,
            _taskService.Object,
            _commentService.Object,
            _notificationService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
    }

    [TestMethod]
    public async Task HandleMailboxEventAsync_WhenCommentIsMissing_ReturnsNotFound()
    {
        var request = new TaskTrackerMailboxEventRequest
        {
            EventType = TaskTrackerMailboxEventTypes.CommentCreated,
            ProjectId = 42,
            TaskId = 7,
            CommentId = 9,
            TriggeredBy = "Mailbox:shared@atwell.com"
        };

        _commentService.Setup(service => service.GetCommentByIdAsync(9)).ReturnsAsync((TaskCommentViewModel?)null);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(InternalMailboxEventsEndpoints),
            "HandleMailboxEventAsync",
            request,
            _taskService.Object,
            _commentService.Object,
            _notificationService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
    }

    [TestMethod]
    public async Task HandleMailboxEventAsync_WhenEventTypeIsInvalid_ReturnsBadRequest()
    {
        var request = new TaskTrackerMailboxEventRequest
        {
            EventType = "UnknownEvent",
            ProjectId = 42,
            TaskId = 7,
            TriggeredBy = "Mailbox:shared@atwell.com"
        };

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(InternalMailboxEventsEndpoints),
            "HandleMailboxEventAsync",
            request,
            _taskService.Object,
            _commentService.Object,
            _notificationService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }
}
