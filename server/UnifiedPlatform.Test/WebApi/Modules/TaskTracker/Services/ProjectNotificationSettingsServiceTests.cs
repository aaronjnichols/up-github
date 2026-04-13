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
public class ProjectNotificationSettingsServiceTests
{
    private UnifiedPlatformDataContext _context = null!;
    private Mock<ICurrentUserService> _currentUserService = null!;
    private Mock<IUserService> _userService = null!;
    private Mock<IEntraUserService> _entraUserService = null!;
    private ProjectNotificationSettingsService _service = null!;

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

        _currentUserService.Setup(service => service.GetCurrentUser()).Returns("DOMAIN\\member");
        _currentUserService.Setup(service => service.GetCurrentUserId()).Returns("member-id");
        _userService.Setup(service => service.GetUserDetailsAsync("DOMAIN\\member"))
            .ReturnsAsync(new UserDetails("member@atwell.com", "Project Member"));
        _entraUserService.Setup(service => service.GetOrCreateUserAsync("member-id", "member@atwell.com", "Project Member", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EntraUser
            {
                Id = 7,
                EntraId = "member-id",
                Email = "member@atwell.com",
                DisplayName = "Project Member",
                UserPrincipalName = "member@atwell.com",
                CreatedUtc = Now,
                CreatedBy = "seed",
                ModifiedUtc = Now,
                ModifiedBy = "seed",
                LastSyncedUtc = Now,
                IsDeleted = false
            });

        _service = new ProjectNotificationSettingsService(
            _context,
            _currentUserService.Object,
            _userService.Object,
            _entraUserService.Object);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Dispose();
    }

    [TestMethod]
    public async Task UpdateSettingsAsync_WhenCreatingFirstRow_PopulatesAuditFields()
    {
        SeedProjectMembership();

        var result = await _service.UpdateSettingsAsync(42, new ProjectNotificationSettingsViewModel
        {
            TaskAssignmentEmailEnabled = false
        });

        var savedSetting = await _context.TaskTrackerProjectNotificationSettings.SingleAsync();

        Assert.IsFalse(result.TaskAssignmentEmailEnabled);
        Assert.AreEqual(42, savedSetting.ProjectId);
        Assert.AreEqual(7, savedSetting.EntraUserId);
        Assert.IsFalse(savedSetting.TaskAssignmentEmailEnabled);
        Assert.AreEqual("DOMAIN\\member", savedSetting.CreatedBy);
        Assert.AreEqual("DOMAIN\\member", savedSetting.ModifiedBy);
        Assert.IsTrue(savedSetting.CreatedUtc > 0);
        Assert.IsTrue(savedSetting.ModifiedUtc > 0);
        Assert.IsFalse(savedSetting.IsDeleted);
    }

    private void SeedProjectMembership()
    {
        _context.EntraUsers.Add(new EntraUser
        {
            Id = 7,
            EntraId = "member-id",
            Email = "member@atwell.com",
            DisplayName = "Project Member",
            UserPrincipalName = "member@atwell.com",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            LastSyncedUtc = Now,
            IsDeleted = false
        });
        _context.TaskTrackerProjects.Add(new TaskTrackerProject
        {
            Id = 42,
            Name = "Task Tracker",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false,
            SubTasksEnabled = true,
            SubTaskAssigneesEnabled = true
        });
        _context.TaskTrackerProjectMembers.Add(new TaskTrackerProjectMember
        {
            Id = 20,
            ProjectId = 42,
            EntraUserId = 7,
            Role = "User",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        });
        _context.SaveChanges();
    }

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
