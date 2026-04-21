CREATE TABLE [TaskTracker].[Projects]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [Name] NVARCHAR (100) NOT NULL,
    [Description] NVARCHAR (500) NULL,
    [CreatedUtc] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (100) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (100) NOT NULL,
    [IsDeleted] BIT DEFAULT 0 NOT NULL,
    [IsArchived] BIT DEFAULT 0 NOT NULL,
    [SubTasksEnabled] BIT DEFAULT 0 NOT NULL,
    [SubTaskAssigneesEnabled] BIT DEFAULT 1 NOT NULL,
    CONSTRAINT [PK_Projects] PRIMARY KEY CLUSTERED ([Id] ASC)
);
