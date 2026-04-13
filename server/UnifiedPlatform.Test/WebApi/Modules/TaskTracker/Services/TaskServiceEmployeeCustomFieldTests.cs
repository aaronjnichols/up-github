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
public class TaskServiceEmployeeCustomFieldTests
{
    private UnifiedPlatformDataContext _context = null!;
    private Mock<ICurrentUserService> _currentUserService = null!;
    private Mock<IUserService> _userService = null!;
    private Mock<IEntraUserService> _entraUserService = null!;
    private Mock<IFileService> _fileService = null!;
    private Mock<IVisionService> _visionService = null!;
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
        _taskListColumnService = new Mock<ITaskListColumnService>();
        _taskAssignmentEmailService = new Mock<ITaskAssignmentEmailService>();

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
        var customFieldService = new CustomFieldService(
            _context,
            _currentUserService.Object,
            _userService.Object,
            _entraUserService.Object);

        _service = new TaskService(
            _context,
            _currentUserService.Object,
            _userService.Object,
            _entraUserService.Object,
            _fileService.Object,
            _visionService.Object,
            customFieldService,
            _taskListColumnService.Object,
            _taskAssignmentEmailService.Object);

        _context.EntraUsers.Add(CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User"));
        _context.TaskTrackerCustomFieldDefinitions.Add(new TaskTrackerCustomFieldDefinition
        {
            Id = 21,
            OwnerEntraUserId = 1,
            Label = "Account Manager",
            FieldType = "Employee",
            IsRequired = true,
            DisplayOrder = 0,
            CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CreatedBy = "seed",
            ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ModifiedBy = "seed",
            IsDeleted = false
        });
        _context.SaveChanges();
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Dispose();
    }

    [TestMethod]
    public async Task CreateAndUpdateTaskAsync_WhenEmployeeCustomFieldProvided_RoundTripsEmployeeValue()
    {
        var created = await _service.CreateTaskAsync(new TaskViewModel
        {
            Title = "Employee task",
            Priority = "Medium",
            Status = "To Do",
            Assignees = [],
            Tags = [],
            CustomFieldValues =
            [
                new TaskCustomFieldValueViewModel
                {
                    CustomFieldDefinitionId = 21,
                    EmployeeValue = new UserInfoViewModel
                    {
                        Id = "employee-1",
                        Email = "employee@atwell.com",
                        DisplayName = "Employee User"
                    }
                }
            ]
        });

        var updated = await _service.UpdateTaskAsync(created.Id, new TaskViewModel
        {
            Id = created.Id,
            Title = "Employee task",
            Priority = "Medium",
            Status = "To Do",
            Assignees = [],
            Tags = [],
            CustomFieldValues =
            [
                new TaskCustomFieldValueViewModel
                {
                    CustomFieldDefinitionId = 21,
                    EmployeeValue = new UserInfoViewModel
                    {
                        Id = "employee-2",
                        Email = "employee2@atwell.com",
                        DisplayName = "Another Employee"
                    }
                }
            ]
        });

        Assert.AreEqual("employee-1", created.CustomFieldValues.Single().EmployeeValue?.Id);
        Assert.IsNotNull(updated);
        Assert.AreEqual("employee-2", updated.CustomFieldValues.Single().EmployeeValue?.Id);

        var storedValue = await _context.TaskTrackerTaskCustomFieldValues.SingleAsync();
        var employee = await _context.EntraUsers.SingleAsync(user => user.Id == storedValue.EntraUserId);
        Assert.AreEqual("employee2@atwell.com", employee.Email);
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
