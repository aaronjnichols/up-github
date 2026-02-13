using Microsoft.AspNetCore.SignalR;
using UnifiedPlatform.WebApi.Hubs.ViewModels;
using UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

namespace UnifiedPlatform.WebApi.Hubs;

public partial class MainHub
{
    #region Whiteboard Methods

    public async Task Whiteboard_JoinGroup(int boardId)
    {
        var groupName = $"whiteboard-{boardId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        var username = _currentUserService.GetCurrentUser();
        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_UserJoined", new WhiteboardUserEvent(
            boardId,
            username,
            Context.ConnectionId
        ));
    }

    public async Task Whiteboard_LeaveGroup(int boardId)
    {
        var groupName = $"whiteboard-{boardId}";
        var username = _currentUserService.GetCurrentUser();

        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_UserLeft", new WhiteboardUserEvent(
            boardId,
            username,
            Context.ConnectionId
        ));

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
    }

    public async Task Whiteboard_UpdateElement(int boardId, WhiteboardElementViewModel element)
    {
        var user = _currentUserService.GetCurrentUser();
        await _whiteboardService.UpdateElementAsync(boardId, element, user);

        var groupName = $"whiteboard-{boardId}";
        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_ElementUpdated", new WhiteboardElementEvent(
            boardId,
            element
        ));
    }

    public async Task Whiteboard_UpdateElementRealtime(int boardId, WhiteboardElementViewModel element)
    {
        var groupName = $"whiteboard-{boardId}";
        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_ElementUpdated", new WhiteboardElementEvent(
            boardId,
            element
        ));
    }

    public async Task Whiteboard_UpdateElements(int boardId, List<WhiteboardElementViewModel> elements)
    {
        var user = _currentUserService.GetCurrentUser();
        await _whiteboardService.UpdateElementsAsync(boardId, elements, user);
    }

    public async Task Whiteboard_DeleteElement(int boardId, string elementId)
    {
        var user = _currentUserService.GetCurrentUser();
        await _whiteboardService.DeleteElementAsync(boardId, elementId, user);

        var groupName = $"whiteboard-{boardId}";
        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_ElementDeleted", new WhiteboardElementDeletedEvent(
            boardId,
            elementId
        ));
    }

    public async Task Whiteboard_AddElement(int boardId, WhiteboardElementViewModel element)
    {
        var user = _currentUserService.GetCurrentUser();
        await _whiteboardService.AddElementAsync(boardId, element, user);

        var groupName = $"whiteboard-{boardId}";
        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_ElementAdded", new WhiteboardElementEvent(
            boardId,
            element
        ));
    }

    public async Task Whiteboard_UpdateCursor(int boardId, double x, double y)
    {
        var groupName = $"whiteboard-{boardId}";
        var username = _currentUserService.GetCurrentUser();

        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_CursorMoved", new WhiteboardCursorEvent(
            boardId,
            username,
            Context.ConnectionId,
            x,
            y
        ));
    }

    public async Task Whiteboard_UpdateViewport(int boardId, string viewportJson)
    {
        var user = _currentUserService.GetCurrentUser();
        await _whiteboardService.UpdateViewportAsync(boardId, viewportJson, user);

        var groupName = $"whiteboard-{boardId}";
        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_ViewportUpdated", new
        {
            BoardId = boardId,
            ViewportJson = viewportJson
        });
    }

    public async Task Whiteboard_UpdateName(int boardId, string name)
    {
        var user = _currentUserService.GetCurrentUser();
        await _whiteboardService.UpdateBoardNameAsync(boardId, name, user);

        var groupName = $"whiteboard-{boardId}";
        await Clients.OthersInGroup(groupName).SendAsync("Whiteboard_NameUpdated", new
        {
            BoardId = boardId,
            Name = name
        });
    }

    #endregion
}
