using System.Net;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Microsoft.Kiota.Abstractions;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.Service.Services;
using UnifiedPlatform.Service.Workers;
using DbFileAttachment = UnifiedPlatform.Models.dboSchema.FileAttachment;

namespace UnifiedPlatform.Test.Service;

[TestClass]
public class EmailToTaskWorkerTests
{
    [TestMethod]
    public async Task ResolveEmailAuthorAsync_WhenSenderMatchesEntraUser_UsesMatchedAuthor()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        db.EntraUsers.Add(new EntraUser
        {
            Id = 1,
            EntraId = "connected-admin",
            Email = "admin@atwell.com",
            DisplayName = "Connected Admin",
            UserPrincipalName = "admin@atwell.com",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            LastSyncedUtc = Now,
            IsDeleted = false
        });
        db.EntraUsers.Add(new EntraUser
        {
            Id = 2,
            EntraId = "matched-user",
            Email = "matched@atwell.com",
            DisplayName = "Matched User",
            UserPrincipalName = "matched@atwell.com",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            LastSyncedUtc = Now,
            IsDeleted = false
        });
        await db.SaveChangesAsync();

        var worker = CreateWorker(databaseName);
        var result = await InvokePrivateAsync<(int AuthorEntraUserId, string? SenderDisplayText)>(
            worker,
            "ResolveEmailAuthorAsync",
            CreateMessage("message-1", "matched@atwell.com", "Matched User"),
            CreateConnection(),
            db,
            CancellationToken.None);

        Assert.AreEqual(2, result.AuthorEntraUserId);
        Assert.IsNull(result.SenderDisplayText);
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenSenderDoesNotMatchEntraUser_PrependsSenderAttribution()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-2"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage("message-2", "external@example.com", "External Sender"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var comment = await db.TaskTrackerTaskComments.SingleAsync();

        Assert.AreEqual(1, comment.AuthorEntraUserId);
        StringAssert.Contains(comment.Content, "Email reply from:");
        StringAssert.Contains(comment.Content, "External Sender");
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenSenderFoundViaGraph_UsesResolvedAuthorWithoutAttribution()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-graph-author"))
            .ReturnsAsync([]);

        var userServiceMock = new Mock<IUserService>(MockBehavior.Strict);
        userServiceMock
            .Setup(service => service.GetUserIdAsync("graph.author@atwell.com"))
            .ReturnsAsync("graph-author-id");
        userServiceMock
            .Setup(service => service.GetUserDetailsAsync("graph.author@atwell.com"))
            .ReturnsAsync((UserDetails?)null);

