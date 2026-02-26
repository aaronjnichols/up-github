CREATE TABLE [TaskTracker].[UserProjectOrder]
(
    [Id]          INT IDENTITY (1, 1) NOT NULL,
    [EntraUserId] INT NOT NULL,
    [ProjectId]   INT NOT NULL,
    [SortOrder]   INT NOT NULL,
    CONSTRAINT [PK_UserProjectOrder] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_UserProjectOrder_EntraUsers] FOREIGN KEY ([EntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [FK_UserProjectOrder_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [TaskTracker].[Projects] ([Id]),
    CONSTRAINT [UQ_UserProjectOrder_User_Project] UNIQUE ([EntraUserId], [ProjectId])
);

GO
CREATE INDEX [IX_UserProjectOrder_EntraUserId]
    ON [TaskTracker].[UserProjectOrder]([EntraUserId]);
