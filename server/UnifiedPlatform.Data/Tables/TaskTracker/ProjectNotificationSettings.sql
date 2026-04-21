CREATE TABLE [TaskTracker].[ProjectNotificationSettings]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [ProjectId] INT NOT NULL,
    [EntraUserId] INT NOT NULL,
    [TaskAssignmentEmailEnabled] BIT NOT NULL DEFAULT 1,
    [CreatedUtc] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR(50) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR(50) NOT NULL,
    [IsDeleted] BIT NOT NULL DEFAULT 0,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ProjectNotificationSettings_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [TaskTracker].[Projects] ([Id]),
    CONSTRAINT [FK_ProjectNotificationSettings_EntraUsers] FOREIGN KEY ([EntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [UQ_ProjectNotificationSettings_ProjectId_EntraUserId] UNIQUE ([ProjectId], [EntraUserId])
);


GO
CREATE INDEX [IX_ProjectNotificationSettings_ProjectId_EntraUserId]
    ON [TaskTracker].[ProjectNotificationSettings]([ProjectId], [EntraUserId]);