        var entraUserServiceMock = new Mock<IEntraUserService>(MockBehavior.Strict);
        entraUserServiceMock
            .Setup(service => service.GetOrCreateUserAsync("graph-author-id", "graph.author@atwell.com", "Graph Author", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EntraUser
            {
                Id = 5,
                EntraId = "graph-author-id",
                Email = "graph.author@atwell.com",
                DisplayName = "Graph Author",
                CreatedUtc = Now,
                ModifiedUtc = Now,
                LastSyncedUtc = Now,
                IsDeleted = false
            });

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage("message-graph-author", "graph.author@atwell.com", "Graph Author"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            userServiceMock.Object,
            entraUserServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var comment = await db.TaskTrackerTaskComments.SingleAsync();

        Assert.AreEqual(5, comment.AuthorEntraUserId);
        Assert.IsFalse(comment.Content.Contains("Email reply from:", StringComparison.Ordinal));
        userServiceMock.VerifyAll();
        entraUserServiceMock.VerifyAll();
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenReplyContainsGmailQuote_TrimsQuotedHistoryAndKeepsSenderAttribution()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-trim-gmail"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage(
                "message-trim-gmail",
                "external@example.com",
                "External Sender",
                bodyHtml: "<p>Latest reply</p><div class='gmail_quote'><p>Previous chain</p></div>"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var comment = await db.TaskTrackerTaskComments.SingleAsync();

        StringAssert.Contains(comment.Content, "Email reply from:");
        StringAssert.Contains(comment.Content, "External Sender");
        StringAssert.Contains(comment.Content, "Latest reply");
        Assert.IsFalse(comment.Content.Contains("Previous chain", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenReplyContainsOutlookSeparator_TrimsQuotedHistory()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-trim-outlook"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage(
                "message-trim-outlook",
                "admin@atwell.com",
                "Connected Admin",
                bodyHtml: "<p>Latest reply</p><hr><div>From: Someone<br>Sent: Tuesday, March 31, 2026 10:00 AM<br>To: Team<br>Subject: Previous topic</div><p>Older chain</p>"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var comment = await db.TaskTrackerTaskComments.SingleAsync();

        StringAssert.Contains(comment.Content, "Latest reply");
        Assert.IsFalse(comment.Content.Contains("Older chain", StringComparison.Ordinal));
        Assert.IsFalse(comment.Content.Contains("Previous topic", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenReplyBoundaryIsNotConfident_KeepsFullBody()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-no-trim"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage(
                "message-no-trim",
                "admin@atwell.com",
                "Connected Admin",
                bodyHtml: "<p>Latest reply</p><blockquote><p>Context quote</p></blockquote>"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var comment = await db.TaskTrackerTaskComments.SingleAsync();

        StringAssert.Contains(comment.Content, "Latest reply");
        StringAssert.Contains(comment.Content, "Context quote");
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenPriorImportedCommentWasManuallyEdited_KeepsFullBody()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        SeedImportedComment(db, 7, 11, modifiedBy: "Manual Editor", modifiedUtc: Now + 1000);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-edited-history"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage(
                "message-edited-history",
                "admin@atwell.com",
                "Connected Admin",
                bodyHtml: "<p>Latest reply</p><div class='gmail_quote'><p>Previous chain</p></div>"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var comment = await db.TaskTrackerTaskComments
            .OrderBy(item => item.Id)
            .LastAsync();

        StringAssert.Contains(comment.Content, "Latest reply");
        StringAssert.Contains(comment.Content, "Previous chain");
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenPriorImportedCommentsWereUntouched_StillTrimsQuotedHistory()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        SeedImportedComment(db, 7, 11);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-untouched-history"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage(
                "message-untouched-history",
                "admin@atwell.com",
                "Connected Admin",
                bodyHtml: "<p>Latest reply</p><div class='gmail_quote'><p>Previous chain</p></div>"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var comment = await db.TaskTrackerTaskComments
            .OrderBy(item => item.Id)
            .LastAsync();

        StringAssert.Contains(comment.Content, "Latest reply");
        Assert.IsFalse(comment.Content.Contains("Previous chain", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WithReplyAttachments_AddsFilesToParentTask()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        db.FileAttachments.Add(new DbFileAttachment
        {
            Id = 200,
            UniqueId = Guid.NewGuid(),
            FileName = "reply.txt",
            ContentType = "text/plain",
            AzureUri = "https://storage.example.com/reply.txt"
        });
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-3"))
            .ReturnsAsync([
                new Microsoft.Graph.Models.FileAttachment
                {
                    Name = "reply.txt",
                    ContentType = "text/plain",
                    ContentBytes = [1, 2, 3],
                    Size = 3,
                    IsInline = false
                }
            ]);

        var fileServiceMock = new Mock<IFileService>();
        fileServiceMock
            .Setup(service => service.UploadAttachment(
                "task-tracker-attachments",
                It.IsAny<FileContent>(),
                null))
            .ReturnsAsync(new FileAttachmentViewModel
            {
                Id = 200,
                UniqueId = Guid.NewGuid(),
                FileName = "reply.txt",
                ContentType = "text/plain",
                AzureUri = "https://storage.example.com/reply.txt"
            });

        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage("message-3", "external@example.com", "External Sender", hasAttachments: true),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var task = await db.TaskTrackerTasks.Include(item => item.FileAttachments).SingleAsync(item => item.Id == 7);

        Assert.AreEqual(1, task.FileAttachments.Count);
        Assert.AreEqual("reply.txt", task.FileAttachments.Single().FileName);
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenSuccessful_NotifiesRealtimeAfterSave()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        await db.SaveChangesAsync();
        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-notify"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var notifierMock = new Mock<ITaskTrackerRealtimeNotifier>();
        notifierMock
            .Setup(service => service.NotifyTaskCreatedAsync(42, It.IsAny<int>(), "Mailbox:shared@atwell.com", It.IsAny<CancellationToken>()))
            .Returns<int, int, string, CancellationToken>(async (_, taskId, _, _) =>
            {
                await using var verificationDb = CreateDbContext(databaseName);
                Assert.IsNotNull(await verificationDb.TaskTrackerTasks.SingleOrDefaultAsync(task => task.Id == taskId));
                Assert.AreEqual(1, await verificationDb.TaskTrackerProcessedEmails.CountAsync());
            });

        var worker = CreateWorker(databaseName, notifierMock.Object);

        await InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage("message-task-notify", "external@example.com", "External Sender"),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        notifierMock.Verify(
            service => service.NotifyTaskCreatedAsync(42, It.IsAny<int>(), "Mailbox:shared@atwell.com", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenEmailContainsQuotedHistory_KeepsFullBody()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-full-body"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage(
                "message-task-full-body",
                "admin@atwell.com",
                "Connected Admin",
                bodyHtml: "<p>Latest reply</p><div class='gmail_quote'><p>Previous chain</p></div>"),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var task = await db.TaskTrackerTasks.SingleAsync();

        StringAssert.Contains(task.Description, "Latest reply");
        StringAssert.Contains(task.Description, "Previous chain");
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenSenderMatchesEntraUser_StoresRequestorUserAndEmail()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        db.EntraUsers.Add(new EntraUser
        {
            Id = 2,
            EntraId = "matched-user",
            Email = "matched@atwell.com",
            DisplayName = "Matched User",
            UserPrincipalName = "matched@atwell.com",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            LastSyncedUtc = Now,
            IsDeleted = false
        });
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-requestor-match"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage("message-task-requestor-match", "matched@atwell.com", "Matched User"),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var task = await db.TaskTrackerTasks.SingleAsync();

        Assert.AreEqual(2, task.RequestorEntraUserId);
        Assert.AreEqual("matched@atwell.com", task.RequestorEmail);
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenSenderFoundViaGraph_StoresRequestorUserAndEmail()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-requestor-graph"))
            .ReturnsAsync([]);

        var userServiceMock = new Mock<IUserService>(MockBehavior.Strict);
        userServiceMock
            .Setup(service => service.GetUserIdAsync("graph.requestor@atwell.com"))
            .ReturnsAsync("graph-requestor-id");
        userServiceMock
            .Setup(service => service.GetUserDetailsAsync("graph.requestor@atwell.com"))
            .ReturnsAsync(new UserDetails("graph.requestor@atwell.com", "Graph Requestor"));

        var entraUserServiceMock = new Mock<IEntraUserService>(MockBehavior.Strict);
        entraUserServiceMock
            .Setup(service => service.GetOrCreateUserAsync("graph-requestor-id", "graph.requestor@atwell.com", "Graph Requestor", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EntraUser
            {
                Id = 6,
                EntraId = "graph-requestor-id",
                Email = "graph.requestor@atwell.com",
                DisplayName = "Graph Requestor",
                CreatedUtc = Now,
                ModifiedUtc = Now,
                LastSyncedUtc = Now,
                IsDeleted = false
            });

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage("message-task-requestor-graph", "graph.requestor@atwell.com", "Graph Requestor"),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            userServiceMock.Object,
            entraUserServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var task = await db.TaskTrackerTasks.SingleAsync();

        Assert.AreEqual(6, task.RequestorEntraUserId);
        Assert.AreEqual("graph.requestor@atwell.com", task.RequestorEmail);
        userServiceMock.VerifyAll();
        entraUserServiceMock.VerifyAll();
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenSenderIsExternal_StoresOnlyRequestorEmail()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-requestor-external"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage("message-task-requestor-external", "external@example.com", "External Sender"),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var task = await db.TaskTrackerTasks.SingleAsync();

        Assert.IsNull(task.RequestorEntraUserId);
        Assert.AreEqual("external@example.com", task.RequestorEmail);
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenSuccessful_WritesCreatedHistory()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-history"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage("message-task-history", "external@example.com", "External Sender"),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var history = await db.TaskTrackerTaskHistories.SingleAsync();

        Assert.AreEqual("Created", history.ChangeType);
        Assert.AreEqual("Source", history.Field);
        Assert.AreEqual("MailboxImport:shared@atwell.com", history.NewValue);
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenRealtimeNotificationFails_KeepsTaskAndProcessedEmail()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-notify-failure"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var notifierMock = new Mock<ITaskTrackerRealtimeNotifier>();
        notifierMock
            .Setup(service => service.NotifyTaskCreatedAsync(42, It.IsAny<int>(), "Mailbox:shared@atwell.com", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Realtime endpoint failed"));

        var worker = CreateWorker(databaseName, notifierMock.Object);

        await InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage("message-task-notify-failure", "external@example.com", "External Sender"),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        Assert.AreEqual(1, await db.TaskTrackerTasks.CountAsync());
        Assert.AreEqual(1, await db.TaskTrackerProcessedEmails.CountAsync());
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenSuccessful_NotifiesRealtimeAfterSave()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-comment-notify"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var notifierMock = new Mock<ITaskTrackerRealtimeNotifier>();
        notifierMock
            .Setup(service => service.NotifyCommentCreatedAsync(42, 7, It.IsAny<int>(), "Mailbox:shared@atwell.com", It.IsAny<CancellationToken>()))
            .Returns<int, int, int, string, CancellationToken>(async (_, _, commentId, _, _) =>
            {
                await using var verificationDb = CreateDbContext(databaseName);
                Assert.IsNotNull(await verificationDb.TaskTrackerTaskComments.SingleOrDefaultAsync(comment => comment.Id == commentId));
                Assert.AreEqual(1, await verificationDb.TaskTrackerProcessedEmails.CountAsync());
            });

        var worker = CreateWorker(databaseName, notifierMock.Object);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage("message-comment-notify", "external@example.com", "External Sender"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        notifierMock.Verify(
            service => service.NotifyCommentCreatedAsync(42, 7, It.IsAny<int>(), "Mailbox:shared@atwell.com", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenRealtimeNotificationFails_KeepsCommentAndProcessedEmail()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-comment-notify-failure"))
            .ReturnsAsync([]);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var notifierMock = new Mock<ITaskTrackerRealtimeNotifier>();
        notifierMock
            .Setup(service => service.NotifyCommentCreatedAsync(42, 7, It.IsAny<int>(), "Mailbox:shared@atwell.com", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Realtime endpoint failed"));

        var worker = CreateWorker(databaseName, notifierMock.Object);

        await InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage("message-comment-notify-failure", "external@example.com", "External Sender"),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        Assert.AreEqual(1, await db.TaskTrackerTaskComments.CountAsync());
        Assert.AreEqual(1, await db.TaskTrackerProcessedEmails.CountAsync());
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenAttachmentUploadFails_RemovesTaskAndProcessedEmail()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-failure"))
            .ReturnsAsync([
                new Microsoft.Graph.Models.FileAttachment
                {
                    Name = "failed.txt",
                    ContentType = "text/plain",
                    ContentBytes = [1, 2, 3],
                    Size = 3,
                    IsInline = false
                }
            ]);

        var fileServiceMock = new Mock<IFileService>();
        fileServiceMock
            .Setup(service => service.UploadAttachment("task-tracker-attachments", It.IsAny<FileContent>(), null))
            .ThrowsAsync(new InvalidOperationException("Upload failed"));

        var worker = CreateWorker(databaseName);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage("message-task-failure", "external@example.com", "External Sender", hasAttachments: true),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None));

        Assert.AreEqual(0, await db.TaskTrackerTasks.CountAsync());
        Assert.AreEqual(0, await db.TaskTrackerProcessedEmails.CountAsync());
    }

    [TestMethod]
    public async Task CreateTaskFromEmailAsync_WhenAttachmentsImported_WritesAttachmentHistory()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-task-attachment-history"))
            .ReturnsAsync([
                new Microsoft.Graph.Models.FileAttachment
                {
                    Name = "scope.pdf",
                    ContentType = "application/pdf",
                    ContentBytes = [1, 2, 3],
                    Size = 3,
                    IsInline = false
                }
            ]);

        var fileServiceMock = new Mock<IFileService>();
        fileServiceMock
            .Setup(service => service.UploadAttachment("task-tracker-attachments", It.IsAny<FileContent>(), null))
            .Returns(async () =>
            {
                if (!await db.FileAttachments.AnyAsync(file => file.Id == 1))
                {
                    db.FileAttachments.Add(new DbFileAttachment
                    {
                        Id = 1,
                        UniqueId = Guid.NewGuid(),
                        FileName = "scope.pdf",
                        ContentType = "application/pdf",
                        AzureUri = "https://storage.example.com/scope.pdf"
                    });
                    await db.SaveChangesAsync();
                }

                return new FileAttachmentViewModel
                {
                    Id = 1,
                    UniqueId = Guid.NewGuid(),
                    FileName = "scope.pdf",
                    ContentType = "application/pdf",
                    AzureUri = "https://storage.example.com/scope.pdf"
                };
            });

        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "CreateTaskFromEmailAsync",
            CreateMessage("message-task-attachment-history", "external@example.com", "External Sender", hasAttachments: true),
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None);

        var history = await db.TaskTrackerTaskHistories
            .Where(item => item.ChangeType == "AddAttachment")
            .SingleAsync();

        Assert.AreEqual("scope.pdf", history.NewValue);
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenAttachmentUploadFails_RemovesCommentAndProcessedEmail()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-comment-failure"))
            .ReturnsAsync([
                new Microsoft.Graph.Models.FileAttachment
                {
                    Name = "failed.txt",
                    ContentType = "text/plain",
                    ContentBytes = [1, 2, 3],
                    Size = 3,
                    IsInline = false
                }
            ]);

        var fileServiceMock = new Mock<IFileService>();
        fileServiceMock
            .Setup(service => service.UploadAttachment("task-tracker-attachments", It.IsAny<FileContent>(), null))
            .ThrowsAsync(new InvalidOperationException("Upload failed"));

        var worker = CreateWorker(databaseName);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage("message-comment-failure", "external@example.com", "External Sender", hasAttachments: true),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None));

        Assert.AreEqual(0, await db.TaskTrackerTaskComments.CountAsync());
        Assert.AreEqual(0, await db.TaskTrackerProcessedEmails.CountAsync());
        Assert.AreEqual(1, await db.TaskTrackerTasks.CountAsync());
    }

    [TestMethod]
    public async Task CreateCommentFromEmailAsync_WhenProcessedEmailSaveFails_RemovesCommentAndTaskAttachments()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateFailingProcessedEmailSaveDbContext(databaseName, "message-comment-save-failure");
        SeedConnectedAdmin(db);
        SeedTask(db, 7);
        db.FileAttachments.Add(new DbFileAttachment
        {
            Id = 200,
            UniqueId = Guid.NewGuid(),
            FileName = "reply.txt",
            ContentType = "text/plain",
            AzureUri = "https://storage.example.com/reply.txt"
        });
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-comment-save-failure"))
            .ReturnsAsync([
                new Microsoft.Graph.Models.FileAttachment
                {
                    Name = "reply.txt",
                    ContentType = "text/plain",
                    ContentBytes = [1, 2, 3],
                    Size = 3,
                    IsInline = false
                }
            ]);

        var fileServiceMock = new Mock<IFileService>();
        fileServiceMock
            .Setup(service => service.UploadAttachment("task-tracker-attachments", It.IsAny<FileContent>(), null))
            .ReturnsAsync(new FileAttachmentViewModel
            {
                Id = 200,
                UniqueId = Guid.NewGuid(),
                FileName = "reply.txt",
                ContentType = "text/plain",
                AzureUri = "https://storage.example.com/reply.txt"
            });
        fileServiceMock
            .Setup(service => service.DeleteAttachment("task-tracker-attachments", 200))
            .Returns(async () =>
            {
                var attachment = await db.FileAttachments.FindAsync(200);
                if (attachment != null)
                {
                    db.FileAttachments.Remove(attachment);
                    await db.SaveChangesAsync();
                }

                return true;
            });

        var worker = CreateWorker(databaseName);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => InvokePrivateAsync(
            worker,
            "CreateCommentFromEmailAsync",
            CreateMessage("message-comment-save-failure", "external@example.com", "External Sender", hasAttachments: true),
            7,
            CreateConnection(),
            db,
            graphMock.Object,
            fileServiceMock.Object,
            "conversation-1",
            Now,
            Now,
            CancellationToken.None));

        var task = await db.TaskTrackerTasks.Include(item => item.FileAttachments).SingleAsync(item => item.Id == 7);

        Assert.AreEqual(0, await db.TaskTrackerTaskComments.CountAsync());
        Assert.AreEqual(0, await db.TaskTrackerProcessedEmails.CountAsync());
        Assert.AreEqual(0, task.FileAttachments.Count);
        fileServiceMock.Verify(service => service.DeleteAttachment("task-tracker-attachments", 200), Times.Once);
    }

    [TestMethod]
    public async Task ProcessAttachmentsAsync_SkipsInlineAttachments()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-4"))
            .ReturnsAsync([
                new Microsoft.Graph.Models.FileAttachment
                {
                    Name = "inline.png",
                    ContentType = "image/png",
                    ContentBytes = [1, 2, 3],
                    Size = 3,
                    IsInline = true
                }
            ]);

        var fileServiceMock = new Mock<IFileService>();
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "ProcessAttachmentsAsync",
            "message-4",
            "mailbox-user",
            7,
            db,
            graphMock.Object,
            fileServiceMock.Object,
            CancellationToken.None);

        var task = await db.TaskTrackerTasks.Include(item => item.FileAttachments).SingleAsync(item => item.Id == 7);

        Assert.AreEqual(0, task.FileAttachments.Count);
        fileServiceMock.Verify(
            service => service.UploadAttachment(It.IsAny<string>(), It.IsAny<FileContent>(), It.IsAny<string?>()),
            Times.Never);
    }

    [TestMethod]
    public async Task ProcessAttachmentsAsync_SkipsOversizedAttachments()
    {
        var databaseName = CreateDatabaseName();
        await using var db = CreateDbContext(databaseName);
        SeedTask(db, 7);
        await db.SaveChangesAsync();

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-5"))
            .ReturnsAsync([
                new Microsoft.Graph.Models.FileAttachment
                {
                    Name = "large.zip",
                    ContentType = "application/zip",
                    ContentBytes = [1, 2, 3],
                    Size = 26 * 1024 * 1024,
                    IsInline = false
                }
            ]);

        var fileServiceMock = new Mock<IFileService>();
        var worker = CreateWorker(databaseName);

        await InvokePrivateAsync(
            worker,
            "ProcessAttachmentsAsync",
            "message-5",
            "mailbox-user",
            7,
            db,
            graphMock.Object,
            fileServiceMock.Object,
            CancellationToken.None);

        var task = await db.TaskTrackerTasks.Include(item => item.FileAttachments).SingleAsync(item => item.Id == 7);

        Assert.AreEqual(0, task.FileAttachments.Count);
        fileServiceMock.Verify(
            service => service.UploadAttachment(It.IsAny<string>(), It.IsAny<FileContent>(), It.IsAny<string?>()),
            Times.Never);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenAllMessagesSucceed_AdvancesDeltaLinkAndLastPollUtc()
    {
        var databaseName = CreateDatabaseName();
        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            var connection = CreateConnection();
            connection.DeltaLink = "old-delta";
            db.TaskTrackerProjectMailboxConnections.Add(connection);
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", "old-delta"))
            .ReturnsAsync(([CreateMessage("message-6", "external@example.com", "External Sender")], "new-delta"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            CreateConnection(deltaLink: "old-delta"),
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("new-delta", savedConnection.DeltaLink);
        Assert.IsTrue(savedConnection.LastPollUtc.HasValue);
        graphMock.Verify(service => service.DeleteMailboxMessageAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenDeltaReturnsRemovedMessage_SkipsTombstoneAndAdvancesDeltaLink()
    {
        var databaseName = CreateDatabaseName();
        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            var connection = CreateConnection();
            connection.DeltaLink = "old-delta";
            db.TaskTrackerProjectMailboxConnections.Add(connection);
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", "old-delta"))
            .ReturnsAsync(([CreateMessage("message-removed", "external@example.com", "External Sender", isRemoved: true)], "new-delta"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            CreateConnection(deltaLink: "old-delta"),
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("new-delta", savedConnection.DeltaLink);
        Assert.IsTrue(savedConnection.LastPollUtc.HasValue);
        Assert.AreEqual(0, await verificationDb.TaskTrackerTasks.CountAsync());
        Assert.AreEqual(0, await verificationDb.TaskTrackerTaskComments.CountAsync());
        Assert.AreEqual(0, await verificationDb.TaskTrackerProcessedEmails.CountAsync());
        graphMock.Verify(service => service.DeleteMailboxMessageAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenMessageProcessingFails_DoesNotAdvanceDeltaLinkOrLastPollUtc()
    {
        var databaseName = CreateDatabaseName();
        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            var connection = CreateConnection();
            connection.DeltaLink = "old-delta";
            db.TaskTrackerProjectMailboxConnections.Add(connection);
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", "old-delta"))
            .ReturnsAsync(([CreateMessage("message-7", "external@example.com", "External Sender", hasAttachments: true)], "new-delta"));
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-7"))
            .ThrowsAsync(new InvalidOperationException("Attachment download failed"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            CreateConnection(deltaLink: "old-delta"),
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("old-delta", savedConnection.DeltaLink);
        Assert.IsNull(savedConnection.LastPollUtc);
        graphMock.Verify(service => service.DeleteMailboxMessageAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenProcessedEmailDuplicateOccursInTransaction_AdvancesDeltaLinkAndLastPollUtc()
    {
        var databaseName = CreateDatabaseName();
        TaskTrackerProjectMailboxConnection pollConnection;

        await using (var db = CreateDbContext(databaseName))
        {
            pollConnection = await SeedMailboxConnectionAsync(db, deltaLink: "old-delta");
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", "old-delta"))
            .ReturnsAsync(([CreateMessage("message-duplicate-delta", "external@example.com", "External Sender")], "new-delta"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(
            () => CreateDuplicateProcessedEmailDbContext(databaseName, "message-duplicate-delta"),
            graphMock.Object,
            fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            pollConnection,
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("new-delta", savedConnection.DeltaLink);
        Assert.IsTrue(savedConnection.LastPollUtc.HasValue);
        Assert.AreEqual(0, await verificationDb.TaskTrackerTasks.CountAsync());
        Assert.AreEqual(1, await verificationDb.TaskTrackerProcessedEmails.CountAsync());
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenBootstrapProcessedEmailDuplicateOccursInTransaction_SavesDeltaToken()
    {
        const long startUtc = 1740787200000;
        var databaseName = CreateDatabaseName();
        TaskTrackerProjectMailboxConnection pollConnection;

        await using (var db = CreateDbContext(databaseName))
        {
            pollConnection = await SeedMailboxConnectionAsync(db, initialImportStartUtc: startUtc);
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesPageAsync("mailbox-user", startUtc, false, It.IsAny<int>(), true, null))
            .ReturnsAsync((
                [
                    CreateMessage("message-duplicate-bootstrap", "external@example.com", "External Sender")
                ],
                (string?)null));
        graphMock
            .Setup(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", startUtc))
            .ReturnsAsync(([], "new-delta"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(
            () => CreateDuplicateProcessedEmailDbContext(databaseName, "message-duplicate-bootstrap"),
            graphMock.Object,
            fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            pollConnection,
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("new-delta", savedConnection.DeltaLink);
        Assert.IsTrue(savedConnection.LastPollUtc.HasValue);
        Assert.AreEqual(0, await verificationDb.TaskTrackerTasks.CountAsync());
        Assert.AreEqual(1, await verificationDb.TaskTrackerProcessedEmails.CountAsync());
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenDeleteProcessedEmailsEnabled_DeletesTaskCreationEmail()
    {
        var databaseName = CreateDatabaseName();
        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            db.TaskTrackerProjectMailboxConnections.Add(CreateConnection(deltaLink: "old-delta", deleteProcessedEmails: true));
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", "old-delta"))
            .ReturnsAsync(([CreateMessage("message-delete-task", "external@example.com", "External Sender")], "new-delta"));
        graphMock
            .Setup(service => service.DeleteMailboxMessageAsync("mailbox-user", "message-delete-task"))
            .Returns(Task.CompletedTask);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            CreateConnection(deltaLink: "old-delta", deleteProcessedEmails: true),
            scope.ServiceProvider,
            CancellationToken.None);

        graphMock.Verify(service => service.DeleteMailboxMessageAsync("mailbox-user", "message-delete-task"), Times.Once);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenDeleteProcessedEmailsEnabled_DeletesReplyEmail()
    {
        var databaseName = CreateDatabaseName();
        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            db.TaskTrackerTasks.Add(new TaskTrackerTask
            {
                Id = 7,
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
            db.TaskTrackerProjectMailboxConnections.Add(CreateConnection(deltaLink: "old-delta", deleteProcessedEmails: true));
            db.TaskTrackerProcessedEmails.Add(new TaskTrackerProcessedEmail
            {
                Id = 1,
                MailboxConnectionId = 50,
                MessageId = "message-original",
                ConversationId = "conversation-1",
                InternetMessageId = "<message-original@example.com>",
                TaskId = 7,
                Subject = "Original",
                SenderEmail = "external@example.com",
                ReceivedUtc = Now,
                ProcessedUtc = Now
            });
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", "old-delta"))
            .ReturnsAsync(([CreateMessage("message-delete-reply", "external@example.com", "External Sender")], "new-delta"));
        graphMock
            .Setup(service => service.DeleteMailboxMessageAsync("mailbox-user", "message-delete-reply"))
            .Returns(Task.CompletedTask);

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            CreateConnection(deltaLink: "old-delta", deleteProcessedEmails: true),
            scope.ServiceProvider,
            CancellationToken.None);

        graphMock.Verify(service => service.DeleteMailboxMessageAsync("mailbox-user", "message-delete-reply"), Times.Once);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenDeleteMailboxFails_StillAdvancesDeltaLinkAndLastPollUtc()
    {
        var databaseName = CreateDatabaseName();
        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            db.TaskTrackerProjectMailboxConnections.Add(CreateConnection(deltaLink: "old-delta", deleteProcessedEmails: true));
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", "old-delta"))
            .ReturnsAsync(([CreateMessage("message-delete-fail", "external@example.com", "External Sender")], "new-delta"));
        graphMock
            .Setup(service => service.DeleteMailboxMessageAsync("mailbox-user", "message-delete-fail"))
            .ThrowsAsync(new InvalidOperationException("Delete failed"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            CreateConnection(deltaLink: "old-delta", deleteProcessedEmails: true),
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("new-delta", savedConnection.DeltaLink);
        Assert.IsTrue(savedConnection.LastPollUtc.HasValue);
        Assert.AreEqual(1, await verificationDb.TaskTrackerTasks.CountAsync());
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenOnlyNewEmailsEnabled_ProcessesMessagesReceivedAfterSetup()
    {
        var databaseName = CreateDatabaseName();
        const long createdUtc = 1740787200000;
        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            var seededConnection = CreateConnection(onlyNewEmails: true);
            seededConnection.CreatedUtc = createdUtc;
            db.TaskTrackerProjectMailboxConnections.Add(seededConnection);
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", createdUtc))
            .ReturnsAsync(([CreateMessage("message-after-setup", "external@example.com", "External Sender")], "new-delta"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);
        var pollConnection = CreateConnection(onlyNewEmails: true);
        pollConnection.CreatedUtc = createdUtc;

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            pollConnection,
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("new-delta", savedConnection.DeltaLink);
        Assert.IsTrue(savedConnection.LastPollUtc.HasValue);
        Assert.AreEqual(1, await verificationDb.TaskTrackerTasks.CountAsync());
        Assert.AreEqual(1, await verificationDb.TaskTrackerProcessedEmails.CountAsync());
        graphMock.Verify(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", createdUtc), Times.Once);
        graphMock.Verify(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", null), Times.Never);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenBootstrapBackfillEnabled_ProcessesDeltaInitializationMessagesBeforeSavingToken()
    {
        var databaseName = CreateDatabaseName();
        const long startUtc = 1740787200000;

        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            db.TaskTrackerProjectMailboxConnections.Add(CreateConnection(initialImportStartUtc: startUtc));
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesPageAsync("mailbox-user", startUtc, false, It.IsAny<int>(), true, null))
            .ReturnsAsync((
                [
                    CreateMessage("message-backfill", "external@example.com", "External Sender")
                ],
                (string?)null));
        graphMock
            .Setup(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", startUtc))
            .ReturnsAsync((
                [
                    CreateMessage("message-during-bootstrap", "external@example.com", "External Sender")
                ],
                "new-delta"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            CreateConnection(initialImportStartUtc: startUtc),
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("new-delta", savedConnection.DeltaLink);
        Assert.IsTrue(savedConnection.LastPollUtc.HasValue);
        Assert.AreEqual(1, await verificationDb.TaskTrackerTasks.CountAsync());
        Assert.AreEqual(1, await verificationDb.TaskTrackerTaskComments.CountAsync());
        Assert.AreEqual(2, await verificationDb.TaskTrackerProcessedEmails.CountAsync());
        graphMock.Verify(service => service.GetMailboxMessagesPageAsync("mailbox-user", startUtc, false, It.IsAny<int>(), true, null), Times.Once);
        graphMock.Verify(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", startUtc), Times.Once);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenBootstrapProcessingFails_DoesNotInitializeDelta()
    {
        var databaseName = CreateDatabaseName();
        const long startUtc = 1740787200000;

        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            db.TaskTrackerProjectMailboxConnections.Add(CreateConnection(initialImportStartUtc: startUtc));
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesPageAsync("mailbox-user", startUtc, false, It.IsAny<int>(), true, null))
            .ReturnsAsync((
                [
                    CreateMessage("message-bootstrap-fail", "external@example.com", "External Sender", hasAttachments: true)
                ],
                (string?)null));
        graphMock
            .Setup(service => service.GetMessageAttachmentsAsync("mailbox-user", "message-bootstrap-fail"))
            .ThrowsAsync(new InvalidOperationException("Attachment download failed"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            CreateConnection(initialImportStartUtc: startUtc),
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.IsNull(savedConnection.DeltaLink);
        Assert.IsNull(savedConnection.LastPollUtc);
        Assert.AreEqual(0, await verificationDb.TaskTrackerTasks.CountAsync());
        graphMock.Verify(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", startUtc), Times.Never);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenDeltaLinkExpires_ReplaysMessagesSinceLastPoll()
    {
        var databaseName = CreateDatabaseName();
        const long lastPollUtc = 1740787200000;

        await using (var db = CreateDbContext(databaseName))
        {
            SeedConnectedAdmin(db);
            var connection = CreateConnection(deltaLink: "old-delta", onlyNewEmails: true);
            connection.LastPollUtc = lastPollUtc;
            db.TaskTrackerProjectMailboxConnections.Add(connection);
            await db.SaveChangesAsync();
        }

        var graphMock = new Mock<IGraphServiceClientWrapper>();
        graphMock
            .Setup(service => service.GetMailboxMessagesDeltaAsync("mailbox-user", "old-delta"))
            .ThrowsAsync(new ApiException("Gone")
            {
                ResponseStatusCode = (int)HttpStatusCode.Gone
            });
        graphMock
            .Setup(service => service.GetMailboxMessagesPageAsync("mailbox-user", lastPollUtc, false, It.IsAny<int>(), true, null))
            .ReturnsAsync((
                [
                    CreateMessage("message-after-expiry", "external@example.com", "External Sender")
                ],
                (string?)null));
        graphMock
            .Setup(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", lastPollUtc))
            .ReturnsAsync(([], "new-delta"));

        var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
        var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);
        var pollConnection = CreateConnection(deltaLink: "old-delta", onlyNewEmails: true);
        pollConnection.LastPollUtc = lastPollUtc;

        await using var scope = serviceProvider.CreateAsyncScope();
        await InvokePrivateAsync(
            worker,
            "PollSingleMailboxAsync",
            pollConnection,
            scope.ServiceProvider,
            CancellationToken.None);

        await using var verificationDb = CreateDbContext(databaseName);
        var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

        Assert.AreEqual("new-delta", savedConnection.DeltaLink);
        Assert.IsTrue(savedConnection.LastPollUtc.HasValue);
        Assert.AreEqual(1, await verificationDb.TaskTrackerTasks.CountAsync());
        graphMock.Verify(service => service.GetMailboxMessagesPageAsync("mailbox-user", lastPollUtc, false, It.IsAny<int>(), true, null), Times.Once);
        graphMock.Verify(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", lastPollUtc), Times.Once);
    }

    [TestMethod]
    public async Task PollSingleMailboxAsync_WhenBootstrapRequiresMultiplePasses_PersistsContinuationThenInitializesDelta()
    {
        var databaseName = CreateDatabaseName();
        const long startUtc = 1740787200000;
        const string continuationLink = "https://graph.microsoft.com/v1.0/users/mailbox-user/messages?$skiptoken=next-page";
        var originalBootstrapLimit = GetPrivateStaticField<int>(typeof(EmailToTaskWorker), "MaxBootstrapMessages");
        SetPrivateStaticField(typeof(EmailToTaskWorker), "MaxBootstrapMessages", 1);

        try
        {
            await using (var db = CreateDbContext(databaseName))
            {
                SeedConnectedAdmin(db);
                db.TaskTrackerProjectMailboxConnections.Add(CreateConnection(initialImportStartUtc: startUtc));
                await db.SaveChangesAsync();
            }

            var graphMock = new Mock<IGraphServiceClientWrapper>();
            graphMock
                .Setup(service => service.GetMailboxMessagesPageAsync("mailbox-user", startUtc, false, 1, true, null))
                .ReturnsAsync((
                    [
                        CreateMessage("message-page-1", "external@example.com", "External Sender")
                    ],
                    continuationLink));
            graphMock
                .Setup(service => service.GetMailboxMessagesPageAsync("mailbox-user", startUtc, false, 1, true, continuationLink))
                .ReturnsAsync((
                    [
                        CreateMessage("message-page-2", "external@example.com", "External Sender")
                    ],
                    (string?)null));
            graphMock
                .Setup(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", startUtc))
                .ReturnsAsync(([], "new-delta"));

            var fileServiceMock = new Mock<IFileService>(MockBehavior.Strict);
            var (worker, serviceProvider) = CreateWorkerWithServices(databaseName, graphMock.Object, fileServiceMock.Object);

            await using (var scope = serviceProvider.CreateAsyncScope())
            {
                await InvokePrivateAsync(
                    worker,
                    "PollSingleMailboxAsync",
                    CreateConnection(initialImportStartUtc: startUtc),
                    scope.ServiceProvider,
                    CancellationToken.None);
            }

            await using (var verificationDb = CreateDbContext(databaseName))
            {
                var savedConnection = await verificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();
                Assert.AreEqual($"bootstrap:{continuationLink}", savedConnection.DeltaLink);
                Assert.AreEqual(1, await verificationDb.TaskTrackerTasks.CountAsync());
            }

            await using (var scope = serviceProvider.CreateAsyncScope())
            {
                await InvokePrivateAsync(
                    worker,
                    "PollSingleMailboxAsync",
                    CreateConnection(initialImportStartUtc: startUtc, deltaLink: $"bootstrap:{continuationLink}"),
                    scope.ServiceProvider,
                    CancellationToken.None);
            }

            await using var finalVerificationDb = CreateDbContext(databaseName);
            var finalConnection = await finalVerificationDb.TaskTrackerProjectMailboxConnections.SingleAsync();

            Assert.AreEqual("new-delta", finalConnection.DeltaLink);
            Assert.IsTrue(finalConnection.LastPollUtc.HasValue);
            Assert.AreEqual(1, await finalVerificationDb.TaskTrackerTasks.CountAsync());
            Assert.AreEqual(1, await finalVerificationDb.TaskTrackerTaskComments.CountAsync());
            Assert.AreEqual(2, await finalVerificationDb.TaskTrackerProcessedEmails.CountAsync());
            graphMock.Verify(service => service.GetMailboxMessagesPageAsync("mailbox-user", startUtc, false, 1, true, null), Times.Once);
            graphMock.Verify(service => service.GetMailboxMessagesPageAsync("mailbox-user", startUtc, false, 1, true, continuationLink), Times.Once);
            graphMock.Verify(service => service.InitializeMailboxMessagesDeltaAsync("mailbox-user", startUtc), Times.Once);
        }
        finally
        {
            SetPrivateStaticField(typeof(EmailToTaskWorker), "MaxBootstrapMessages", originalBootstrapLimit);
        }
    }

    private static EmailToTaskWorker CreateWorker(string databaseName, ITaskTrackerRealtimeNotifier? notifier = null)
    {
        var services = new ServiceCollection();
        services.AddDbContext<UnifiedPlatformDataContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddSingleton(CreateDefaultUserService());
        services.AddSingleton(CreateDefaultEntraUserService());
        var serviceProvider = services.BuildServiceProvider();
        var scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();

        return new EmailToTaskWorker(
            scopeFactory,
            notifier ?? Mock.Of<ITaskTrackerRealtimeNotifier>(),
            Mock.Of<ILogger<EmailToTaskWorker>>());
    }

    private static (EmailToTaskWorker Worker, ServiceProvider ServiceProvider) CreateWorkerWithServices(
        string databaseName,
        IGraphServiceClientWrapper graphServiceClientWrapper,
        IFileService fileService,
        IUserService? userService = null,
        IEntraUserService? entraUserService = null,
        ITaskTrackerRealtimeNotifier? notifier = null)
    {
        var services = new ServiceCollection();
        services.AddDbContext<UnifiedPlatformDataContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddSingleton(graphServiceClientWrapper);
        services.AddSingleton(fileService);
        services.AddSingleton(userService ?? CreateDefaultUserService());
        services.AddSingleton(entraUserService ?? CreateDefaultEntraUserService());
        var serviceProvider = services.BuildServiceProvider();
        var scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();

        return (new EmailToTaskWorker(
            scopeFactory,
            notifier ?? Mock.Of<ITaskTrackerRealtimeNotifier>(),
            Mock.Of<ILogger<EmailToTaskWorker>>()), serviceProvider);
    }

    private static (EmailToTaskWorker Worker, ServiceProvider ServiceProvider) CreateWorkerWithServices(
        Func<UnifiedPlatformDataContext> dbContextFactory,
        IGraphServiceClientWrapper graphServiceClientWrapper,
        IFileService fileService,
        IUserService? userService = null,
        IEntraUserService? entraUserService = null,
        ITaskTrackerRealtimeNotifier? notifier = null)
    {
        var services = new ServiceCollection();
        services.AddScoped<UnifiedPlatformDataContext>(_ => dbContextFactory());
        services.AddSingleton(graphServiceClientWrapper);
        services.AddSingleton(fileService);
        services.AddSingleton(userService ?? CreateDefaultUserService());
        services.AddSingleton(entraUserService ?? CreateDefaultEntraUserService());
        var serviceProvider = services.BuildServiceProvider();
        var scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();

        return (new EmailToTaskWorker(
            scopeFactory,
            notifier ?? Mock.Of<ITaskTrackerRealtimeNotifier>(),
            Mock.Of<ILogger<EmailToTaskWorker>>()), serviceProvider);
    }

    private static UnifiedPlatformDataContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new UnifiedPlatformDataContext(options);
    }

    private static UnifiedPlatformDataContext CreateFailingProcessedEmailSaveDbContext(string databaseName, string failingMessageId)
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new FailingProcessedEmailSaveDbContext(options, failingMessageId);
    }

    private static UnifiedPlatformDataContext CreateDuplicateProcessedEmailDbContext(
        string databaseName,
        string failingMessageId)
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new DuplicateProcessedEmailDbContext(options, failingMessageId);
    }

    private static Message CreateMessage(
        string id,
        string senderEmail,
        string senderName,
        bool hasAttachments = false,
        bool isRemoved = false,
        string bodyHtml = "<p>Reply body</p>")
    {
        var message = new Message
        {
            Id = id,
            Subject = "Reply subject",
            ConversationId = "conversation-1",
            InternetMessageId = $"<{id}@example.com>",
            HasAttachments = hasAttachments,
            From = new Recipient
            {
                EmailAddress = new EmailAddress
                {
                    Address = senderEmail,
                    Name = senderName
                }
            },
            Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = bodyHtml
            },
            ReceivedDateTime = DateTimeOffset.UtcNow
        };

        if (isRemoved)
        {
            message.AdditionalData = new Dictionary<string, object>
            {
                ["@removed"] = new Dictionary<string, object>()
            };
        }

        return message;
    }

    private static TaskTrackerProjectMailboxConnection CreateConnection(
        string? deltaLink = null,
        bool deleteProcessedEmails = false,
        bool onlyNewEmails = false,
        long? initialImportStartUtc = null)
    {
        return new TaskTrackerProjectMailboxConnection
        {
            Id = 50,
            ProjectId = 42,
            MailboxEmail = "shared@atwell.com",
            MailboxDisplayName = "Shared Mailbox",
            MailboxUserId = "mailbox-user",
            ConnectedByEntraUserId = 1,
            DeltaLink = deltaLink,
            DeleteProcessedEmails = deleteProcessedEmails,
            OnlyNewEmails = onlyNewEmails,
            InitialImportStartUtc = initialImportStartUtc,
            IsEnabled = true,
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        };
    }

    private static void SeedConnectedAdmin(UnifiedPlatformDataContext db)
    {
        db.EntraUsers.Add(new EntraUser
        {
            Id = 1,
            EntraId = "connected-admin",
            Email = "admin@atwell.com",
            DisplayName = "Connected Admin",
            UserPrincipalName = "admin@atwell.com",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            LastSyncedUtc = Now,
            IsDeleted = false
        });
    }

    private static void SeedTask(UnifiedPlatformDataContext db, int taskId)
    {
        db.TaskTrackerTasks.Add(new TaskTrackerTask
        {
            Id = taskId,
            ProjectId = 42,
            OwnerEntraUserId = 1,
            Title = "Task from email",
            Description = "{\"type\":\"doc\",\"content\":[]}",
            Priority = "Medium",
            Status = "To Do",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false
        });
    }

    private static async Task<TaskTrackerProjectMailboxConnection> SeedMailboxConnectionAsync(
        UnifiedPlatformDataContext db,
        string? deltaLink = null,
        long? initialImportStartUtc = null)
    {
        var admin = new EntraUser
        {
            EntraId = "connected-admin",
            Email = "admin@atwell.com",
            DisplayName = "Connected Admin",
            UserPrincipalName = "admin@atwell.com",
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            LastSyncedUtc = Now,
            IsDeleted = false
        };
        db.EntraUsers.Add(admin);
        await db.SaveChangesAsync();

        var project = new TaskTrackerProject
        {
            Name = "Mailbox Project",
            Description = null,
            CreatedUtc = Now,
            CreatedBy = "seed",
            ModifiedUtc = Now,
            ModifiedBy = "seed",
            IsDeleted = false,
            IsArchived = false,
            SubTasksEnabled = true,
            SubTaskAssigneesEnabled = true
        };
        db.TaskTrackerProjects.Add(project);
        await db.SaveChangesAsync();

        var connection = CreateConnection(deltaLink: deltaLink, initialImportStartUtc: initialImportStartUtc);
        connection.Id = 0;
        connection.ProjectId = project.Id;
        connection.ConnectedByEntraUserId = admin.Id;
        db.TaskTrackerProjectMailboxConnections.Add(connection);
        await db.SaveChangesAsync();

        return new TaskTrackerProjectMailboxConnection
        {
            Id = connection.Id,
            ProjectId = connection.ProjectId,
            MailboxEmail = connection.MailboxEmail,
            MailboxDisplayName = connection.MailboxDisplayName,
            MailboxUserId = connection.MailboxUserId,
            ConnectedByEntraUserId = connection.ConnectedByEntraUserId,
            DeltaLink = connection.DeltaLink,
            DeleteProcessedEmails = connection.DeleteProcessedEmails,
            OnlyNewEmails = connection.OnlyNewEmails,
            InitialImportStartUtc = connection.InitialImportStartUtc,
            LastPollUtc = connection.LastPollUtc,
            IsEnabled = connection.IsEnabled,
            CreatedUtc = connection.CreatedUtc,
            CreatedBy = connection.CreatedBy,
            ModifiedUtc = connection.ModifiedUtc,
            ModifiedBy = connection.ModifiedBy,
            IsDeleted = connection.IsDeleted
        };
    }

    private static void SeedImportedComment(
        UnifiedPlatformDataContext db,
        int taskId,
        int commentId,
        string modifiedBy = nameof(EmailToTaskWorker),
        long? modifiedUtc = null)
    {
        var createdUtc = Now - 10_000;
        db.TaskTrackerTaskComments.Add(new TaskTrackerTaskComment
        {
            Id = commentId,
            TaskId = taskId,
            AuthorEntraUserId = 1,
            Content = "{\"type\":\"doc\",\"content\":[]}",
            CreatedUtc = createdUtc,
            CreatedBy = nameof(EmailToTaskWorker),
            ModifiedUtc = modifiedUtc ?? createdUtc,
            ModifiedBy = modifiedBy,
            IsDeleted = false
        });

        db.TaskTrackerProcessedEmails.Add(new TaskTrackerProcessedEmail
        {
            Id = commentId,
            MailboxConnectionId = 50,
            MessageId = $"prior-message-{commentId}",
            ConversationId = "conversation-1",
            InternetMessageId = $"<prior-message-{commentId}@example.com>",
            TaskId = taskId,
            CommentId = commentId,
            Subject = "Prior reply",
            SenderEmail = "admin@atwell.com",
            ReceivedUtc = createdUtc,
            ProcessedUtc = createdUtc
        });
    }

    private static async Task<T> InvokePrivateAsync<T>(EmailToTaskWorker worker, string methodName, params object[] parameters)
    {
        var method = typeof(EmailToTaskWorker).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method);

        var task = method.Invoke(worker, NormalizePrivateMethodParameters(methodName, parameters)) as Task<T>;
        Assert.IsNotNull(task);

        return await task;
    }

    private static async Task InvokePrivateAsync(EmailToTaskWorker worker, string methodName, params object[] parameters)
    {
        var method = typeof(EmailToTaskWorker).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method);

        var task = method.Invoke(worker, NormalizePrivateMethodParameters(methodName, parameters)) as Task;
        Assert.IsNotNull(task);

        await task;
    }

    private static object[] NormalizePrivateMethodParameters(string methodName, object[] parameters)
    {
        if (methodName == "ResolveEmailAuthorAsync" && parameters.Length == 4)
        {
            return [parameters[0], parameters[1], parameters[2], CreateDefaultUserService(), CreateDefaultEntraUserService(), parameters[3]];
        }

        if (methodName == "CreateCommentFromEmailAsync" && parameters.Length == 10)
        {
            return
            [
                parameters[0],
                parameters[1],
                parameters[2],
                parameters[3],
                parameters[4],
                parameters[5],
                CreateDefaultUserService(),
                CreateDefaultEntraUserService(),
                parameters[6],
                parameters[7],
                parameters[8],
                parameters[9]
            ];
        }

        if (methodName == "CreateTaskFromEmailAsync" && parameters.Length == 9)
        {
            return
            [
                parameters[0],
                parameters[1],
                parameters[2],
                parameters[3],
                parameters[4],
                CreateDefaultUserService(),
                CreateDefaultEntraUserService(),
                parameters[5],
                parameters[6],
                parameters[7],
                parameters[8]
            ];
        }

        return parameters;
    }

    private static IUserService CreateDefaultUserService()
    {
        var mock = new Mock<IUserService>(MockBehavior.Strict);
        mock.Setup(service => service.GetUserIdAsync(It.IsAny<string>())).ReturnsAsync((string?)null);
        mock.Setup(service => service.GetUserDetailsAsync(It.IsAny<string>())).ReturnsAsync((UserDetails?)null);
        return mock.Object;
    }

    private static IEntraUserService CreateDefaultEntraUserService()
    {
        return new Mock<IEntraUserService>(MockBehavior.Strict).Object;
    }

    private static T GetPrivateStaticField<T>(Type type, string fieldName)
    {
        var field = type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(field);
        return (T)field.GetValue(null)!;
    }

    private static void SetPrivateStaticField(Type type, string fieldName, object value)
    {
        var field = type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(field);
        field.SetValue(null, value);
    }

    private static string CreateDatabaseName()
    {
        return $"{nameof(EmailToTaskWorkerTests)}_{Guid.NewGuid():N}";
    }

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private sealed class FailingProcessedEmailSaveDbContext(
        DbContextOptions<UnifiedPlatformDataContext> options,
        string failingMessageId) : UnifiedPlatformDataContext(options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var shouldFail = ChangeTracker.Entries<TaskTrackerProcessedEmail>()
                .Any(entry => entry.State == EntityState.Added && entry.Entity.MessageId == failingMessageId);
            if (shouldFail)
            {
                throw new InvalidOperationException("Processed email save failed");
            }

            return base.SaveChangesAsync(cancellationToken);
        }
    }

    private sealed class DuplicateProcessedEmailDbContext(
        DbContextOptions<UnifiedPlatformDataContext> options,
        string failingMessageId) : UnifiedPlatformDataContext(options)
    {
        private readonly DbContextOptions<UnifiedPlatformDataContext> _options = options;
        private bool _duplicateSeeded;

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var pendingProcessedEmail = ChangeTracker.Entries<TaskTrackerProcessedEmail>()
                .Where(entry => entry.State == EntityState.Added && entry.Entity.MessageId == failingMessageId)
                .Select(entry => entry.Entity)
                .FirstOrDefault();
            if (pendingProcessedEmail != null && !_duplicateSeeded)
            {
                await using var duplicateDb = new UnifiedPlatformDataContext(_options);
                var alreadyExists = await duplicateDb.TaskTrackerProcessedEmails.AnyAsync(
                    item => item.MailboxConnectionId == pendingProcessedEmail.MailboxConnectionId
                        && item.MessageId == pendingProcessedEmail.MessageId,
                    cancellationToken);
                if (!alreadyExists)
                {
                    duplicateDb.TaskTrackerProcessedEmails.Add(new TaskTrackerProcessedEmail
                    {
                        MailboxConnectionId = pendingProcessedEmail.MailboxConnectionId,
                        MessageId = pendingProcessedEmail.MessageId,
                        ConversationId = pendingProcessedEmail.ConversationId,
                        InternetMessageId = pendingProcessedEmail.InternetMessageId,
                        Subject = pendingProcessedEmail.Subject,
                        SenderEmail = pendingProcessedEmail.SenderEmail,
                        ReceivedUtc = pendingProcessedEmail.ReceivedUtc,
                        ProcessedUtc = pendingProcessedEmail.ProcessedUtc
                    });
                    await duplicateDb.SaveChangesAsync(cancellationToken);
                }

                _duplicateSeeded = true;
                throw new DbUpdateException(
                    "Processed email save failed because a duplicate already exists.",
                    new ProcessedEmailDuplicateException("IX_ProcessedEmails_MessageId"));
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}
