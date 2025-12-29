IF COL_LENGTH('dbo.NavigationRoutes', 'ModuleCode') IS NOT NULL
BEGIN
    UPDATE dbo.NavigationRoutes
    SET ModuleCode = CASE RouteCode
        WHEN 'document-processor' THEN 'DocumentProcessor'
        WHEN 'project-folder-creator' THEN 'ProjectFolderCreator'
        WHEN 'project-locator' THEN 'ProjectLocator'
        WHEN 'pto' THEN 'PTO'
        WHEN 'roles' THEN 'Role'
        WHEN 'navigation-routes' THEN 'NavigationRoute'
        ELSE NULL
    END
    WHERE ModuleCode IS NULL;
END
