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
public class TaskServiceRequestorTests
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
    public async Task Setup()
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
        _userService.Setup(x => x.GetUserDetailsAsync("DOMAIN\\owner"))
            .ReturnsAsync(new UserDetails("owner@atwell.com", "Owner User"));

        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        var requestor = CreateEntraUser(2, "requestor-entra-id", "requestor@atwell.com", "Requestor User");
        _context.EntraUsers.AddRange(owner, requestor);
        await _context.SaveChangesAsync();

        _entraUserService.Setup(x => x.GetOrCreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string entraId, string email, string displayName, CancellationToken _) =>
            {
                var existingUser = _context.EntraUsers.FirstOrDefault(x => x.EntraId == entraId || x.Email == email);
                return existingUser ?? CreateEntraUser(99, entraId, email, displayName);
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
    public async Task CreateTaskAsync_WhenRequestorSelected_StoresRequestorUserAndEmail()
    {
        var createdTask = await _service.CreateTaskAsync(new TaskViewModel
        {
            Title = "Task with requestor",
            Priority = "Medium",
            Status = "To Do",
            Requestor = new UserInfoViewModel
            {
                Id = "requestor-entra-id",
                Email = "requestor@atwell.com",
                DisplayName = "Requestor User"
            }
        });

        var savedTask = await _context.TaskTrackerTasks.SingleAsync(x => x.Id == createdTask.Id);

        Assert.AreEqual(2, savedTask.RequestorEntraUserId);
        Assert.AreEqual("requestor@atwell.com", savedTask.RequestorEmail);
        Assert.IsNotNull(createdTask.Requestor);
        Assert.AreEqual("requestor@atwell.com", createdTask.RequestorEmail);
    }

    [TestMethod]
    public async Task CreateTaskAsync_WhenRequestorEmailOnly_StoresEmailWithoutUser()
    {
        var createdTask = await _service.CreateTaskAsync(new TaskViewModel
        {
            Title = "Task with external requestor",
            Priority = "Medium",
            Status = "To Do",
            Requestor = null,
            RequestorEmail = "external@example.com"
        });

        var savedTask = await _context.TaskTrackerTasks.SingleAsync(x => x.Id == createdTask.Id);

        Assert.IsNull(savedTask.RequestorEntraUserId);
        Assert.AreEqual("external@example.com", savedTask.RequestorEmail);
        Assert.IsNull(createdTask.Requestor);
        Assert.AreEqual("external@example.com", createdTask.RequestorEmail);
    }

    [TestMethod]
    public async Task UpdateTaskAsync_WhenRequestorCleared_RemovesStoredRequestorValues()
    {
        _context.TaskTrackerTasks.Add(new TaskTrackerTask
        {
            Id = 40,
            OwnerEntraUserId = 1,
            RequestorEntraUserId = 2,
            RequestorEmail = "requestor@atwell.com",
            Title = "Existing task",
            Priority = "Medium",
            Status = "To Do",
            CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CreatedBy = "seed",
            ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ModifiedBy = "seed",
            IsDeleted = false
        });
        await _context.SaveChangesAsync();

        var updatedTask = await _service.UpdateTaskAsync(40, new TaskViewModel
        {
            Id = 40,
            Title = "Existing task",
            Priority = "Medium",
            Status = "To Do",
            Requestor = null,
            RequestorEmail = null
        });

        var savedTask = await _context.TaskTrackerTasks.SingleAsync(x => x.Id == 40);

        Assert.IsNull(savedTask.RequestorEntraUserId);
        Assert.IsNull(savedTask.RequestorEmail);
        Assert.IsNull(updatedTask?.Requestor);
        Assert.IsNull(updatedTask?.RequestorEmail);
    }

    [TestMethod]
    public async Task GetTaskByIdAsync_WhenTaskHasRequestor_ReturnsHydratedRequestor()
    {
        _context.TaskTrackerTasks.Add(new TaskTrackerTask
        {
            Id = 41,
            OwnerEntraUserId = 1,
            RequestorEntraUserId = 2,
            RequestorEmail = "requestor@atwell.com",
            Title = "Existing task",
            Priority = "Medium",
            Status = "To Do",
            CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CreatedBy = "seed",
            ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ModifiedBy = "seed",
            IsDeleted = false
        });
        await _context.SaveChangesAsync();

        var task = await _service.GetTaskByIdAsync(41);

        Assert.IsNotNull(task?.Requestor);
        Assert.AreEqual("requestor-entra-id", task?.Requestor?.Id);
        Assert.AreEqual("requestor@atwell.com", task?.RequestorEmail);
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
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            LastSyncedUtc = now,
            IsDeleted = false
        };
    }
}
