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
public class CustomFieldServiceDateTests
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
                return existing ?? CreateEntraUser(_context.EntraUsers.Count() + 1, entraId, email, displayName);
            });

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
        _context.TaskTrackerTasks.Add(new TaskTrackerTask
        {
            Id = 10,
            OwnerEntraUserId = 1,
            Title = "Task with date",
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
    public async Task SetTaskCustomFieldValuesAsync_WhenDateValueHasTimestamp_NormalizesStoresAndRecordsHistory()
    {
        await _service.SetTaskCustomFieldValuesAsync(10,
        [
            new TaskCustomFieldValueViewModel
            {
                CustomFieldDefinitionId = 20,
                DateValue = "2026-04-15T08:30:00Z"
            }
        ]);

        var storedValue = await _context.TaskTrackerTaskCustomFieldValues.SingleAsync();
        var returnedValue = (await _service.GetTaskCustomFieldValuesAsync(10)).Single();
        var history = await _context.TaskTrackerTaskHistories.SingleAsync();

        Assert.AreEqual(new DateOnly(2026, 4, 15), storedValue.DateValue);
        Assert.IsNull(storedValue.TextValue);
        Assert.IsNull(storedValue.NumberValue);
        Assert.IsNull(storedValue.BooleanValue);
        Assert.IsNull(storedValue.OptionId);
        Assert.AreEqual("2026-04-15", returnedValue.DateValue);
        Assert.AreEqual(TaskTrackerHistory.ChangeTypes.SetCustomField, history.ChangeType);
        Assert.AreEqual("Target Date", history.Field);
        Assert.AreEqual("2026-04-15", history.NewValue);
    }

    [TestMethod]
    public void ValidateRequiredPersonalFields_WhenRequiredDateMissing_Throws()
    {
        try
        {
            _service.ValidateRequiredPersonalFields(
                [],
                [
                    new CustomFieldDefinitionViewModel
                    {
                        Id = 20,
                        Label = "Target Date",
                        FieldType = "Date",
                        IsRequired = true
                    }
                ]);
            Assert.Fail("Expected ValidateRequiredPersonalFields to throw.");
        }
        catch (ArgumentException ex)
        {
            Assert.AreEqual("Field 'Target Date' is required.", ex.Message);
        }
    }

    [TestMethod]
    public async Task SetTaskCustomFieldValuesAsync_WhenDateValueIsInvalid_Throws()
    {
        await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            _service.SetTaskCustomFieldValuesAsync(10,
            [
                new TaskCustomFieldValueViewModel
                {
                    CustomFieldDefinitionId = 20,
                    DateValue = "not-a-date"
                }
            ]));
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
