using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.Test.WebApi.Modules.TaskTracker.Services;

[TestClass]
public class TaskServiceHistoryTests
{
    private UnifiedPlatformDataContext _context = null!;
    private Mock<ICurrentUserService> _currentUserService = null!;
    private Mock<IUserService> _userService = null!;
    private Mock<IEntraUserService> _entraUserService = null!;
    private Mock<IFileService> _fileService = null!;
    private Mock<IVisionService> _visionService = null!;
    private Mock<ICustomFieldService> _customFieldService = null!;
    private Mock<ITaskListColumnService> _taskListColumnService = null!;
    private Mock<ITaskAssignmentEmailService> _taskAssignmentEmailService = null!;
    private TaskService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new UnifiedPlatformDataContext(options);
        _currentUserService = new Mock<ICurrentUserService>();
        _userService = new Mock<IUserService>();
        _entraUserService = new Mock<IEntraUserService>();
        _fileService = new Mock<IFileService>();
        _visionService = new Mock<IVisionService>();
        _customFieldService = new Mock<ICustomFieldService>();
        _taskListColumnService = new Mock<ITaskListColumnService>();
        _taskAssignmentEmailService = new Mock<ITaskAssignmentEmailService>();
        _service = new TaskService(
            _context,
            _currentUserService.Object,
            _userService.Object,
            _entraUserService.Object,
            _fileService.Object,
            _visionService.Object,
            _customFieldService.Object,
            _taskListColumnService.Object,
            _taskAssignmentEmailService.Object);

