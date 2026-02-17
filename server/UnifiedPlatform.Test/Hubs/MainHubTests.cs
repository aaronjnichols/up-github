using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Moq;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Hubs;
using UnifiedPlatform.WebApi.Modules.Whiteboard.Services;

namespace UnifiedPlatform.Test.Hubs;

[TestClass]
public class MainHubTests
{
    private MainHub _hub = null!;
    private Mock<IHubCallerClients> _mockClients = null!;
    private Mock<IGroupManager> _mockGroups = null!;
    private Mock<HubCallerContext> _mockContext = null!;
    private Mock<IWhiteboardService> _mockWhiteboardService = null!;
    private Mock<ICurrentUserService> _mockCurrentUserService = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockClients = new Mock<IHubCallerClients>();
        _mockGroups = new Mock<IGroupManager>();
        _mockContext = new Mock<HubCallerContext>();
        _mockWhiteboardService = new Mock<IWhiteboardService>();
        _mockCurrentUserService = new Mock<ICurrentUserService>();

        _mockCurrentUserService.Setup(s => s.GetCurrentUser()).Returns("testuser");

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, "DOMAIN\\testuser")
        }, "test");
        var principal = new ClaimsPrincipal(identity);

        _mockContext.Setup(c => c.User).Returns(principal);
        _mockContext.Setup(c => c.ConnectionId).Returns("test-connection-id");

        _hub = new MainHub(_mockWhiteboardService.Object, _mockCurrentUserService.Object)
        {
            Clients = _mockClients.Object,
            Groups = _mockGroups.Object,
            Context = _mockContext.Object
        };
    }

    [TestMethod]
    public async Task Whiteboard_JoinGroup_AddsToGroup()
    {
        var boardId = 1;
        var mockClientProxy = new Mock<IClientProxy>();
        _mockClients.Setup(c => c.OthersInGroup($"whiteboard-{boardId}")).Returns(mockClientProxy.Object);

        await _hub.Whiteboard_JoinGroup(boardId);

        _mockGroups.Verify(g => g.AddToGroupAsync(
            "test-connection-id",
            $"whiteboard-{boardId}",
            default), Times.Once);
    }

    [TestMethod]
    public async Task Whiteboard_LeaveGroup_RemovesFromGroup()
    {
        var boardId = 1;
        var mockClientProxy = new Mock<IClientProxy>();
        _mockClients.Setup(c => c.OthersInGroup($"whiteboard-{boardId}")).Returns(mockClientProxy.Object);

        await _hub.Whiteboard_LeaveGroup(boardId);

        _mockGroups.Verify(g => g.RemoveFromGroupAsync(
            "test-connection-id",
            $"whiteboard-{boardId}",
            default), Times.Once);
    }
}
