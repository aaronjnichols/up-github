using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.Whiteboard.Services;

namespace UnifiedPlatform.WebApi.Hubs;

[Authorize]
public partial class MainHub : Hub
{
    private readonly IWhiteboardService _whiteboardService;
    private readonly ICurrentUserService _currentUserService;

    public MainHub(IWhiteboardService whiteboardService, ICurrentUserService currentUserService)
    {
        _whiteboardService = whiteboardService;
        _currentUserService = currentUserService;
    }

    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}
