using Microsoft.EntityFrameworkCore;
using Microsoft.Graph.Models;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.Test.WebApi.Modules.TaskTracker.Services;

[TestClass]
public class MailboxConnectionServiceTests
{
    private UnifiedPlatformDataContext _context = null!;
    private Mock<ICurrentUserService> _currentUserService = null!;
    private Mock<IClaimsService> _claimsService = null!;
    private Mock<IEntraUserService> _entraUserService = null!;
    private Mock<IGraphServiceClientWrapper> _graphServiceClientWrapper = null!;
    private Mock<IUserService> _userService = null!;
    private MailboxConnectionService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new UnifiedPlatformDataContext(options);
        _currentUserService = new Mock<ICurrentUserService>();
        _claimsService = new Mock<IClaimsService>();
        _entraUserService = new Mock<IEntraUserService>();
        _graphServiceClientWrapper = new Mock<IGraphServiceClientWrapper>();
        _userService = new Mock<IUserService>();

        _currentUserService.Setup(service => service.GetCurrentUser()).Returns("DOMAIN\\admin");
        _currentUserService.Setup(service => service.GetCurrentUserId()).Returns("admin-id");
        _claimsService
            .Setup(service => service.HasClaimAsync("DOMAIN\\admin", ModuleRoleType.ExchangeAdmin.ToClaimName("TaskTracker")))
            .ReturnsAsync(true);
        _userService.Setup(service => service.GetUserDetailsAsync("DOMAIN\\admin"))
            .ReturnsAsync(new UserDetails("admin@atwell.com", "Project Admin"));
        _entraUserService.Setup(service => service.GetOrCreateUserAsync("admin-id", "admin@atwell.com", "Project Admin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EntraUser
            {
                Id = 1,
                EntraId = "admin-id",
                Email = "admin@atwell.com",
                DisplayName = "Project Admin",
                CreatedUtc = Now,
                CreatedBy = "seed",
                ModifiedUtc = Now,
                ModifiedBy = "seed",
                LastSyncedUtc = Now,
                IsDeleted = false
            });
        _graphServiceClientWrapper
            .Setup(service => service.IsSharedMailboxAsync(It.IsAny<string>()))
            .ReturnsAsync(true);

        _service = new MailboxConnectionService(
            _context,
            _currentUserService.Object,
            _claimsService.Object,
            _entraUserService.Object,
            _graphServiceClientWrapper.Object,
            _userService.Object);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Dispose();
    }

    [TestMethod]
    public async Task ConnectMailbox_AsAdmin_CreatesConnection()
    {
        SeedProject(role: "Admin");

        var result = await _service.ConnectMailboxAsync(42, new ConnectMailboxRequest
        {
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            MailboxUserId = "mailbox-id",
            DeleteProcessedEmails = true,
            OnlyNewEmails = true
        });

        Assert.AreEqual("shared@atwell.com", result.MailboxEmail);
        Assert.IsTrue(result.DeleteProcessedEmails);
        Assert.IsTrue(result.OnlyNewEmails);
        Assert.IsNull(result.InitialImportStartUtc);
        Assert.AreEqual(1, await _context.TaskTrackerProjectMailboxConnections.CountAsync());
    }

    [TestMethod]
    public async Task ConnectMailbox_WhenDeleteProcessedEmailsNotSelected_DefaultsToFalse()
    {
        SeedProject(role: "Admin");

        var result = await _service.ConnectMailboxAsync(42, new ConnectMailboxRequest
        {
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            MailboxUserId = "mailbox-id",
            OnlyNewEmails = false,
            InitialImportStartUtc = 1740787200000
        });

        var connection = await _context.TaskTrackerProjectMailboxConnections.SingleAsync();
        Assert.IsFalse(result.DeleteProcessedEmails);
        Assert.IsFalse(connection.DeleteProcessedEmails);
        Assert.IsFalse(connection.OnlyNewEmails);
        Assert.AreEqual(1740787200000, connection.InitialImportStartUtc);
    }

