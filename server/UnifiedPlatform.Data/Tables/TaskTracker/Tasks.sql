CREATE TABLE [TaskTracker].[Tasks] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [ProjectId]       INT            NULL,
    [OwnerEntraUserId] INT            NOT NULL,
    [RequestorEntraUserId] INT            NULL,
    [RequestorEmail]   NVARCHAR (256) NULL,
    [Title]           NVARCHAR (200) NOT NULL,
    [Description]     NVARCHAR (MAX) NULL,
    [DueDate]         DATETIME2      NULL,
    [Priority]        NVARCHAR (20)  DEFAULT 'Medium' NOT NULL,
    [Status]          NVARCHAR (30)  DEFAULT 'To Do' NOT NULL,
    [CreatedUtc]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (100) NOT NULL,
    [ModifiedUtc]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (100) NOT NULL,
    [CompletedAt]     DATETIME2      NULL,
    [CompletedBy]     NVARCHAR (100) NULL,
    [IsDeleted]       BIT            DEFAULT 0 NOT NULL,
    [OrderIndex]      INT            NULL,
    [ParentTaskId]    INT            NULL,
    CONSTRAINT [PK_Tasks] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Tasks_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [TaskTracker].[Projects] ([Id]),
    CONSTRAINT [FK_Tasks_EntraUsers] FOREIGN KEY ([OwnerEntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [FK_Tasks_RequestorEntraUsers] FOREIGN KEY ([RequestorEntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [FK_Tasks_ParentTask] FOREIGN KEY ([ParentTaskId]) REFERENCES [TaskTracker].[Tasks] ([Id])
);


GO
CREATE INDEX [IX_Tasks_ProjectId]
    ON [TaskTracker].[Tasks]([ProjectId]);


GO
CREATE INDEX [IX_Tasks_OwnerEntraUserId]
    ON [TaskTracker].[Tasks]([OwnerEntraUserId]);


GO
CREATE INDEX [IX_Tasks_RequestorEntraUserId]
    ON [TaskTracker].[Tasks]([RequestorEntraUserId]);


GO
CREATE INDEX [IX_Tasks_ProjectId_OrderIndex]
    ON [TaskTracker].[Tasks]([ProjectId], [OrderIndex]);


GO
CREATE INDEX [IX_Tasks_ParentTaskId]
    ON [TaskTracker].[Tasks]([ParentTaskId]);

