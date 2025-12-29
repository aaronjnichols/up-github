-- Seed initial module security groups
-- Note: Replace the security group values with actual production values after deployment

-- Only insert if table is empty (initial deployment)
IF NOT EXISTS (SELECT 1 FROM [dbo].[ModuleSecurityGroups])
BEGIN
    DECLARE @Now BIGINT = DATEDIFF_BIG(MILLISECOND, '1970-01-01', SYSUTCDATETIME());
    DECLARE @CreatedBy NVARCHAR(100) = 'System Migration';

    INSERT INTO [dbo].[ModuleSecurityGroups]
        ([ModuleCode], [RoleType], [SecurityGroup], [Description], [IsEnabled], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy])
    VALUES
        -- DocumentProcessor
        ('DocumentProcessor', 'User', 'AHI\Portal - Developers', 'Document Processor User Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),
        ('DocumentProcessor', 'Admin', 'AHI\Portal - Developers', 'Document Processor Admin Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),

        -- ESGDashboard (used by DataDashboard module)
        ('ESGDashboard', 'User', 'AHI\Portal - Developers', 'ESG Dashboard User Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),
        ('ESGDashboard', 'Admin', 'AHI\Portal - Developers', 'ESG Dashboard Admin Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),

        -- NavigationRoute
        ('NavigationRoute', 'User', 'AHI\Portal - Developers', 'Navigation Route User Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),
        ('NavigationRoute', 'Admin', 'AHI\Portal - Developers', 'Navigation Route Admin Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),

        -- PTO (Admin only)
        ('PTO', 'Admin', 'AHI\Portal - Developers', 'PTO Admin Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),

        -- ProjectFolderCreator
        ('ProjectFolderCreator', 'User', 'AHI\Portal - Developers', 'Project Folder Creator User Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),
        ('ProjectFolderCreator', 'Admin', 'AHI\Portal - Developers', 'Project Folder Creator Admin Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),

        -- ProjectLocator (Admin only - API key handled separately)
        ('ProjectLocator', 'Admin', 'AHI\Portal - Developers', 'Project Locator Admin Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),

        -- Role
        ('Role', 'User', 'AHI\Portal - Developers', 'Role Management User Access', 1, @Now, @CreatedBy, @Now, @CreatedBy),
        ('Role', 'Admin', 'AHI\Portal - Developers', 'Role Management Admin Access', 1, @Now, @CreatedBy, @Now, @CreatedBy);
END
