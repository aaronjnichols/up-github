CREATE TABLE [TaskTracker].[Tags] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [Name]            NVARCHAR (50)  NOT NULL,
    [Color]           NVARCHAR (20)  NULL,
    [OwnerEntraUserId] INT            NULL,
    [ProjectId]       INT            NULL,
    [CreatedUtc]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (100) NOT NULL,
    [ModifiedUtc]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (100) NOT NULL,
    [IsDeleted]       BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_Tags] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Tags_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [TaskTracker].[Projects] ([Id]),
    CONSTRAINT [FK_Tags_EntraUsers] FOREIGN KEY ([OwnerEntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [CK_Tags_OwnerOrProject] CHECK (([OwnerEntraUserId] IS NOT NULL
                                                AND [ProjectId] IS NULL)
                                               OR ([OwnerEntraUserId] IS NULL
                                                   AND [ProjectId] IS NOT NULL))
);


GO
CREATE UNIQUE NONCLUSTERED INDEX [UQ_Tags_UserName]
    ON [TaskTracker].[Tags]([OwnerEntraUserId], [Name])
    WHERE [OwnerEntraUserId] IS NOT NULL AND [IsDeleted] = 0;


GO
CREATE UNIQUE NONCLUSTERED INDEX [UQ_Tags_ProjectName]
    ON [TaskTracker].[Tags]([ProjectId], [Name])
    WHERE [ProjectId] IS NOT NULL AND [IsDeleted] = 0;


GO
CREATE INDEX [IX_Tags_OwnerEntraUserId]
    ON [TaskTracker].[Tags]([OwnerEntraUserId]);

GO
CREATE INDEX [IX_Tags_ProjectId]
    ON [TaskTracker].[Tags]([ProjectId]);
