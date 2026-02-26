CREATE TABLE [TaskTracker].[ProjectTemplateTasks] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [TemplateId]      INT            NOT NULL,
    [Title]           NVARCHAR (200) NOT NULL,
    [Description]     NVARCHAR (MAX) NULL,
    [Priority]        NVARCHAR (20)  DEFAULT 'Medium' NOT NULL,
    [Status]          NVARCHAR (30)  DEFAULT 'To Do' NOT NULL,
    [RelativeDueDateDays] INT          NULL,
    [TagsJson]        NVARCHAR (MAX) NULL,
    [CustomFieldValuesJson] NVARCHAR (MAX) NULL,
    [CreatedUtc]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (100) NOT NULL,
    [ModifiedUtc]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (100) NOT NULL,
    [IsDeleted]       BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_ProjectTemplateTasks] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ProjectTemplateTasks_Templates] FOREIGN KEY ([TemplateId]) REFERENCES [TaskTracker].[ProjectTemplates] ([Id])
);

GO
CREATE INDEX [IX_ProjectTemplateTasks_TemplateId]
    ON [TaskTracker].[ProjectTemplateTasks]([TemplateId]);
