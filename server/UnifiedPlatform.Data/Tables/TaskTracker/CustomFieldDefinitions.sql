CREATE TABLE [TaskTracker].[CustomFieldDefinitions]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [ProjectId] INT NULL,
    [OwnerEntraUserId] INT NULL,
    [Label] NVARCHAR (100) NOT NULL,
    [Description] NVARCHAR (500) NULL,
    [FieldType] NVARCHAR (20) NOT NULL,
    [IsRequired] BIT DEFAULT 0 NOT NULL,
    [DisplayOrder] INT DEFAULT 0 NOT NULL,
    [CreatedUtc] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (100) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (100) NOT NULL,
    [IsDeleted] BIT DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_CustomFieldDefinitions] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_CustomFieldDefinitions_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [TaskTracker].[Projects] ([Id]),
    CONSTRAINT [FK_CustomFieldDefinitions_EntraUsers] FOREIGN KEY ([OwnerEntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [CK_CustomFieldDefinitions_FieldType] CHECK ([FieldType] = N'Dropdown'
                                                            OR [FieldType] = N'Employee'
                                                            OR [FieldType] = N'Date'
                                                            OR [FieldType] = N'Number'
                                                            OR [FieldType] = N'Text'
                                                            OR [FieldType] = N'Boolean'),
    CONSTRAINT [CK_CustomFieldDefinitions_OwnerOrProject] CHECK (([OwnerEntraUserId] IS NOT NULL
                                                                  AND [ProjectId] IS NULL)
                                                                 OR ([OwnerEntraUserId] IS NULL
                                                                     AND [ProjectId] IS NOT NULL))
);


GO
CREATE INDEX [IX_CustomFieldDefinitions_ProjectId]
    ON [TaskTracker].[CustomFieldDefinitions]([ProjectId]);


GO
CREATE INDEX [IX_CustomFieldDefinitions_OwnerEntraUserId]
    ON [TaskTracker].[CustomFieldDefinitions]([OwnerEntraUserId]);


GO
CREATE UNIQUE INDEX [UQ_CustomFieldDefinitions_ProjectLabel]
    ON [TaskTracker].[CustomFieldDefinitions]([ProjectId], [Label]) WHERE [IsDeleted] = 0 AND [ProjectId] IS NOT NULL;


GO
CREATE UNIQUE INDEX [UQ_CustomFieldDefinitions_OwnerLabel]
    ON [TaskTracker].[CustomFieldDefinitions]([OwnerEntraUserId], [Label]) WHERE [IsDeleted] = 0 AND [OwnerEntraUserId] IS NOT NULL;
