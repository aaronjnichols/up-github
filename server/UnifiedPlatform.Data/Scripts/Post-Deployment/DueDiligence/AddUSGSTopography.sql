
-- 1. Insert Service: USGS Topography
MERGE INTO [DueDiligence].[Services] AS Target
USING (VALUES
    ('USGS_TOPO', 'USGS Topography', 'USGS Topographic Maps', 1, DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', 0))
AS Source ([Code], [Name], [Description], [IsActive], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy], [IsDeleted])
ON Target.[Code] = Source.[Code]
WHEN NOT MATCHED THEN
    INSERT ([Code], [Name], [Description], [IsActive], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy], [IsDeleted])
    VALUES (Source.[Code], Source.[Name], Source.[Description], Source.[IsActive], Source.[CreatedUTC], Source.[CreatedBy], Source.[ModifiedUTC], Source.[ModifiedBy], Source.[IsDeleted]);

DECLARE @ServiceId INT;
SELECT @ServiceId = [Id]
FROM [DueDiligence].[Services]
WHERE [Code] = 'USGS_TOPO';

-- 2. Insert Service Options: Include LAZ (Boolean), Clip to AOI (Boolean)
MERGE INTO [DueDiligence].[ServiceOptions] AS Target
USING (VALUES
    ('INCLUDE_LAZ', 'Boolean', 'Include LAZ', 'true', 1, @ServiceId, DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', 0),
    ('CLIP_TO_AOI', 'Boolean', 'Clip to AOI', 'true', 1, @ServiceId, DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', 0)
) AS Source ([Code], [TypeCode], [Name], [DefaultValue], [IsActive], [ServiceId], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy], [IsDeleted])
ON Target.[Code] = Source.[Code] AND Target.[ServiceId] = Source.[ServiceId]
WHEN NOT MATCHED THEN
    INSERT ([Code], [TypeCode], [Name], [DefaultValue], [IsActive], [ServiceId], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy], [IsDeleted])
    VALUES (Source.[Code], Source.[TypeCode], Source.[Name], Source.[DefaultValue], Source.[IsActive], Source.[ServiceId], Source.[CreatedUTC], Source.[CreatedBy], Source.[ModifiedUTC], Source.[ModifiedBy], Source.[IsDeleted]);

-- 3. Insert Service Output: Topographic Map
MERGE INTO [DueDiligence].[ServiceOutputs] AS Target
USING (VALUES
    ('TOPO_MAP', 'Topographic Map', 1, @ServiceId, DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', 0))
AS Source ([Code], [Name], [IsActive], [ServiceId], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy], [IsDeleted])
ON Target.[Code] = Source.[Code] AND Target.[ServiceId] = Source.[ServiceId]
WHEN NOT MATCHED THEN
    INSERT ([Code], [Name], [IsActive], [ServiceId], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy], [IsDeleted])
    VALUES (Source.[Code], Source.[Name], Source.[IsActive], Source.[ServiceId], Source.[CreatedUTC], Source.[CreatedBy], Source.[ModifiedUTC], Source.[ModifiedBy], Source.[IsDeleted]);

-- 4. Insert Service Output Options: Minor/Major Contour (Number), Add Labels (Boolean)
MERGE INTO [DueDiligence].[ServiceOutputOptions] AS Target
USING (VALUES
    ('MINOR_CONTOUR', 'Number', 'Minor Contour Interval', 'Auto', 1, @ServiceId, DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', 0),
    ('MAJOR_CONTOUR', 'Number', 'Major Contour Interval', 'Auto', 1, @ServiceId, DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', 0),
    ('ADD_LABELS', 'Boolean', 'Add Labels', 'false', 1, @ServiceId, DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(ms, '1970-01-01', GETUTCDATE()), 'System', 0)
) AS Source ([Code], [TypeCode], [Name], [DefaultValue], [IsActive], [ServiceId], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy], [IsDeleted])
ON Target.[Code] = Source.[Code] AND Target.[ServiceId] = Source.[ServiceId]
WHEN NOT MATCHED THEN
    INSERT ([Code], [TypeCode], [Name], [DefaultValue], [IsActive], [ServiceId], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy], [IsDeleted])
    VALUES (Source.[Code], Source.[TypeCode], Source.[Name], Source.[DefaultValue], Source.[IsActive], Source.[ServiceId], Source.[CreatedUTC], Source.[CreatedBy], Source.[ModifiedUTC], Source.[ModifiedBy], Source.[IsDeleted]);
