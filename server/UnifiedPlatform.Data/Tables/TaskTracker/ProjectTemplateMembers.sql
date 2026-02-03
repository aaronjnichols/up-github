CREATE TABLE [TaskTracker].[ProjectTemplateMembers] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [TemplateId]      INT            NOT NULL,
    [EntraUserId]     INT            NOT NULL,
    [Role]            NVARCHAR (20)  DEFAULT 'User' NOT NULL,
    [CreatedUtc]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (100) NOT NULL,
    [ModifiedUtc]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (100) NOT NULL,
    [IsDeleted]       BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_ProjectTemplateMembers] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ProjectTemplateMembers_Templates] FOREIGN KEY ([TemplateId]) REFERENCES [TaskTracker].[ProjectTemplates] ([Id]),
    CONSTRAINT [FK_ProjectTemplateMembers_EntraUsers] FOREIGN KEY ([EntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [UQ_ProjectTemplateMembers_TemplateUser] UNIQUE ([TemplateId], [EntraUserId])
);

GO
CREATE INDEX [IX_ProjectTemplateMembers_EntraUserId]
    ON [TaskTracker].[ProjectTemplateMembers]([EntraUserId]);
