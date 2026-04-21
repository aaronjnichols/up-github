using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

namespace UnifiedPlatform.Test.WebApi.Modules.TaskTracker.Services;

[TestClass]
public class TaskServiceAttachmentTests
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
    public async Task GetTaskAttachmentsAsync_WhenTaskExists_ReturnsTaskAttachments()
    {
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        var task = CreateTask(10, null, owner.Id, "Personal task");
        var attachment = CreateAttachment(20, "scope.pdf");
        _context.EntraUsers.Add(owner);
        _context.FileAttachments.Add(attachment);
        task.FileAttachments.Add(attachment);
        _context.TaskTrackerTasks.Add(task);
        await _context.SaveChangesAsync();

        var attachments = await _service.GetTaskAttachmentsAsync(task.Id);

        Assert.AreEqual(1, attachments.Count);
        Assert.AreEqual("scope.pdf", attachments[0].FileName);
    }

    [TestMethod]
    public async Task AddTaskAttachmentAsync_WhenAuthorized_AddsAttachmentAndRecordsHistory()
    {
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        var task = CreateTask(10, null, owner.Id, "Personal task");
        _context.EntraUsers.Add(owner);
        _context.TaskTrackerTasks.Add(task);
        await _context.SaveChangesAsync();

        _fileService
            .Setup(x => x.UploadAttachment("task-tracker-attachments", It.IsAny<FileContent>(), null))
            .ReturnsAsync((string containerName, FileContent file, string? folderPath) =>
            {
                var attachment = CreateAttachment(30, file.FileName);
                _context.FileAttachments.Add(attachment);
                _context.SaveChanges();
                return new FileAttachmentViewModel
                {
                    Id = attachment.Id,
                    UniqueId = attachment.UniqueId,
                    FileName = attachment.FileName,
                    ContentType = attachment.ContentType,
                    AzureUri = attachment.AzureUri
                };
            });

        var attachments = await _service.AddTaskAttachmentAsync(
            task.Id,
            new FileContent
            {
                FileName = "scope.pdf",
                ContentType = "application/pdf",
                Bytes = [1, 2, 3]
            });

        Assert.AreEqual(1, attachments.Count);
        Assert.AreEqual("scope.pdf", attachments[0].FileName);
        Assert.AreEqual(1, await _context.TaskTrackerTaskHistories.CountAsync(x => x.TaskId == task.Id && x.ChangeType == TaskTrackerHistory.ChangeTypes.AddAttachment));
        _fileService.Verify(x => x.UploadAttachment("task-tracker-attachments", It.IsAny<FileContent>(), null), Times.Once);
    }

    [TestMethod]
    public async Task AddTaskAttachmentAsync_WhenUserCannotMutateTask_ThrowsUnauthorizedAccessException()
    {
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        var projectUser = CreateEntraUser(2, "project-owner-id", "project-owner@atwell.com", "Project Owner");
        var project = CreateProject(5);
        var task = CreateTask(10, project.Id, projectUser.Id, "Project task");
        _context.EntraUsers.AddRange(owner, projectUser);
        _context.TaskTrackerProjects.Add(project);
        _context.TaskTrackerTasks.Add(task);
        await _context.SaveChangesAsync();

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => _service.AddTaskAttachmentAsync(
            task.Id,
            new FileContent
            {
                FileName = "scope.pdf",
                ContentType = "application/pdf",
                Bytes = [1]
            }));
    }

    [TestMethod]
    public async Task RemoveTaskAttachmentAsync_WhenAttachmentExists_RemovesAttachmentAndRecordsHistory()
    {
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        var task = CreateTask(10, null, owner.Id, "Personal task");
        var attachment = CreateAttachment(20, "scope.pdf");
        _context.EntraUsers.Add(owner);
        _context.FileAttachments.Add(attachment);
        task.FileAttachments.Add(attachment);
        _context.TaskTrackerTasks.Add(task);
        await _context.SaveChangesAsync();

        _fileService.Setup(x => x.DeleteAttachment("task-tracker-attachments", attachment.Id)).ReturnsAsync(true);

        var attachments = await _service.RemoveTaskAttachmentAsync(task.Id, attachment.Id);

        Assert.AreEqual(0, attachments.Count);
        Assert.AreEqual(1, await _context.TaskTrackerTaskHistories.CountAsync(x => x.TaskId == task.Id && x.ChangeType == TaskTrackerHistory.ChangeTypes.RemoveAttachment));
        _fileService.Verify(x => x.DeleteAttachment("task-tracker-attachments", attachment.Id), Times.Once);
    }

    [TestMethod]
    public async Task RemoveTaskAttachmentAsync_WhenAttachmentMissing_ThrowsKeyNotFoundException()
    {
        var owner = CreateEntraUser(1, "owner-entra-id", "owner@atwell.com", "Owner User");
        var task = CreateTask(10, null, owner.Id, "Personal task");
        _context.EntraUsers.Add(owner);
        _context.TaskTrackerTasks.Add(task);
        await _context.SaveChangesAsync();

        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => _service.RemoveTaskAttachmentAsync(task.Id, 99));
    }

    private static TaskTrackerTask CreateTask(int id, int? projectId, int ownerEntraUserId, string title)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new TaskTrackerTask
        {
            Id = id,
            ProjectId = projectId,
            OwnerEntraUserId = ownerEntraUserId,
            Title = title,
            Priority = "Medium",
            Status = "To Do",
            CreatedUtc = now,
            CreatedBy = "seed",
            ModifiedUtc = now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }

    private static TaskTrackerProject CreateProject(int id)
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
            SubTaskAssigneesEnabled = true
        };
    }

    private static FileAttachment CreateAttachment(int id, string fileName)
    {
        return new FileAttachment
        {
            Id = id,
            UniqueId = Guid.NewGuid(),
            FileName = fileName,
            ContentType = "application/pdf",
            AzureUri = $"https://storage.example.com/{fileName}"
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
