CREATE TABLE [TaskTracker].[ProjectMembers] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [ProjectId]       INT            NOT NULL,
    [EntraUserId]     INT            NOT NULL,
    [Role]            NVARCHAR (20)  DEFAULT 'User' NOT NULL,
    [CreatedUtc]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (100) NOT NULL,
    [ModifiedUtc]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (100) NOT NULL,
    [IsDeleted]       BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_ProjectMembers] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ProjectMembers_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [TaskTracker].[Projects] ([Id]),
    CONSTRAINT [FK_ProjectMembers_EntraUsers] FOREIGN KEY ([EntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [UQ_ProjectMembers_ProjectUser] UNIQUE ([ProjectId], [EntraUserId])
);

GO
CREATE INDEX [IX_ProjectMembers_EntraUserId]
    ON [TaskTracker].[ProjectMembers]([EntraUserId]);
