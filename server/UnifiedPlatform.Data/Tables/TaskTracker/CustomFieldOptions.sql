CREATE TABLE [TaskTracker].[CustomFieldOptions] (
    [Id]                      INT            IDENTITY (1, 1) NOT NULL,
    [CustomFieldDefinitionId] INT            NOT NULL,
    [Value]                   NVARCHAR (200) NOT NULL,
    [DisplayOrder]            INT            DEFAULT 0 NOT NULL,
    [CreatedUtc]              BIGINT         NOT NULL,
    [CreatedBy]               NVARCHAR (100) NOT NULL,
    [ModifiedUtc]             BIGINT         NOT NULL,
    [ModifiedBy]              NVARCHAR (100) NOT NULL,
    [IsDeleted]               BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_CustomFieldOptions] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_CustomFieldOptions_CustomFieldDefinitions] FOREIGN KEY ([CustomFieldDefinitionId]) REFERENCES [TaskTracker].[CustomFieldDefinitions] ([Id])
);


GO
CREATE INDEX [IX_CustomFieldOptions_CustomFieldDefinitionId]
    ON [TaskTracker].[CustomFieldOptions]([CustomFieldDefinitionId]);


GO
CREATE UNIQUE INDEX [UQ_CustomFieldOptions_DefinitionValue]
    ON [TaskTracker].[CustomFieldOptions]([CustomFieldDefinitionId], [Value]) WHERE [IsDeleted] = 0;
