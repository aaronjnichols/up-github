CREATE TABLE [TaskTracker].[TaskTags] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [TaskId]      INT            NOT NULL,
    [TagId]       INT            NOT NULL,
    [CreatedUtc]  BIGINT         NOT NULL,
    [CreatedBy]   NVARCHAR (100) NOT NULL,
    [ModifiedUtc] BIGINT         NOT NULL,
    [ModifiedBy]  NVARCHAR (100) NOT NULL,
    [IsDeleted]   BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_TaskTags] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_TaskTags_Tasks] FOREIGN KEY ([TaskId]) REFERENCES [TaskTracker].[Tasks] ([Id]),
    CONSTRAINT [FK_TaskTags_Tags] FOREIGN KEY ([TagId]) REFERENCES [TaskTracker].[Tags] ([Id]),
    CONSTRAINT [UQ_TaskTags_TaskTag] UNIQUE ([TaskId], [TagId])
);


GO
CREATE INDEX [IX_TaskTags_TaskId]
    ON [TaskTracker].[TaskTags]([TaskId]);


GO
CREATE INDEX [IX_TaskTags_TagId]
    ON [TaskTracker].[TaskTags]([TagId]);

