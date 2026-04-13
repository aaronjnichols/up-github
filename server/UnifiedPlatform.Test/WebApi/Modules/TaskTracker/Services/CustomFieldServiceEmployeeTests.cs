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
public class CustomFieldServiceEmployeeTests
{
    private UnifiedPlatformDataContext _context = null!;
    private Mock<ICurrentUserService> _currentUserService = null!;
    private Mock<IUserService> _userService = null!;
    private Mock<IEntraUserService> _entraUserService = null!;
    private CustomFieldService _service = null!;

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
        _service = new CustomFieldService(
            _context,
            _currentUserService.Object,
            _userService.Object,
            _entraUserService.Object);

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
        _context.TaskTrackerTasks.Add(new TaskTrackerTask
        {
            Id = 10,
            OwnerEntraUserId = 1,
            Title = "Task with employee",
            Priority = "Medium",
            Status = "To Do",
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
    public async Task SetTaskCustomFieldValuesAsync_WhenEmployeeValueProvided_StoresReturnsAndRecordsHistory()
    {
        await _service.SetTaskCustomFieldValuesAsync(10,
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
        ]);

        var storedValue = await _context.TaskTrackerTaskCustomFieldValues.SingleAsync();
        var returnedValue = (await _service.GetTaskCustomFieldValuesAsync(10)).Single();
        var history = await _context.TaskTrackerTaskHistories.SingleAsync();

        Assert.IsNotNull(storedValue.EntraUserId);
        Assert.IsNull(storedValue.TextValue);
        Assert.IsNull(storedValue.NumberValue);
        Assert.IsNull(storedValue.DateValue);
        Assert.IsNull(storedValue.BooleanValue);
        Assert.IsNull(storedValue.OptionId);
        Assert.IsNotNull(returnedValue.EmployeeValue);
        Assert.AreEqual("employee-1", returnedValue.EmployeeValue.Id);
        Assert.AreEqual("employee@atwell.com", returnedValue.EmployeeValue.Email);
        Assert.AreEqual("Employee User", returnedValue.EmployeeValue.DisplayName);
        Assert.AreEqual(TaskTrackerHistory.ChangeTypes.SetCustomField, history.ChangeType);
        Assert.AreEqual("Account Manager", history.Field);
        Assert.AreEqual("Employee User", history.NewValue);
    }

    [TestMethod]
    public void ValidateRequiredPersonalFields_WhenRequiredEmployeeMissing_Throws()
    {
        try
        {
            _service.ValidateRequiredPersonalFields(
                [],
                [
                    new CustomFieldDefinitionViewModel
                    {
                        Id = 21,
                        Label = "Account Manager",
                        FieldType = "Employee",
                        IsRequired = true
                    }
                ]);
            Assert.Fail("Expected ValidateRequiredPersonalFields to throw.");
        }
        catch (ArgumentException ex)
        {
            Assert.AreEqual("Field 'Account Manager' is required.", ex.Message);
        }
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