        _currentUserService.Setup(x => x.GetCurrentUser()).Returns("DOMAIN\\owner");
        _currentUserService.Setup(x => x.GetCurrentUserId()).Returns("owner-entra-id");
        _userService.Setup(x => x.GetUserIdAsync("DOMAIN\\owner")).ReturnsAsync("owner-entra-id");
        _userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\owner"))
            .ReturnsAsync(new UserDetails("owner@atwell.com", "Owner User"));
        _entraUserService
            .Setup(x => x.GetOrCreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string entraId, string email, string displayName, CancellationToken _) =>
            {
                var existing = _context.EntraUsers.FirstOrDefault(user => user.EntraId == entraId || user.Email == email);
                return existing ?? CreateEntraUser(_context.EntraUsers.Count() + 1, entraId, email, displayName);
            });
        _customFieldService.Setup(x => x.GetTaskCustomFieldValuesAsync(It.IsAny<int>())).ReturnsAsync([]);
        _customFieldService.Setup(x => x.GetProjectCustomFieldsAsync(It.IsAny<int>())).ReturnsAsync([]);
        _customFieldService.Setup(x => x.GetPersonalCustomFieldsAsync()).ReturnsAsync([]);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Dispose();
    }

    [TestMethod]
    public async Task UpdateTaskAsync_WhenParentChanges_RecordsAttachMoveAndDetachHistory()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var project = CreateProject(1, subTaskAssigneesEnabled: true);
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        _context.TaskTrackerProjects.Add(project);
        _context.EntraUsers.Add(owner);
        _context.TaskTrackerProjectMembers.Add(CreateMember(1, project.Id, owner.Id, "Admin"));
        _context.TaskTrackerTasks.AddRange(
            CreateTask(10, project.Id, owner.Id, "Parent A", now),
            CreateTask(11, project.Id, owner.Id, "Parent B", now),
            CreateTask(12, project.Id, owner.Id, "Child", now));
        await _context.SaveChangesAsync();

        await _service.UpdateTaskAsync(12, CreateTaskModel(12, project.Id, "Child", parentTaskId: 10));
        await _service.UpdateTaskAsync(12, CreateTaskModel(12, project.Id, "Child", parentTaskId: 11));
        await _service.UpdateTaskAsync(12, CreateTaskModel(12, project.Id, "Child", parentTaskId: null));

        var history = await _context.TaskTrackerTaskHistories
            .Where(item => item.TaskId == 12 && item.Field == "ParentTaskId")
            .OrderBy(item => item.Id)
            .ToListAsync();

        Assert.AreEqual(3, history.Count);
        Assert.IsNull(history[0].OldValue);
        Assert.AreEqual("Parent A", history[0].NewValue);
        Assert.AreEqual("Parent A", history[1].OldValue);
        Assert.AreEqual("Parent B", history[1].NewValue);
        Assert.AreEqual("Parent B", history[2].OldValue);
        Assert.IsNull(history[2].NewValue);
    }

    [TestMethod]
    public async Task UpdateTaskAsync_WhenParentAssigneesSyncToChildren_RecordsChildHistory()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var project = CreateProject(1, subTaskAssigneesEnabled: false);
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        var firstAssignee = CreateEntraUser(2, "assignee-a-id", "assignee-a@atwell.com", "Assignee A");
        var secondAssignee = CreateEntraUser(3, "assignee-b-id", "assignee-b@atwell.com", "Assignee B");
        _context.TaskTrackerProjects.Add(project);
        _context.EntraUsers.AddRange(owner, firstAssignee, secondAssignee);
        _context.TaskTrackerProjectMembers.AddRange(
            CreateMember(1, project.Id, owner.Id, "Admin"),
            CreateMember(2, project.Id, firstAssignee.Id, "User"),
            CreateMember(3, project.Id, secondAssignee.Id, "User"));
        _context.TaskTrackerTasks.AddRange(
            CreateTask(100, project.Id, owner.Id, "Parent", now),
            CreateTask(101, project.Id, owner.Id, "Child", now, parentTaskId: 100));
        _context.TaskTrackerTaskAssignees.AddRange(
            CreateAssignee(1, 100, firstAssignee.Id),
            CreateAssignee(2, 101, firstAssignee.Id));
        await _context.SaveChangesAsync();

        await _service.UpdateTaskAsync(
            100,
            CreateTaskModel(
                100,
                project.Id,
                "Parent",
                assignees:
                [
                    new TaskAssigneeViewModel
                    {
                        User = new UserInfoViewModel
                        {
                            Id = secondAssignee.EntraId,
                            Email = secondAssignee.Email,
                            DisplayName = secondAssignee.DisplayName
                        }
                    }
                ]));

        var childHistory = await _context.TaskTrackerTaskHistories
            .Where(item => item.TaskId == 101)
            .OrderBy(item => item.Id)
            .ToListAsync();
        var childAssignees = await _context.TaskTrackerTaskAssignees
            .Where(item => item.TaskId == 101)
            .ToListAsync();

        Assert.AreEqual(2, childHistory.Count);
        Assert.AreEqual("RemoveAssignee", childHistory[0].ChangeType);
        Assert.AreEqual("assignee-a@atwell.com", childHistory[0].OldValue);
        Assert.AreEqual("AddAssignee", childHistory[1].ChangeType);
        Assert.AreEqual("assignee-b@atwell.com", childHistory[1].NewValue);
        Assert.AreEqual(1, childAssignees.Count);
        Assert.AreEqual(secondAssignee.Id, childAssignees[0].EntraUserId);
    }

    [TestMethod]
    public async Task ReorderTasksAsync_WhenMovedTaskProvided_RecordsSingleReorderHistory()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var project = CreateProject(1, subTaskAssigneesEnabled: true);
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        _context.TaskTrackerProjects.Add(project);
        _context.EntraUsers.Add(owner);
        _context.TaskTrackerProjectMembers.Add(CreateMember(1, project.Id, owner.Id, "Admin"));
        _context.TaskTrackerTasks.AddRange(
            CreateTask(201, project.Id, owner.Id, "Task 1", now, orderIndex: 0),
            CreateTask(202, project.Id, owner.Id, "Task 2", now, orderIndex: 1),
            CreateTask(203, project.Id, owner.Id, "Task 3", now, orderIndex: 2));
        await _context.SaveChangesAsync();

        await _service.ReorderTasksAsync(
            [
                new TaskOrderItem { TaskId = 203, OrderIndex = 0 },
                new TaskOrderItem { TaskId = 201, OrderIndex = 1 },
                new TaskOrderItem { TaskId = 202, OrderIndex = 2 }
            ],
            203);

        var history = await _context.TaskTrackerTaskHistories.OrderBy(item => item.Id).ToListAsync();

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual(203, history[0].TaskId);
        Assert.AreEqual("Reordered", history[0].ChangeType);
        Assert.AreEqual("2", history[0].OldValue);
        Assert.AreEqual("0", history[0].NewValue);
    }

    private static TaskViewModel CreateTaskModel(
        int id,
        int projectId,
        string title,
        int? parentTaskId = null,
        List<TaskAssigneeViewModel>? assignees = null)
    {
        return new TaskViewModel
        {
            Id = id,
            ProjectId = projectId,
            Title = title,
            Priority = "Medium",
            Status = "To Do",
            ParentTaskId = parentTaskId,
            Assignees = assignees ?? [],
            Tags = [],
            CustomFieldValues = []
        };
    }

    private static TaskTrackerProject CreateProject(int id, bool subTaskAssigneesEnabled)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new TaskTrackerProject
        {
            Id = id,
            Name = $"Project {id}",
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false,
            SubTasksEnabled = true,
            SubTaskAssigneesEnabled = subTaskAssigneesEnabled
        };
    }

    private static TaskTrackerProjectMember CreateMember(int id, int projectId, int entraUserId, string role)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new TaskTrackerProjectMember
        {
            Id = id,
            ProjectId = projectId,
            EntraUserId = entraUserId,
            Role = role,
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }

    private static TaskTrackerTask CreateTask(
        int id,
        int projectId,
        int ownerEntraUserId,
        string title,
        long now,
        int? parentTaskId = null,
        int? orderIndex = null)
    {
        return new TaskTrackerTask
        {
            Id = id,
            ProjectId = projectId,
            OwnerEntraUserId = ownerEntraUserId,
            Title = title,
            Priority = "Medium",
            Status = "To Do",
            ParentTaskId = parentTaskId,
            OrderIndex = orderIndex,
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }

    private static TaskTrackerTaskAssignee CreateAssignee(int id, int taskId, int entraUserId)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new TaskTrackerTaskAssignee
        {
            Id = id,
            TaskId = taskId,
            EntraUserId = entraUserId,
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }

    private static EntraUser CreateEntraUser(int id, string entraId, string email, string displayName)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new EntraUser
        {
            Id = id,
            EntraId = entraId,
            Email = email,
            DisplayName = displayName,
            UserPrincipalName = email,
            LastSyncedUtc = now,
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }
}
