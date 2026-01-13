CREATE TABLE [DocumentProcessing].[DocumentGroupSecurityGroups] (
    [Id]              INT              IDENTITY NOT NULL PRIMARY KEY,
    [DocumentGroupId] INT              NOT NULL,
    [SecurityGroup]   NVARCHAR (200)   NOT NULL,
    [Description]     NVARCHAR (500)   NULL,
    [GroupType]       NVARCHAR (20)    DEFAULT 'AD' NOT NULL,
    [EntraGroupId]    UNIQUEIDENTIFIER NULL,
    [IsEnabled]       BIT              DEFAULT 1 NOT NULL,
    [CreatedUTC]      BIGINT           NOT NULL,
    [CreatedBy]       NVARCHAR (100)   NOT NULL,
    [ModifiedUTC]     BIGINT           NOT NULL,
    [ModifiedBy]      NVARCHAR (100)   NOT NULL,
    [IsDeleted]       BIT              DEFAULT 0 NOT NULL,
    CONSTRAINT [FK_DocumentGroupSecurityGroups_DocumentGroupId] FOREIGN KEY ([DocumentGroupId]) REFERENCES [DocumentProcessing].[DocumentGroups] ([Id]),
    CONSTRAINT [UQ_DocumentGroupSecurityGroups_Group_Type_EntraId] UNIQUE ([DocumentGroupId], [GroupType], [EntraGroupId])
);


GO
CREATE INDEX [IX_DocumentGroupSecurityGroups_DocumentGroupId]
    ON [DocumentProcessing].[DocumentGroupSecurityGroups]([DocumentGroupId]);


GO
CREATE INDEX [IX_DocumentGroupSecurityGroups_IsEnabled]
    ON [DocumentProcessing].[DocumentGroupSecurityGroups]([IsEnabled]);
