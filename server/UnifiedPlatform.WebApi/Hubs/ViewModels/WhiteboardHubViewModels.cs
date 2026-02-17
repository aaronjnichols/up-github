using UnifiedPlatform.WebApi.Modules.Whiteboard.ViewModels;

namespace UnifiedPlatform.WebApi.Hubs.ViewModels;

public record WhiteboardUserEvent(int BoardId, string Username, string ConnectionId);

public record WhiteboardElementEvent(int BoardId, WhiteboardElementViewModel Element);

public record WhiteboardElementDeletedEvent(int BoardId, string ElementId);

public record WhiteboardCursorEvent(int BoardId, string Username, string ConnectionId, double X, double Y);
