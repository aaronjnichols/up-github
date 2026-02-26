CREATE TABLE [TaskTracker].[UserSettings]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [EntraUserId] INT NOT NULL,
    [SubTasksEnabled] BIT NOT NULL DEFAULT 0,
    [HideSubTasksInBoard] BIT NOT NULL DEFAULT 0,
    [CreatedUtc] BIGINT NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_UserSettings_EntraUsers] FOREIGN KEY ([EntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [UQ_UserSettings_EntraUserId] UNIQUE ([EntraUserId])
);


GO
CREATE INDEX [IX_UserSettings_EntraUserId]
    ON [TaskTracker].[UserSettings]([EntraUserId]);
