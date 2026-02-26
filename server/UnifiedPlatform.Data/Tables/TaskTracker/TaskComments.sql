CREATE TABLE [TaskTracker].[TaskComments] (
    [Id]                   INT            IDENTITY (1, 1) NOT NULL,
    [TaskId]               INT            NOT NULL,
    [AuthorEntraUserId]    INT            NOT NULL,
    [Content]              NVARCHAR (MAX) NOT NULL,
    [CreatedUtc]           BIGINT         NOT NULL,
    [CreatedBy]            NVARCHAR (100) NOT NULL,
    [ModifiedUtc]          BIGINT         NOT NULL,
    [ModifiedBy]           NVARCHAR (100) NOT NULL,
    [IsDeleted]            BIT            DEFAULT 0 NOT NULL,
    [DeletedByEntraUserId] INT            NULL,
    CONSTRAINT [PK_TaskComments] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_TaskComments_Tasks] FOREIGN KEY ([TaskId])
        REFERENCES [TaskTracker].[Tasks] ([Id]),
    CONSTRAINT [FK_TaskComments_Author] FOREIGN KEY ([AuthorEntraUserId])
        REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [FK_TaskComments_DeletedBy] FOREIGN KEY ([DeletedByEntraUserId])
        REFERENCES [dbo].[EntraUsers] ([Id])
);
GO
CREATE INDEX [IX_TaskComments_TaskId]
    ON [TaskTracker].[TaskComments]([TaskId]);
