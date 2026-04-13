CREATE TABLE [TaskTracker].[ProcessedEmails] (
    [Id]                  INT            IDENTITY (1, 1) NOT NULL,
    [MailboxConnectionId] INT            NOT NULL,
    [MessageId]           NVARCHAR (500) NOT NULL,
    [ConversationId]      NVARCHAR (500) NOT NULL,
    [InternetMessageId]   NVARCHAR (500) NULL,
    [TaskId]              INT            NULL,
    [CommentId]           INT            NULL,
    [Subject]             NVARCHAR (500) NULL,
    [SenderEmail]         NVARCHAR (320) NULL,
    [ReceivedUtc]         BIGINT         NOT NULL,
    [ProcessedUtc]        BIGINT         NOT NULL,
    CONSTRAINT [PK_ProcessedEmails] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ProcessedEmails_Comments] FOREIGN KEY ([CommentId])
        REFERENCES [TaskTracker].[TaskComments] ([Id]),
    CONSTRAINT [FK_ProcessedEmails_MailboxConnections] FOREIGN KEY ([MailboxConnectionId])
        REFERENCES [TaskTracker].[ProjectMailboxConnections] ([Id]),
    CONSTRAINT [FK_ProcessedEmails_Tasks] FOREIGN KEY ([TaskId])
        REFERENCES [TaskTracker].[Tasks] ([Id])
);
GO

CREATE UNIQUE INDEX [IX_ProcessedEmails_MessageId]
    ON [TaskTracker].[ProcessedEmails]([MailboxConnectionId], [MessageId]);
GO

CREATE INDEX [IX_ProcessedEmails_ConversationId]
    ON [TaskTracker].[ProcessedEmails]([MailboxConnectionId], [ConversationId]);
GO
