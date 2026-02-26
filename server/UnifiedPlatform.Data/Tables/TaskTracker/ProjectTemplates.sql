CREATE TABLE [TaskTracker].[ProjectTemplates] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [Name]        NVARCHAR (100) NOT NULL,
    [Description] NVARCHAR (500) NULL,
    [CustomFieldDefinitionsJson] NVARCHAR (MAX) NULL,
    [StatusDefinitionsJson] NVARCHAR (MAX) NULL,
    [TagsJson]    NVARCHAR (MAX) NULL,
    [ColumnConfigJson] NVARCHAR (MAX) NULL,
    [CreatedUtc]  BIGINT         NOT NULL,
    [CreatedBy]   NVARCHAR (100) NOT NULL,
    [ModifiedUtc] BIGINT         NOT NULL,
    [ModifiedBy]  NVARCHAR (100) NOT NULL,
    [IsDeleted]   BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_ProjectTemplates] PRIMARY KEY CLUSTERED ([Id] ASC)
);
