CREATE TABLE [TaskTracker].[TaskAssignees] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [TaskId]          INT            NOT NULL,
    [EntraUserId]     INT            NOT NULL,
    [CreatedUtc]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (100) NOT NULL,
    [ModifiedUtc]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (100) NOT NULL,
    [IsDeleted]       BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_TaskAssignees] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_TaskAssignees_Tasks] FOREIGN KEY ([TaskId]) REFERENCES [TaskTracker].[Tasks] ([Id]),
    CONSTRAINT [FK_TaskAssignees_EntraUsers] FOREIGN KEY ([EntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [UQ_TaskAssignees_TaskUser] UNIQUE ([TaskId], [EntraUserId])
);

GO
CREATE INDEX [IX_TaskAssignees_EntraUserId]
    ON [TaskTracker].[TaskAssignees]([EntraUserId]);
