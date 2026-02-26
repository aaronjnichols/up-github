CREATE TABLE [TaskTracker].[ProjectTaskListColumnConfig]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [ProjectId] INT NULL,
    [OwnerEntraUserId] INT NULL,
    [ViewScope] NVARCHAR (20) NULL,
    [ColumnKey] NVARCHAR (100) NOT NULL,
    [IsVisible] BIT DEFAULT 1 NOT NULL,
    [SortOrder] INT NOT NULL,
    [CreatedUtc] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (100) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (100) NOT NULL,
    [IsDeleted] BIT DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_ProjectTaskListColumnConfig] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ProjectTaskListColumnConfig_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [TaskTracker].[Projects] ([Id]),
    CONSTRAINT [FK_ProjectTaskListColumnConfig_EntraUsers] FOREIGN KEY ([OwnerEntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [CK_ProjectTaskListColumnConfig_OwnerOrProject] CHECK (([OwnerEntraUserId] IS NOT NULL
        AND [ProjectId] IS NULL
        AND ([ViewScope] = N'Personal'
        OR [ViewScope] = N'Team'
        OR [ViewScope] IS NULL))
        OR ([OwnerEntraUserId] IS NULL
        AND [ProjectId] IS NOT NULL
        AND [ViewScope] IS NULL))
);


GO
CREATE INDEX [IX_ProjectTaskListColumnConfig_ProjectId]
    ON [TaskTracker].[ProjectTaskListColumnConfig]([ProjectId]);


GO
CREATE INDEX [IX_ProjectTaskListColumnConfig_OwnerEntraUserId]
    ON [TaskTracker].[ProjectTaskListColumnConfig]([OwnerEntraUserId]);


GO
CREATE UNIQUE INDEX [UQ_ProjectTaskListColumnConfig_ProjectColumn]
    ON [TaskTracker].[ProjectTaskListColumnConfig]([ProjectId], [ColumnKey]) WHERE [IsDeleted] = 0 AND [ProjectId] IS NOT NULL;


GO
CREATE UNIQUE INDEX [UQ_ProjectTaskListColumnConfig_OwnerColumn]
    ON [TaskTracker].[ProjectTaskListColumnConfig]([OwnerEntraUserId], [ViewScope], [ColumnKey]) WHERE [IsDeleted] = 0 AND [OwnerEntraUserId] IS NOT NULL;
