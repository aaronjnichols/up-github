MERGE dbo.NavigationRoutes AS Target
USING (
VALUES
    ('ADP', 'adp', 'adp', 'https://workforcenow.adp.com/', 'Domain Users', 1, 1),
    ('Advisor', 'advisor', 'advisor', 'https://advisor.atwell.com/', 'Domain Users', 1, 1),
    ('Agent Management', 'agent', 'engineering', 'https://agentmanagement.atwell-group.com/', 'P&E-Projects-Modify', 1, 1),
    ('Argos Import Manager', 'argos', 'print', 'https://argosimportmanager.atwell-group.com/', 'ACCT', 0, 1),
    ('Atwell Group Intranet', 'agc', 'dashboard', 'https://agc/', 'Domain Users', 1, 0),
    ('Brandfolder', 'brandfolder', 'brandfolder', 'https://brandfolder.com/portals/familyofcompanies', 'Domain Users', 1, 1),
    ('Change Control', 'change', 'list_alt_check', 'https://changecontrol.atwell-group.com/', 'IT', 0, 1),
    ('Component Showcase', 'demo', 'category', NULL, 'Enterprise Systems', 0, 1),
    ('Employee Directory', 'empdir', 'groups', 'https://employees.atwell-group.com', 'Domain Users', 0, 1),
    ('Employee Management', 'em', 'group_add', 'https://em.atwell-group.com/', 'IT', 0, 1),
    ('Feedback', 'feedback', 'feedback', NULL, 'Domain Users', 0, 1),
    ('Forecast Tool', 'forecast', 'partly_cloudy_day', 'https://forecasttooltest.atwell-group.com/', 'P&E-Projects-Modify', 1, 1),
    ('LMS', 'lms', 'book_ribbon', 'https://atwellgroup.myabsorb.com/', 'Domain Users', 1, 1),
    ('New Projects', 'new-projects', 'calendar_today', NULL, 'Domain Users', 0, 1),
    ('Pinnacle Series', 'pinnacle-series', 'pinnacle_series', 'https://portal.pinnacleseries.com/#/home', 'Domain Users', 1, 1),
    ('Project Folder Creator', 'project-folder-creator', 'create_new_folder', NULL, 'Portal - Project Folder Creator Users', 0, 1),
    ('Project Locator', 'project-locator', 'manage_search', NULL, 'Domain Users', 0, 1),
    ('Project Mapper', 'mapper', 'globe_location_pin', 'https://projectmapper.atwell-group.com', 'Domain Users', 0, 1),
    ('Project Review', 'review', 'contract_edit', 'https://projectreview.atwell-group.com', 'Domain Users', 0, 1),
    ('Project Summary Search', 'summary', 'search_insights', 'https://projectsummarysearch.atwell-group.com', 'Domain Users', 0, 1),
    ('PTO Dashboard', 'pto', 'travel', NULL, 'Domain Users', 0, 1),
    ('Purchases', 'purchases', 'attach_money', 'https://purchases.atwell-group.com', 'Domain Users', 0, 1),
    ('RVi Intranet', 'rvi-intranet', 'landscape_2', 'https://rvi.myintranet.com/', 'Domain Users', 1, 1),
    ('Secure Vendors', 'vendors', 'recent_actors', 'https://securevendors.atwell-group.com/', 'Secure Vendor Users', 0, 1),
    ('Timesheet Approval', 'timesheet', 'punch_clock', 'https://timesheetapproval.atwell-group.com/', 'IT', 0, 1),
    ('Vision', 'vision', 'vision', 'http://vision/vision', 'Domain Users', 0, 1),
    ('Vision Certification Map', 'cert', 'map', 'https://licensing.atwell-group.com', 'Domain Users', 0, 1)
) AS SourceData (Name, RouteCode, IconCode, ExternalURI, SecurityGroup, OpenInNewTab, IsEnabled)
ON (Target.RouteCode = SourceData.RouteCode)

WHEN NOT MATCHED BY TARGET THEN
    INSERT (Name, RouteCode, IconCode, ExternalURI, SecurityGroup, OpenInNewTab, IsEnabled)
    VALUES (SourceData.Name, SourceData.RouteCode, SourceData.IconCode, SourceData.ExternalURI, SourceData.SecurityGroup, SourceData.OpenInNewTab, SourceData.IsEnabled);
