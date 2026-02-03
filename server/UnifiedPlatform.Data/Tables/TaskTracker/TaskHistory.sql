CREATE TABLE [TaskTracker].[TaskHistory] (
    [Id]                   INT            IDENTITY (1, 1) NOT NULL,
    [TaskId]               INT            NOT NULL,
    [ChangeType]           NVARCHAR (50)  NOT NULL,
    [Field]                NVARCHAR (50)  NULL,
    [OldValue]             NVARCHAR (MAX) NULL,
    [NewValue]             NVARCHAR (MAX) NULL,
    [ChangedByEntraUserId] INT            NOT NULL,
    [ChangedAtUtc]         BIGINT         NOT NULL,
    CONSTRAINT [PK_TaskHistory] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_TaskHistory_Tasks] FOREIGN KEY ([TaskId]) REFERENCES [TaskTracker].[Tasks] ([Id]),
    CONSTRAINT [FK_TaskHistory_EntraUsers] FOREIGN KEY ([ChangedByEntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id])
);


GO
CREATE INDEX [IX_TaskHistory_TaskId]
    ON [TaskTracker].[TaskHistory]([TaskId]);
