-- Post-deployment script to add Entra Dynamic Group support
-- Adds GroupType and EntraGroupId columns to ModuleSecurityGroups table

-- Add new columns
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'ModuleSecurityGroups' AND COLUMN_NAME = 'GroupType')
BEGIN
    ALTER TABLE [dbo].[ModuleSecurityGroups]
    ADD [GroupType] NVARCHAR(20) NOT NULL DEFAULT 'AD';
END;

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'ModuleSecurityGroups' AND COLUMN_NAME = 'EntraGroupId')
BEGIN
    ALTER TABLE [dbo].[ModuleSecurityGroups]
    ADD [EntraGroupId] UNIQUEIDENTIFIER NULL;
END;

-- Drop old unique constraint if it exists
IF OBJECT_ID('UQ_ModuleSecurityGroups_ModuleCode_RoleType', 'UQ') IS NOT NULL
BEGIN
    ALTER TABLE [dbo].[ModuleSecurityGroups]
    DROP CONSTRAINT [UQ_ModuleSecurityGroups_ModuleCode_RoleType];
END;

-- Add new unique constraint allowing multiple groups per module+role (for OR logic)
-- Each combination of module+role+grouptype+entraGroupId must be unique
IF OBJECT_ID('UQ_ModuleSecurityGroups_Module_Role_Type_Id', 'UQ') IS NULL
BEGIN
    ALTER TABLE [dbo].[ModuleSecurityGroups]
    ADD CONSTRAINT [UQ_ModuleSecurityGroups_Module_Role_Type_Id]
    UNIQUE ([ModuleCode], [RoleType], [GroupType], [EntraGroupId]);
END;
