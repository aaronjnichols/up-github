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
public class TaskServiceDateCustomFieldTests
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
                return existing ?? CreateEntraUser(_context.EntraUsers.Count() + 1, entraId, email, displayName);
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
            Id = 20,
            OwnerEntraUserId = 1,
            Label = "Target Date",
            FieldType = "Date",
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
    public async Task CreateAndUpdateTaskAsync_WhenDateCustomFieldProvided_RoundTripsNormalizedValue()
    {
        var created = await _service.CreateTaskAsync(new TaskViewModel
        {
            Title = "Date task",
            Priority = "Medium",
            Status = "To Do",
            Assignees = [],
            Tags = [],
            CustomFieldValues =
            [
                new TaskCustomFieldValueViewModel
                {
                    CustomFieldDefinitionId = 20,
                    DateValue = "2026-04-21T10:45:00Z"
                }
            ]
        });

        var updated = await _service.UpdateTaskAsync(created.Id, new TaskViewModel
        {
            Id = created.Id,
            Title = "Date task",
            Priority = "Medium",
            Status = "To Do",
            Assignees = [],
            Tags = [],
            CustomFieldValues =
            [
                new TaskCustomFieldValueViewModel
                {
                    CustomFieldDefinitionId = 20,
                    DateValue = "2026-04-22"
                }
            ]
        });

        Assert.AreEqual("2026-04-21", created.CustomFieldValues.Single().DateValue);
        Assert.IsNotNull(updated);
        Assert.AreEqual("2026-04-22", updated.CustomFieldValues.Single().DateValue);

        var storedValue = await _context.TaskTrackerTaskCustomFieldValues.SingleAsync();
        Assert.AreEqual(new DateOnly(2026, 4, 22), storedValue.DateValue);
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
