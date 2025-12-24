MERGE dbo.NavigationRoutes AS Target
USING (
VALUES
    ('ADP', 'Pay and Benefits Portal', 'adp', 'adp', 'https://workforcenow.adp.com/', 'Domain Users', 1, 1, 0),
    ('Advisor', 'Atwell Intranet', 'advisor', 'advisor', 'https://advisor.atwell.com/', 'Domain Users', 1, 1, 0),
    ('Agent Management', '', 'agent', 'engineering', 'https://agentmanagement.atwell-group.com/', 'P&E-Projects-Modify', 1, 1, 0),
    ('Argos Import Manager', 'Print Management', 'argos', 'print', 'https://argosimportmanager.atwell-group.com/', 'ACCT', 0, 1, 0),
    ('Atwell Group Intranet', '', 'agc', 'dashboard', 'https://agc/', 'Domain Users', 1, 0, 0),
    ('Brandfolder', 'Marketing Assets', 'brandfolder', 'brandfolder', 'https://brandfolder.com/portals/familyofcompanies', 'Domain Users', 1, 1, 0),
    ('Change Control', 'Create and Manage Change Requests', 'change', 'list_alt_check', 'https://changecontrol.atwell-group.com/', 'IT', 0, 1, 0),
    ('Component Showcase', '', 'demo', 'category', NULL, 'Enterprise Systems', 0, 1, 0),
    ('Document Processor', 'Process and Analyze Documents', 'document-processor', 'description', NULL, 'Domain Users', 0, 1, 1),
    ('Employee Directory', 'Employee Content Information', 'empdir', 'groups', 'https://employees.atwell-group.com', 'Domain Users', 0, 1, 0),
    ('Employee Management', '', 'em', 'group_add', 'https://em.atwell-group.com/', 'IT', 0, 1, 0),
    ('Feedback', 'Provide Portal Feedback', 'feedback', 'feedback', NULL, 'Domain Users', 0, 1, 0),
    ('Forecast Tool', 'Project Forecasting', 'forecast', 'partly_cloudy_day', 'https://forecasttooltest.atwell-group.com/', 'P&E-Projects-Modify', 1, 1, 0),
    ('LMS', 'Training Resource', 'lms', 'book_ribbon', 'https://atwellgroup.myabsorb.com/', 'Domain Users', 1, 1, 0),
    ('Navigation Routes', 'Manage Navigation Routes', 'navigation-routes', 'route', NULL, 'Portal - Developers', 0, 1, 1),
    ('New Projects', 'Recently Created Projects and Proposals', 'new-projects', 'calendar_today', NULL, 'Domain Users', 0, 1, 0),
    ('Pinnacle Series', 'CAD Training', 'pinnacle-series', 'pinnacle_series', 'https://portal.pinnacleseries.com/#/home', 'Domain Users', 1, 1, 0),
    ('Project Folder Creator', '', 'project-folder-creator', 'create_new_folder', NULL, 'Portal - Project Folder Creator Users', 0, 1, 0),
    ('Project Locator', 'Locate Project Files and Folders Across the Network', 'project-locator', 'manage_search', NULL, 'Domain Users', 0, 1, 0),
    ('Project Mapper', 'View Projects on an Interactive Map', 'mapper', 'globe_location_pin', 'https://projectmapper.atwell-group.com', 'Domain Users', 0, 1, 0),
    ('Project Review', 'Dashboard for Viewing Vision Data', 'review', 'contract_edit', 'https://projectreview.atwell-group.com', 'Domain Users', 0, 1, 0),
    ('Project Review', 'Dashboard for Viewing Vision Data', 'project-review', 'contract_edit', null, 'Portal - Project Review', 0, 1, 1),
    ('Project Summary Search', '', 'summary', 'search_insights', 'https://projectsummarysearch.atwell-group.com', 'Domain Users', 0, 0, 0),
    ('PTO Dashboard', 'Request Time Off', 'pto', 'travel', NULL, 'Domain Users', 0, 1, 0),
    ('Purchases', 'Request Hardware, Software, or Anything Else', 'purchases', 'attach_money', 'https://purchases.atwell-group.com', 'Domain Users', 0, 1, 0),
    ('Roles', 'Manage Demo Roles', 'roles', 'supervisor_account', NULL, 'Portal - Developers', 0, 1, 1),
    ('RVi Intranet', '', 'rvi-intranet', 'landscape_2', 'https://rvi.myintranet.com/', 'Domain Users', 1, 1, 0),
    ('Secure Vendors', '', 'vendors', 'recent_actors', 'https://securevendors.atwell-group.com/', 'Secure Vendor Users', 0, 1, 0),
    ('Timesheet Approval', '', 'timesheet', 'punch_clock', 'https://timesheetapproval.atwell-group.com/', 'IT', 0, 0, 0),
    ('Vision', 'Deltek Vision', 'vision', 'vision', 'http://vision/vision', 'Domain Users', 0, 1, 0),
    ('Vision Certification Map', 'View Professional Licenses by State', 'cert', 'map', 'https://licensing.atwell-group.com', 'Domain Users', 0, 1, 0)
) AS SourceData (Name, Description, RouteCode, IconCode, ExternalURI, SecurityGroups, OpenInNewTab, IsEnabled, IsBeta)
ON (Target.RouteCode = SourceData.RouteCode)

WHEN NOT MATCHED BY TARGET THEN
    INSERT (Name, Description, RouteCode, IconCode, ExternalURI, SecurityGroups, OpenInNewTab, IsEnabled, IsBeta)
    VALUES (SourceData.Name, SourceData.Description, SourceData.RouteCode, SourceData.IconCode, SourceData.ExternalURI, SourceData.SecurityGroups, SourceData.OpenInNewTab, SourceData.IsEnabled, SourceData.IsBeta);