    [TestMethod]
    public async Task ConnectMailbox_AsNonAdmin_ThrowsUnauthorized()
    {
        SeedProject(role: "User");
        _claimsService
            .Setup(service => service.HasClaimAsync("DOMAIN\\admin", ModuleRoleType.ExchangeAdmin.ToClaimName("TaskTracker")))
            .ReturnsAsync(false);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => _service.ConnectMailboxAsync(42, new ConnectMailboxRequest
        {
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            MailboxUserId = "mailbox-id",
            DeleteProcessedEmails = true,
            OnlyNewEmails = true
        }));
    }

    [TestMethod]
    public async Task ConnectMailbox_WhenAlreadyConnected_ThrowsInvalidOperation()
    {
        SeedProject(role: "Admin");
        _context.TaskTrackerProjectMailboxConnections.Add(new TaskTrackerProjectMailboxConnection
        {
            Id = 10,
            ProjectId = 42,
            MailboxEmail = "existing@atwell.com",
            MailboxUserId = "existing-id",
            ConnectedByEntraUserId = 1,
            IsEnabled = true,
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        });
        await _context.SaveChangesAsync();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.ConnectMailboxAsync(42, new ConnectMailboxRequest
        {
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            MailboxUserId = "mailbox-id",
            DeleteProcessedEmails = true,
            OnlyNewEmails = true
        }));
    }

    [TestMethod]
    public async Task ConnectMailbox_WhenSoftDeletedConnectionExists_CreatesNewRow()
    {
        SeedProject(role: "Admin");
        _context.TaskTrackerProjectMailboxConnections.Add(new TaskTrackerProjectMailboxConnection
        {
            Id = 10,
            ProjectId = 42,
            MailboxEmail = "old@atwell.com",
            MailboxDisplayName = "Old Mailbox",
            MailboxUserId = "old-id",
            ConnectedByEntraUserId = 1,
            DeleteProcessedEmails = false,
            IsEnabled = false,
            DeltaLink = "delta-token",
            LastPollUtc = Now - 1000,
            CreatedUtc = Now - 2000,
            CreatedBy = "seed",
            ModifiedUtc = Now - 1000,
            ModifiedBy = "seed",
            IsDeleted = true
        });
        await _context.SaveChangesAsync();

        var result = await _service.ConnectMailboxAsync(42, new ConnectMailboxRequest
        {
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            MailboxUserId = "mailbox-id",
            DeleteProcessedEmails = true,
            OnlyNewEmails = false,
            InitialImportStartUtc = 1740787200000
        });

        var connection = await _context.TaskTrackerProjectMailboxConnections.SingleAsync(item => !item.IsDeleted);
        Assert.AreEqual(2, await _context.TaskTrackerProjectMailboxConnections.CountAsync());
        Assert.AreNotEqual(10, result.Id);
        Assert.AreNotEqual(10, connection.Id);
        Assert.AreEqual("shared@atwell.com", connection.MailboxEmail);
        Assert.AreEqual("Shared Mailbox", connection.MailboxDisplayName);
        Assert.AreEqual("mailbox-id", connection.MailboxUserId);
        Assert.IsTrue(connection.DeleteProcessedEmails);
        Assert.IsFalse(connection.OnlyNewEmails);
        Assert.AreEqual(1740787200000, connection.InitialImportStartUtc);
        Assert.IsNull(connection.DeltaLink);
        Assert.IsNull(connection.LastPollUtc);
        Assert.IsFalse(connection.IsDeleted);
        Assert.IsTrue(connection.IsEnabled);
    }

    [TestMethod]
    public async Task ConnectMailbox_WhenMailboxIsNotShared_ThrowsInvalidOperation()
    {
        SeedProject(role: "Admin");
        _graphServiceClientWrapper
            .Setup(service => service.IsSharedMailboxAsync("mailbox-id"))
            .ReturnsAsync(false);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.ConnectMailboxAsync(42, new ConnectMailboxRequest
        {
            MailboxEmail = "user@atwell.com",
            MailboxDisplayName = "User Mailbox",
            MailboxUserId = "mailbox-id",
            DeleteProcessedEmails = true,
            OnlyNewEmails = true
        }));
    }

    [TestMethod]
    public async Task UpdateMailboxAsync_AsAdmin_UpdatesDeleteProcessedEmails()
    {
        SeedProject(role: "Admin");
        _context.TaskTrackerProjectMailboxConnections.Add(new TaskTrackerProjectMailboxConnection
        {
            Id = 10,
            ProjectId = 42,
            MailboxEmail = "existing@atwell.com",
            MailboxUserId = "existing-id",
            ConnectedByEntraUserId = 1,
            DeleteProcessedEmails = false,
            IsEnabled = true,
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        });
        await _context.SaveChangesAsync();

        var result = await _service.UpdateMailboxAsync(42, new UpdateMailboxConnectionRequest
        {
            DeleteProcessedEmails = true
        });

        var connection = await _context.TaskTrackerProjectMailboxConnections.SingleAsync();
        Assert.IsTrue(result.DeleteProcessedEmails);
        Assert.IsTrue(connection.DeleteProcessedEmails);
    }

    [TestMethod]
    public async Task UpdateMailboxAsync_AsNonAdmin_ThrowsUnauthorized()
    {
        SeedProject(role: "User");
        _claimsService
            .Setup(service => service.HasClaimAsync("DOMAIN\\admin", ModuleRoleType.ExchangeAdmin.ToClaimName("TaskTracker")))
            .ReturnsAsync(false);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => _service.UpdateMailboxAsync(42, new UpdateMailboxConnectionRequest
        {
            DeleteProcessedEmails = true
        }));
    }

    [TestMethod]
    public async Task DisconnectMailbox_AsAdmin_SoftDeletesConnection()
    {
        SeedProject(role: "Admin");
        _context.TaskTrackerProjectMailboxConnections.Add(new TaskTrackerProjectMailboxConnection
        {
            Id = 10,
            ProjectId = 42,
            MailboxEmail = "existing@atwell.com",
            MailboxUserId = "existing-id",
            ConnectedByEntraUserId = 1,
            IsEnabled = true,
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        });
        await _context.SaveChangesAsync();

        await _service.DisconnectMailboxAsync(42);

        var connection = await _context.TaskTrackerProjectMailboxConnections.SingleAsync();
        Assert.IsTrue(connection.IsDeleted);
        Assert.IsFalse(connection.IsEnabled);
    }

    [TestMethod]
    public async Task DisconnectMailbox_AsNonAdmin_ThrowsUnauthorized()
    {
        SeedProject(role: "User");
        _claimsService
            .Setup(service => service.HasClaimAsync("DOMAIN\\admin", ModuleRoleType.ExchangeAdmin.ToClaimName("TaskTracker")))
            .ReturnsAsync(false);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => _service.DisconnectMailboxAsync(42));
    }

    [TestMethod]
    public async Task GetConnection_WhenExists_ReturnsViewModel()
    {
        SeedProject(role: "Admin");
        _context.TaskTrackerProjectMailboxConnections.Add(new TaskTrackerProjectMailboxConnection
        {
            Id = 10,
            ProjectId = 42,
            MailboxEmail = "existing@atwell.com",
            MailboxDisplayName = "Existing Mailbox",
            MailboxUserId = "existing-id",
            ConnectedByEntraUserId = 1,
            DeleteProcessedEmails = true,
            IsEnabled = true,
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        });
        await _context.SaveChangesAsync();

        var result = await _service.GetConnectionAsync(42);

        Assert.IsNotNull(result);
        Assert.AreEqual("Existing Mailbox", result.MailboxDisplayName);
        Assert.AreEqual("Project Admin", result.ConnectedByDisplayName);
        Assert.IsTrue(result.DeleteProcessedEmails);
    }

    [TestMethod]
    public async Task PreviewMailboxAsync_WhenOnlyNewEmailsSelected_ReturnsReferenceOnlySamples()
    {
        SeedProject(role: "Admin");
        _graphServiceClientWrapper
            .Setup(service => service.GetMailboxMessagesAsync("mailbox-id", null, true, 5, false))
            .ReturnsAsync([
                CreateMessage("message-1", "conversation-1", "subject-1", Now),
                CreateMessage("message-2", "conversation-2", "subject-2", Now - 1000)
            ]);

        var result = await _service.PreviewMailboxAsync(42, new MailboxPreviewRequest
        {
            MailboxUserId = "mailbox-id",
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            OnlyNewEmails = true
        });

        Assert.AreEqual("referenceOnly", result.SampleMode);
        Assert.AreEqual(0, result.TaskCount);
        Assert.AreEqual(2, result.SampleEmails.Count);
        CollectionAssert.AreEqual(
            new[] { "reference-only", "reference-only" },
            result.SampleEmails.Select(item => item.Classification).ToList());
    }

    [TestMethod]
    public async Task PreviewMailboxAsync_IgnoresDeletedConnectionState()
    {
        SeedProject(role: "Admin");
        _context.TaskTrackerProjectMailboxConnections.Add(new TaskTrackerProjectMailboxConnection
        {
            Id = 10,
            ProjectId = 42,
            MailboxEmail = "shared@atwell.com",
            MailboxUserId = "mailbox-id",
            ConnectedByEntraUserId = 1,
            IsEnabled = false,
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = true
        });
        _context.TaskTrackerTasks.Add(new TaskTrackerTask
        {
            Id = 20,
            ProjectId = 42,
            OwnerEntraUserId = 1,
            Title = "Existing task",
            Description = "{\"type\":\"doc\",\"content\":[]}",
            Priority = "Medium",
            Status = "To Do",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        });
        _context.TaskTrackerProcessedEmails.Add(new TaskTrackerProcessedEmail
        {
            Id = 1,
            MailboxConnectionId = 10,
            MessageId = "message-existing",
            ConversationId = "conversation-1",
            TaskId = 20,
            Subject = "Existing",
            ReceivedUtc = Now - 5000,
            ProcessedUtc = Now - 4000
        });
        await _context.SaveChangesAsync();
        _graphServiceClientWrapper
            .Setup(service => service.GetMailboxMessagesAsync("mailbox-id", 1740787200000, true, 500, false))
            .ReturnsAsync([
                CreateMessage("message-3", "conversation-2", "Newest follow-up", Now + 1000),
                CreateMessage("message-2", "conversation-2", "Newest task", Now),
                CreateMessage("message-1", "conversation-1", "Existing reply", Now - 1000)
            ]);

        var result = await _service.PreviewMailboxAsync(42, new MailboxPreviewRequest
        {
            MailboxUserId = "mailbox-id",
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            OnlyNewEmails = false,
            InitialImportStartUtc = 1740787200000
        });

        Assert.AreEqual("importable", result.SampleMode);
        Assert.AreEqual(2, result.TaskCount);
        CollectionAssert.AreEqual(
            new[] { "comment", "task", "task" },
            result.SampleEmails.Select(item => item.Classification).ToList());
    }

    [TestMethod]
    public async Task PreviewMailboxAsync_WhenImportingBacklog_LimitsPreviewScanSize()
    {
        SeedProject(role: "Admin");
        _graphServiceClientWrapper
            .Setup(service => service.GetMailboxMessagesAsync("mailbox-id", 1740787200000, true, 500, false))
            .ReturnsAsync([
                CreateMessage("message-1", "conversation-1", "Subject 1", Now)
            ]);

        var result = await _service.PreviewMailboxAsync(42, new MailboxPreviewRequest
        {
            MailboxUserId = "mailbox-id",
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            OnlyNewEmails = false,
            InitialImportStartUtc = 1740787200000
        });

        Assert.AreEqual(1, result.TaskCount);
        _graphServiceClientWrapper.Verify(
            service => service.GetMailboxMessagesAsync("mailbox-id", 1740787200000, true, 500, false),
            Times.Once);
    }

    [TestMethod]
    public async Task PreviewMailboxAsync_WhenMailboxIsNotShared_ThrowsInvalidOperation()
    {
        SeedProject(role: "Admin");
        _graphServiceClientWrapper
            .Setup(service => service.IsSharedMailboxAsync("mailbox-id"))
            .ReturnsAsync(false);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => _service.PreviewMailboxAsync(42, new MailboxPreviewRequest
        {
            MailboxUserId = "mailbox-id",
            MailboxEmail = "user@atwell.com",
            MailboxDisplayName = "User Mailbox",
            OnlyNewEmails = true
        }));
    }

    [TestMethod]
    public async Task GetConnection_WhenNotExists_ReturnsNull()
    {
        SeedProject(role: "Admin");

        var result = await _service.GetConnectionAsync(42);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task GetConnection_AsNonAdmin_ThrowsUnauthorized()
    {
        SeedProject(role: "User");
        _claimsService
            .Setup(service => service.HasClaimAsync("DOMAIN\\admin", ModuleRoleType.ExchangeAdmin.ToClaimName("TaskTracker")))
            .ReturnsAsync(false);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => _service.GetConnectionAsync(42));
    }

    [TestMethod]
    public async Task SearchSharedMailboxes_DelegatesToGraph()
    {
        SeedProject(role: "Admin");
        _graphServiceClientWrapper
            .Setup(service => service.SearchSharedMailboxesAsync("shared"))
            .ReturnsAsync([("mailbox-id", "Shared Mailbox", "shared@atwell.com")]);

        var results = await _service.SearchSharedMailboxesAsync(42, "shared");

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual("shared@atwell.com", results[0].Email);
        _graphServiceClientWrapper.Verify(service => service.SearchSharedMailboxesAsync("shared"), Times.Once);
    }

    [TestMethod]
    public async Task SearchSharedMailboxes_AsNonAdmin_ThrowsUnauthorized()
    {
        SeedProject(role: "User");
        _claimsService
            .Setup(service => service.HasClaimAsync("DOMAIN\\admin", ModuleRoleType.ExchangeAdmin.ToClaimName("TaskTracker")))
            .ReturnsAsync(false);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => _service.SearchSharedMailboxesAsync(42, "shared"));
    }

    private void SeedProject(string role)
    {
        _context.EntraUsers.Add(new EntraUser
        {
            Id = 1,
            EntraId = "admin-id",
            Email = "admin@atwell.com",
            DisplayName = "Project Admin",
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
            EntraUserId = 1,
            Role = role,
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        });
        _context.SaveChanges();
    }

    private static Message CreateMessage(string id, string conversationId, string subject, long receivedUtc)
    {
        return new Message
        {
            Id = id,
            ConversationId = conversationId,
            Subject = subject,
            From = new Recipient
            {
                EmailAddress = new EmailAddress
                {
                    Address = "external@example.com",
                    Name = "External Sender"
                }
            },
            ReceivedDateTime = DateTimeOffset.FromUnixTimeMilliseconds(receivedUtc)
        };
    }

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
