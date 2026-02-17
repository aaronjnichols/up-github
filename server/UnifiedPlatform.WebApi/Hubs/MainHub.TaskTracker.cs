using Microsoft.AspNetCore.SignalR;

namespace UnifiedPlatform.WebApi.Hubs;

public partial class MainHub
{
    #region TaskTracker Methods

    public async Task TaskTracker_JoinHome()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "tasktracker-home");
    }

    public async Task TaskTracker_LeaveHome()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "tasktracker-home");
    }

    public async Task TaskTracker_JoinAllProjects(List<int> projectIds)
    {
        foreach (var projectId in projectIds)
        {
            var groupName = $"tasktracker-project-{projectId}";
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        }
    }

    public async Task TaskTracker_LeaveAllProjects(List<int> projectIds)
    {
        foreach (var projectId in projectIds)
        {
            var groupName = $"tasktracker-project-{projectId}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        }
    }

    public async Task TaskTracker_JoinGroup(int projectId)
    {
        var groupName = $"tasktracker-project-{projectId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        var username = _currentUserService.GetCurrentUser();
        await Clients.OthersInGroup(groupName).SendAsync("TaskTracker_UserJoined", new
        {
            ProjectId = projectId,
            Username = username,
            ConnectionId = Context.ConnectionId
        });
    }

    public async Task TaskTracker_LeaveGroup(int projectId)
    {
        var groupName = $"tasktracker-project-{projectId}";
        var username = _currentUserService.GetCurrentUser();

        await Clients.OthersInGroup(groupName).SendAsync("TaskTracker_UserLeft", new
        {
            ProjectId = projectId,
            Username = username,
            ConnectionId = Context.ConnectionId
        });

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
    }

    public async Task TaskTracker_StartEditingTask(int projectId, int taskId)
    {
        var groupName = $"tasktracker-project-{projectId}";
        var username = _currentUserService.GetCurrentUser();

        await Clients.OthersInGroup(groupName).SendAsync("TaskTracker_UserStartedEditing", new
        {
            ProjectId = projectId,
            TaskId = taskId,
            Username = username,
            ConnectionId = Context.ConnectionId
        });
    }

    public async Task TaskTracker_StopEditingTask(int projectId, int taskId)
    {
        var groupName = $"tasktracker-project-{projectId}";
        var username = _currentUserService.GetCurrentUser();

        await Clients.OthersInGroup(groupName).SendAsync("TaskTracker_UserStoppedEditing", new
        {
            ProjectId = projectId,
            TaskId = taskId,
            Username = username,
            ConnectionId = Context.ConnectionId
        });
    }

    #endregion
}
