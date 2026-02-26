CREATE TABLE [TaskTracker].[StatusDefinitions]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [ProjectId] INT NULL,
    [OwnerEntraUserId] INT NULL,
    [Name] NVARCHAR (100) NOT NULL,
    [Color] NVARCHAR (7) NOT NULL,
    [SortOrder] INT DEFAULT 0 NOT NULL,
    [IsSystem] BIT DEFAULT 0 NOT NULL,
    [CreatedUtc] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (100) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (100) NOT NULL,
    [IsDeleted] BIT DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_StatusDefinitions] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_StatusDefinitions_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [TaskTracker].[Projects] ([Id]),
    CONSTRAINT [FK_StatusDefinitions_EntraUsers] FOREIGN KEY ([OwnerEntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [CK_StatusDefinitions_OwnerOrProject] CHECK (([OwnerEntraUserId] IS NOT NULL
                                                             AND [ProjectId] IS NULL)
                                                            OR ([OwnerEntraUserId] IS NULL
                                                                AND [ProjectId] IS NOT NULL))
);


GO
CREATE INDEX [IX_StatusDefinitions_ProjectId]
    ON [TaskTracker].[StatusDefinitions]([ProjectId]);


GO
CREATE INDEX [IX_StatusDefinitions_OwnerEntraUserId]
    ON [TaskTracker].[StatusDefinitions]([OwnerEntraUserId]);


GO
CREATE UNIQUE INDEX [UQ_StatusDefinitions_ProjectName]
    ON [TaskTracker].[StatusDefinitions]([ProjectId], [Name]) WHERE [IsDeleted] = 0 AND [ProjectId] IS NOT NULL;


GO
CREATE UNIQUE INDEX [UQ_StatusDefinitions_OwnerName]
    ON [TaskTracker].[StatusDefinitions]([OwnerEntraUserId], [Name]) WHERE [IsDeleted] = 0 AND [OwnerEntraUserId] IS NOT NULL;
