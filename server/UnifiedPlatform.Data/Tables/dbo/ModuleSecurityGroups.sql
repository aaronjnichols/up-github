CREATE TABLE [dbo].[ModuleSecurityGroups] (
    [Id]            INT              IDENTITY NOT NULL PRIMARY KEY,
    [ModuleCode]    NVARCHAR (100)   NOT NULL,
    [RoleType]      NVARCHAR (50)    NOT NULL,
    [SecurityGroup] NVARCHAR (200)   NOT NULL,
    [Description]   NVARCHAR (500)   NULL,
    [GroupType]     NVARCHAR (20)    DEFAULT 'AD' NOT NULL,
    [EntraGroupId]  UNIQUEIDENTIFIER NULL,
    [IsEnabled]     BIT              DEFAULT 1 NOT NULL,
    [CreatedUTC]    BIGINT           NOT NULL,
    [CreatedBy]     NVARCHAR (100)   NOT NULL,
    [ModifiedUTC]   BIGINT           NOT NULL,
    [ModifiedBy]    NVARCHAR (100)   NOT NULL,
    [IsDeleted]     BIT              DEFAULT 0 NOT NULL,
    CONSTRAINT [UQ_ModuleSecurityGroups_Module_Role_Type_Id] UNIQUE ([ModuleCode], [RoleType], [GroupType], [EntraGroupId])
);


GO
CREATE INDEX [IX_ModuleSecurityGroups_ModuleCode]
    ON [dbo].[ModuleSecurityGroups]([ModuleCode]);


GO
CREATE INDEX [IX_ModuleSecurityGroups_IsEnabled]
    ON [dbo].[ModuleSecurityGroups]([IsEnabled]);
