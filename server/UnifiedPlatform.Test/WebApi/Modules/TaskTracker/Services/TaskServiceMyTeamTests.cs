using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.Test.WebApi.Modules.TaskTracker.Services;

[TestClass]
public class TaskServiceMyTeamTests
{
    private UnifiedPlatformDataContext _context = null!;
    private Mock<ICurrentUserService> _currentUserService = null!;
    private Mock<IUserService> _userService = null!;
    private Mock<IEntraUserService> _entraUserService = null!;
    private Mock<IVisionService> _visionService = null!;
    private Mock<ICustomFieldService> _customFieldService = null!;
    private Mock<ITaskListColumnService> _taskListColumnService = null!;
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
        _visionService = new Mock<IVisionService>();
        _customFieldService = new Mock<ICustomFieldService>();
        _taskListColumnService = new Mock<ITaskListColumnService>();
        _service = new TaskService(
            _context,
            _currentUserService.Object,
            _userService.Object,
            _entraUserService.Object,
            _visionService.Object,
            _customFieldService.Object,
            _taskListColumnService.Object);

        _currentUserService.Setup(x => x.GetCurrentUser()).Returns("DOMAIN\\manager");
        _taskListColumnService.Setup(x => x.GetTeamColumnsAsync()).ReturnsAsync(
        [
            new TaskListColumnViewModel
            {
                ColumnKey = "title",
                Label = "Title",
                ColumnType = "System",
                IsVisible = true,
                SortOrder = 1
            },
            new TaskListColumnViewModel
            {
                ColumnKey = "description",
                Label = "Description",
                ColumnType = "System",
                IsVisible = false,
                SortOrder = 2
            }
        ]);
        _customFieldService.Setup(x => x.GetTaskCustomFieldValuesAsync(It.IsAny<int>())).ReturnsAsync([]);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Dispose();
    }

    [TestMethod]
    public async Task GetMyTeamTasksAsync_WhenHierarchyOnlyContainsSelf_ReturnsEmpty()
    {
        _visionService.Setup(x => x.GetVisionUserFromUsername("DOMAIN\\manager")).ReturnsAsync(
            Result<VisionUser>.Success(new VisionUser
            {
                Username = "DOMAIN\\manager",
                Role = "Manager",
                EmployeeNumber = "100"
            }));
        _visionService.Setup(x => x.GetHierarchyForEmployeeNumber("100")).ReturnsAsync(
            Result<List<VisionEmployeeHierarchyEntry>>.Success(
            [
                CreateHierarchyEntry("100", 0)
            ]));

        var response = await _service.GetMyTeamTasksAsync();

        Assert.HasCount(0, response.TeamMembers);
        Assert.HasCount(0, response.Tasks);
        Assert.HasCount(1, response.VisibleColumns);
        _visionService.Verify(x => x.GetVisionUsersByEmployeeNumbers(It.IsAny<IEnumerable<string>>()), Times.Never);
    }

    [TestMethod]
    public async Task GetMyTeamTasksAsync_WhenHierarchyFails_Throws()
    {
        _visionService.Setup(x => x.GetVisionUserFromUsername("DOMAIN\\manager")).ReturnsAsync(
            Result<VisionUser>.Success(new VisionUser
            {
                Username = "DOMAIN\\manager",
                Role = "Manager",
                EmployeeNumber = "100"
            }));
        _visionService.Setup(x => x.GetHierarchyForEmployeeNumber("100")).ReturnsAsync(
            Result<List<VisionEmployeeHierarchyEntry>>.Failure(new Error("VISION_SERVICE_ERROR", "timeout")));

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.GetMyTeamTasksAsync());
    }

    [TestMethod]
    public async Task GetMyTeamTasksAsync_IncludesDirectAndIndirectReports_AndSortsByDueDate()
    {
        var now = DateTime.UtcNow.Date;
        SeedUsersAndTasks(now);
        _visionService.Setup(x => x.GetVisionUserFromUsername("DOMAIN\\manager")).ReturnsAsync(
            Result<VisionUser>.Success(new VisionUser
            {
                Username = "DOMAIN\\manager",
                Role = "Manager",
                EmployeeNumber = "100"
            }));
        _visionService.Setup(x => x.GetHierarchyForEmployeeNumber("100")).ReturnsAsync(
            Result<List<VisionEmployeeHierarchyEntry>>.Success(
            [
                CreateHierarchyEntry("100", 0),
                CreateHierarchyEntry("200", 1),
                CreateHierarchyEntry("300", 2)
            ]));
        _visionService.Setup(x => x.GetVisionUsersByEmployeeNumbers(It.IsAny<IEnumerable<string>>())).ReturnsAsync(
            Result<List<VisionUser>>.Success(
            [
                new VisionUser
                {
                    Username = "DOMAIN\\emp1",
                    Role = "Engineer",
                    EmployeeNumber = "200"
                },
                new VisionUser
                {
                    Username = "DOMAIN\\emp2",
                    Role = "Designer",
                    EmployeeNumber = "300"
                }
            ]));
        _userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\emp1")).ReturnsAsync(new UserDetails("emp1@atwell.com", "Employee One"));
        _userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\emp2")).ReturnsAsync(new UserDetails("emp2@atwell.com", "Employee Two"));

        var response = await _service.GetMyTeamTasksAsync();

        Assert.HasCount(2, response.TeamMembers);
        Assert.HasCount(2, response.Tasks);
        Assert.AreEqual("Task B", response.Tasks[0].Title);
        Assert.AreEqual("Task A", response.Tasks[1].Title);
        CollectionAssert.AreEquivalent(new[] { "emp1@atwell.com", "emp2@atwell.com" }, response.TeamMembers.Select(x => x.Email).ToArray());
    }

    [TestMethod]
    public async Task GetMyTeamTasksAsync_ExcludesUnresolvedTeamMembers()
    {
        var now = DateTime.UtcNow.Date;
        SeedUsersAndTasks(now);
        _visionService.Setup(x => x.GetVisionUserFromUsername("DOMAIN\\manager")).ReturnsAsync(
            Result<VisionUser>.Success(new VisionUser
            {
                Username = "DOMAIN\\manager",
                Role = "Manager",
                EmployeeNumber = "100"
            }));
        _visionService.Setup(x => x.GetHierarchyForEmployeeNumber("100")).ReturnsAsync(
            Result<List<VisionEmployeeHierarchyEntry>>.Success(
            [
                CreateHierarchyEntry("100", 0),
                CreateHierarchyEntry("200", 1),
                CreateHierarchyEntry("300", 2)
            ]));
        _visionService.Setup(x => x.GetVisionUsersByEmployeeNumbers(It.IsAny<IEnumerable<string>>())).ReturnsAsync(
            Result<List<VisionUser>>.Success(
            [
                new VisionUser
                {
                    Username = "DOMAIN\\emp1",
                    Role = "Engineer",
                    EmployeeNumber = "200"
                },
                new VisionUser
                {
                    Username = "DOMAIN\\emp2",
                    Role = "Designer",
                    EmployeeNumber = "300"
                }
            ]));
        _userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\emp1")).ReturnsAsync(new UserDetails("emp1@atwell.com", "Employee One"));
        _userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\emp2")).ReturnsAsync((UserDetails?)null);

        var response = await _service.GetMyTeamTasksAsync();

        Assert.HasCount(1, response.TeamMembers);
        Assert.AreEqual("emp1@atwell.com", response.TeamMembers[0].Email);
        Assert.HasCount(1, response.Tasks);
        Assert.AreEqual("Task A", response.Tasks[0].Title);
    }

    [TestMethod]
    public async Task GetMyTeamTasksAsync_ResolvesDomainQualifiedUsernames()
    {
        var now = DateTime.UtcNow.Date;
        SeedUsersAndTasks(now);
        _visionService.Setup(x => x.GetVisionUserFromUsername("DOMAIN\\manager")).ReturnsAsync(
            Result<VisionUser>.Success(new VisionUser
            {
                Username = "DOMAIN\\manager",
                Role = "Manager",
                EmployeeNumber = "100"
            }));
        _visionService.Setup(x => x.GetHierarchyForEmployeeNumber("100")).ReturnsAsync(
            Result<List<VisionEmployeeHierarchyEntry>>.Success(
            [
                CreateHierarchyEntry("100", 0),
                CreateHierarchyEntry("200", 1)
            ]));
        _visionService.Setup(x => x.GetVisionUsersByEmployeeNumbers(It.IsAny<IEnumerable<string>>())).ReturnsAsync(
            Result<List<VisionUser>>.Success(
            [
                new VisionUser
                {
                    Username = "DOMAIN\\emp1",
                    Role = "Engineer",
                    EmployeeNumber = "200"
                }
            ]));
        _userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\emp1")).ReturnsAsync((UserDetails?)null);
        _userService.Setup(x => x.GetUserDetailsAsync("emp1")).ReturnsAsync(new UserDetails("emp1@atwell.com", "Employee One"));

        var response = await _service.GetMyTeamTasksAsync();

        Assert.HasCount(1, response.TeamMembers);
        Assert.HasCount(1, response.Tasks);
        Assert.AreEqual("emp1@atwell.com", response.TeamMembers[0].Email);
        Assert.AreEqual("Task A", response.Tasks[0].Title);
    }

    [TestMethod]
    public async Task GetMyTeamTasksAsync_IncludesParentTaskWhenOnlySubTaskIsAssignedToTeam()
    {
        var now = DateTime.UtcNow.Date;
        var owner = CreateEntraUser(1, "owner@atwell.com", "Owner");
        var member1 = CreateEntraUser(2, "emp1@atwell.com", "Employee One");
        _context.TaskTrackerProjects.Add(CreateProject(1, "Project Alpha"));
        _context.EntraUsers.AddRange(owner, member1);
        _context.TaskTrackerTasks.AddRange(
            new TaskTrackerTask
            {
                Id = 10,
                ProjectId = 1,
                OwnerEntraUserId = owner.Id,
                Title = "Parent Task",
                Priority = "Medium",
                Status = "To Do",
                DueDate = now.AddDays(5),
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                CreatedBy = "seed",
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedBy = "seed",
                IsDeleted = false
            },
            new TaskTrackerTask
            {
                Id = 11,
                ProjectId = 1,
                OwnerEntraUserId = owner.Id,
                ParentTaskId = 10,
                Title = "Sub Task",
                Priority = "High",
                Status = "In Progress",
                DueDate = now.AddDays(1),
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                CreatedBy = "seed",
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedBy = "seed",
                IsDeleted = false
            });
        _context.TaskTrackerTaskAssignees.Add(CreateAssignee(1, 11, member1.Id));
        _context.SaveChanges();

        _visionService.Setup(x => x.GetVisionUserFromUsername("DOMAIN\\manager")).ReturnsAsync(
            Result<VisionUser>.Success(new VisionUser
            {
                Username = "DOMAIN\\manager",
                Role = "Manager",
                EmployeeNumber = "100"
            }));
        _visionService.Setup(x => x.GetHierarchyForEmployeeNumber("100")).ReturnsAsync(
            Result<List<VisionEmployeeHierarchyEntry>>.Success(
            [
                CreateHierarchyEntry("100", 0),
                CreateHierarchyEntry("200", 1)
            ]));
        _visionService.Setup(x => x.GetVisionUsersByEmployeeNumbers(It.IsAny<IEnumerable<string>>())).ReturnsAsync(
            Result<List<VisionUser>>.Success(
            [
                new VisionUser
                {
                    Username = "DOMAIN\\emp1",
                    Role = "Engineer",
                    EmployeeNumber = "200"
                }
            ]));
        _userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\emp1")).ReturnsAsync(new UserDetails("emp1@atwell.com", "Employee One"));

        var response = await _service.GetMyTeamTasksAsync();

        Assert.HasCount(2, response.Tasks);
        var parent = response.Tasks.Single(x => x.Id == 10);
        var subTask = response.Tasks.Single(x => x.Id == 11);
        Assert.AreEqual("Parent Task", parent.Title);
        Assert.AreEqual("Sub Task", subTask.Title);
        Assert.AreEqual(10, subTask.ParentTaskId);
        Assert.AreEqual("Parent Task", subTask.ParentTaskTitle);
    }

    private void SeedUsersAndTasks(DateTime now)
    {
        var owner = CreateEntraUser(1, "owner@atwell.com", "Owner");
        var member1 = CreateEntraUser(2, "emp1@atwell.com", "Employee One");
        var member2 = CreateEntraUser(3, "emp2@atwell.com", "Employee Two");
        var outsider = CreateEntraUser(4, "other@atwell.com", "Other User");
        _context.TaskTrackerProjects.Add(CreateProject(1, "Project Alpha"));
        _context.EntraUsers.AddRange(owner, member1, member2, outsider);
        _context.TaskTrackerTasks.AddRange(
            new TaskTrackerTask
            {
                Id = 1,
                ProjectId = 1,
                OwnerEntraUserId = owner.Id,
                Title = "Task A",
                Priority = "Medium",
                Status = "To Do",
                DueDate = now.AddDays(3),
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                CreatedBy = "seed",
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedBy = "seed",
                IsDeleted = false
            },
            new TaskTrackerTask
            {
                Id = 2,
                ProjectId = 1,
                OwnerEntraUserId = owner.Id,
                Title = "Task B",
                Priority = "High",
                Status = "In Progress",
                DueDate = now.AddDays(1),
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                CreatedBy = "seed",
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedBy = "seed",
                IsDeleted = false
            },
            new TaskTrackerTask
            {
                Id = 3,
                ProjectId = 1,
                OwnerEntraUserId = owner.Id,
                Title = "Task C",
                Priority = "Low",
                Status = "To Do",
                DueDate = now.AddDays(2),
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                CreatedBy = "seed",
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedBy = "seed",
                IsDeleted = false
            });
        _context.TaskTrackerTaskAssignees.AddRange(
            CreateAssignee(1, 1, member1.Id),
            CreateAssignee(2, 2, member2.Id),
            CreateAssignee(3, 3, outsider.Id));
        _context.SaveChanges();
    }

    private static TaskTrackerProject CreateProject(int id, string name)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new TaskTrackerProject
        {
            Id = id,
            Name = name,
            Description = null,
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false,
            SubTasksEnabled = true,
            SubTaskAssigneesEnabled = true
        };
    }

    private static EntraUser CreateEntraUser(int id, string email, string displayName)
    {
        return new EntraUser
        {
            Id = id,
            EntraId = $"entra-{id}",
            Email = email,
            DisplayName = displayName,
            LastSyncedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CreatedBy = "seed",
            ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }

    private static TaskTrackerTaskAssignee CreateAssignee(int id, int taskId, int entraUserId)
    {
        return new TaskTrackerTaskAssignee
        {
            Id = id,
            TaskId = taskId,
            EntraUserId = entraUserId,
            CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CreatedBy = "seed",
            ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }

    private static VisionEmployeeHierarchyEntry CreateHierarchyEntry(string employeeNumber, int hierarchyLevel)
    {
        return new VisionEmployeeHierarchyEntry
        {
            EmployeeNumber = employeeNumber,
            FirstName = "First",
            LastName = "Last",
            HomeCompany = "ATW",
            Email = "first.last@test.com",
            SupervisorEmployeeNumber = "100",
            SupervisorFirstName = "Manager",
            SupervisorLastName = "User",
            HierarchyLevel = hierarchyLevel
        };
    }
}
