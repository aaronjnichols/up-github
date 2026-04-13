CREATE TABLE [TaskTracker].[ProjectMailboxConnections]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [ProjectId] INT NOT NULL,
    [MailboxEmail] NVARCHAR (320) NOT NULL,
    [MailboxDisplayName] NVARCHAR (200) NULL,
    [MailboxUserId] NVARCHAR (100) NOT NULL,
    [ConnectedByEntraUserId] INT NOT NULL,
    [DeltaLink] NVARCHAR (MAX) NULL,
    [LastPollUtc] BIGINT NULL,
    [DeleteProcessedEmails] BIT DEFAULT ((0)) NOT NULL,
    [OnlyNewEmails] BIT DEFAULT ((0)) NOT NULL,
    [InitialImportStartUtc] BIGINT NULL,
    [IsEnabled] BIT DEFAULT ((1)) NOT NULL,
    [CreatedUtc] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (100) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (100) NOT NULL,
    [IsDeleted] BIT DEFAULT ((0)) NOT NULL,
    CONSTRAINT [PK_ProjectMailboxConnections] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ProjectMailboxConnections_EntraUsers] FOREIGN KEY ([ConnectedByEntraUserId])
        REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [FK_ProjectMailboxConnections_Projects] FOREIGN KEY ([ProjectId])
        REFERENCES [TaskTracker].[Projects] ([Id])
);
GO

CREATE UNIQUE INDEX [UQ_ProjectMailboxConnections_Project]
    ON [TaskTracker].[ProjectMailboxConnections]([ProjectId])
    WHERE [IsDeleted] = 0;
GO

CREATE INDEX [IX_ProjectMailboxConnections_IsEnabled]
    ON [TaskTracker].[ProjectMailboxConnections]([IsEnabled])
    WHERE [IsDeleted] = 0;
GO
