using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Configuration;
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
public class TaskServiceAssignmentEmailTests
{
    private UnifiedPlatformDataContext _context = null!;
    private Mock<ICurrentUserService> _currentUserService = null!;
    private Mock<IUserService> _userService = null!;
    private Mock<IEntraUserService> _entraUserService = null!;
    private Mock<IFileService> _fileService = null!;
    private Mock<IVisionService> _visionService = null!;
    private Mock<ICustomFieldService> _customFieldService = null!;
    private Mock<ITaskListColumnService> _taskListColumnService = null!;
    private Mock<IConfigurationService> _configurationService = null!;
    private Mock<INotificationQueueService> _notificationQueueService = null!;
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
        _configurationService = new Mock<IConfigurationService>();
        _notificationQueueService = new Mock<INotificationQueueService>();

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
                if (existing != null)
                {
                    return existing;
                }

                var created = CreateEntraUser(_context.EntraUsers.Count() + 1, entraId, email, displayName);
                _context.EntraUsers.Add(created);
                _context.SaveChanges();
                return created;
            });

        _configurationService.SetupGet(x => x.NotificationConfig).Returns(new NotificationConfig
        {
            ClientAppUrl = "https://portal.atwell.com",
            InAppSenderIdentifier = "system",
            SystemSenderEmail = "portal@atwell.com"
        });

        _customFieldService.Setup(x => x.GetTaskCustomFieldValuesAsync(It.IsAny<int>())).ReturnsAsync([]);
        _customFieldService.Setup(x => x.GetProjectCustomFieldsAsync(It.IsAny<int>())).ReturnsAsync([]);
        _customFieldService.Setup(x => x.GetPersonalCustomFieldsAsync()).ReturnsAsync([]);

        var assignmentEmailService = new TaskAssignmentEmailService(
            _context,
            _configurationService.Object,
            _notificationQueueService.Object);

        _service = new TaskService(
            _context,
            _currentUserService.Object,
            _userService.Object,
            _entraUserService.Object,
            _fileService.Object,
            _visionService.Object,
            _customFieldService.Object,
            _taskListColumnService.Object,
            assignmentEmailService);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Dispose();
    }

    [TestMethod]
    public async Task CreateTaskAsync_WhenProjectAssigneeAdded_QueuesEmailByDefault()
    {
        await SeedProjectAsync();

        await _service.CreateTaskAsync(new TaskViewModel
        {
            ProjectId = 1,
            Title = "Assigned task",
            Priority = "Medium",
            Status = "To Do",
            Assignees =
            [
                CreateAssigneeViewModel("assignee-entra-id", "assignee@atwell.com", "Assignee User")
            ],
            Tags = [],
            CustomFieldValues = []
        });

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            "portal@atwell.com",
            It.Is<string>(subject => subject.Contains("Assigned to task")),
            It.Is<string>(body => body.Contains("/task-tracker/projects/1/tasks/") && body.Contains("Project Alpha")),
            It.Is<List<string>>(recipients => recipients.SequenceEqual(new[] { "assignee@atwell.com" })),
            true,
            null,
            NotificationPriority.Normal,
            null), Times.Once);
    }

    [TestMethod]
    public async Task UpdateTaskAsync_WhenNewAssigneeAdded_QueuesEmail()
    {
        await SeedProjectAsync(includeAssignedTask: true);

        await _service.UpdateTaskAsync(
            10,
            new TaskViewModel
            {
                Id = 10,
                ProjectId = 1,
                Title = "Existing task",
                Priority = "Medium",
                Status = "To Do",
                Assignees =
                [
                    CreateAssigneeViewModel("existing-entra-id", "existing@atwell.com", "Existing User"),
                    CreateAssigneeViewModel("assignee-entra-id", "assignee@atwell.com", "Assignee User")
                ],
                Tags = [],
                CustomFieldValues = []
            });

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            "portal@atwell.com",
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.Is<List<string>>(recipients => recipients.SequenceEqual(new[] { "assignee@atwell.com" })),
            true,
            null,
            NotificationPriority.Normal,
            null), Times.Once);
    }

    [TestMethod]
    public async Task AddAssigneesAsync_WhenUserAddedDirectly_QueuesEmail()
    {
        await SeedProjectAsync(includeAssignedTask: true);

        await _service.AddAssigneesAsync(10,
        [
            CreateAssigneeViewModel("assignee-entra-id", "assignee@atwell.com", "Assignee User")
        ]);

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            "portal@atwell.com",
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.Is<List<string>>(recipients => recipients.SequenceEqual(new[] { "assignee@atwell.com" })),
            true,
            null,
            NotificationPriority.Normal,
            null), Times.Once);
    }

    [TestMethod]
    public async Task UpdateTaskAsync_WhenAssigneeAlreadyPresent_DoesNotQueueEmail()
    {
        await SeedProjectAsync(includeAssignedTask: true, includeRecipientAssignee: true);

        await _service.UpdateTaskAsync(
            10,
            new TaskViewModel
            {
                Id = 10,
                ProjectId = 1,
                Title = "Existing task updated",
                Priority = "Medium",
                Status = "To Do",
                Assignees =
                [
                    CreateAssigneeViewModel("existing-entra-id", "existing@atwell.com", "Existing User"),
                    CreateAssigneeViewModel("assignee-entra-id", "assignee@atwell.com", "Assignee User")
                ],
                Tags = [],
                CustomFieldValues = []
            });

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<List<string>>(),
            It.IsAny<bool>(),
            It.IsAny<long?>(),
            It.IsAny<NotificationPriority>(),
            It.IsAny<List<int>?>()), Times.Never);
    }

    [TestMethod]
    public async Task UpdateTaskAsync_WhenNoNewAssigneeAdded_DoesNotQueueEmail()
    {
        await SeedProjectAsync(includeAssignedTask: true);

        await _service.UpdateTaskAsync(
            10,
            new TaskViewModel
            {
                Id = 10,
                ProjectId = 1,
                Title = "Renamed task",
                Priority = "High",
                Status = "To Do",
                Assignees =
                [
                    CreateAssigneeViewModel("existing-entra-id", "existing@atwell.com", "Existing User")
                ],
                Tags = [],
                CustomFieldValues = []
            });

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<List<string>>(),
            It.IsAny<bool>(),
            It.IsAny<long?>(),
            It.IsAny<NotificationPriority>(),
            It.IsAny<List<int>?>()), Times.Never);
    }

    [TestMethod]
    public async Task CreateTaskAsync_WhenPersonalTask_DoesNotQueueEmail()
    {
        await SeedOwnerOnlyAsync();

        await _service.CreateTaskAsync(new TaskViewModel
        {
            Title = "Personal task",
            Priority = "Medium",
            Status = "To Do",
            Assignees =
            [
                CreateAssigneeViewModel("assignee-entra-id", "assignee@atwell.com", "Assignee User")
            ],
            Tags = [],
            CustomFieldValues = []
        });

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<List<string>>(),
            It.IsAny<bool>(),
            It.IsAny<long?>(),
            It.IsAny<NotificationPriority>(),
            It.IsAny<List<int>?>()), Times.Never);
    }

    [TestMethod]
    public async Task CreateTaskAsync_WhenPreferenceDisabled_DoesNotQueueEmail()
    {
        await SeedProjectAsync(includeDisabledPreference: true);

        await _service.CreateTaskAsync(new TaskViewModel
        {
            ProjectId = 1,
            Title = "Assigned task",
            Priority = "Medium",
            Status = "To Do",
            Assignees =
            [
                CreateAssigneeViewModel("assignee-entra-id", "assignee@atwell.com", "Assignee User")
            ],
            Tags = [],
            CustomFieldValues = []
        });

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<List<string>>(),
            It.IsAny<bool>(),
            It.IsAny<long?>(),
            It.IsAny<NotificationPriority>(),
            It.IsAny<List<int>?>()), Times.Never);
    }

    [TestMethod]
    public async Task RemoveAssigneeAsync_DoesNotQueueEmail()
    {
        await SeedProjectAsync(includeAssignedTask: true);

        await _service.RemoveAssigneeAsync(10, "existing@atwell.com");

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<List<string>>(),
            It.IsAny<bool>(),
            It.IsAny<long?>(),
            It.IsAny<NotificationPriority>(),
            It.IsAny<List<int>?>()), Times.Never);
    }

    [TestMethod]
    public async Task CreateTaskAsync_WhenSelfAssigned_DoesNotQueueEmail()
    {
        await SeedProjectAsync();

        await _service.CreateTaskAsync(new TaskViewModel
        {
            ProjectId = 1,
            Title = "Owner task",
            Priority = "Medium",
            Status = "To Do",
            Assignees =
            [
                CreateAssigneeViewModel("owner-entra-id", "owner@atwell.com", "Owner User")
            ],
            Tags = [],
            CustomFieldValues = []
        });

        _notificationQueueService.Verify(x => x.QueueEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<List<string>>(),
            It.IsAny<bool>(),
            It.IsAny<long?>(),
            It.IsAny<NotificationPriority>(),
            It.IsAny<List<int>?>()), Times.Never);
    }

    private async Task SeedProjectAsync(
        bool includeAssignedTask = false,
        bool includeRecipientAssignee = false,
        bool includeDisabledPreference = false)
    {
        await SeedOwnerOnlyAsync();

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var project = new TaskTrackerProject
        {
            Id = 1,
            Name = "Project Alpha",
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false,
            SubTasksEnabled = true,
            SubTaskAssigneesEnabled = true
        };
        var existingUser = CreateEntraUser(2, "existing-entra-id", "existing@atwell.com", "Existing User");
        var assigneeUser = CreateEntraUser(3, "assignee-entra-id", "assignee@atwell.com", "Assignee User");

        _context.TaskTrackerProjects.Add(project);
        _context.EntraUsers.AddRange(existingUser, assigneeUser);
        _context.TaskTrackerProjectMembers.AddRange(
            CreateMember(1, 1, 1, "Admin"),
            CreateMember(2, 1, 2, "User"),
            CreateMember(3, 1, 3, "User"));

        if (includeAssignedTask)
        {
            _context.TaskTrackerTasks.Add(new TaskTrackerTask
            {
                Id = 10,
                ProjectId = 1,
                OwnerEntraUserId = 1,
                Title = "Existing task",
                Priority = "Medium",
                Status = "To Do",
                CreatedUtc = now,
                CreatedBy = "owner@atwell.com",
                ModifiedUtc = now,
                ModifiedBy = "owner@atwell.com",
                IsDeleted = false
            });
            _context.TaskTrackerTaskAssignees.Add(new TaskTrackerTaskAssignee
            {
                Id = 100,
                TaskId = 10,
                EntraUserId = 2,
                CreatedUtc = now,
                CreatedBy = "seed",
                ModifiedUtc = now,
                ModifiedBy = "seed",
                IsDeleted = false
            });

            if (includeRecipientAssignee)
            {
                _context.TaskTrackerTaskAssignees.Add(new TaskTrackerTaskAssignee
                {
                    Id = 101,
                    TaskId = 10,
                    EntraUserId = 3,
                    CreatedUtc = now,
                    CreatedBy = "seed",
                    ModifiedUtc = now,
                    ModifiedBy = "seed",
                    IsDeleted = false
                });
            }
        }

        if (includeDisabledPreference)
        {
            _context.TaskTrackerProjectNotificationSettings.Add(new TaskTrackerProjectNotificationSetting
            {
                Id = 1,
                ProjectId = 1,
                EntraUserId = 3,
                TaskAssignmentEmailEnabled = false,
                CreatedUtc = now,
                CreatedBy = "seed",
                ModifiedUtc = now,
                ModifiedBy = "seed",
                IsDeleted = false
            });
        }

        await _context.SaveChangesAsync();
    }

    private async Task SeedOwnerOnlyAsync()
    {
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        _context.EntraUsers.Add(owner);
        await _context.SaveChangesAsync();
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

    private static TaskAssigneeViewModel CreateAssigneeViewModel(string id, string email, string displayName)
    {
        return new TaskAssigneeViewModel
        {
            User = new UserInfoViewModel
            {
                Id = id,
                Email = email,
                DisplayName = displayName
            }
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
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }
}
