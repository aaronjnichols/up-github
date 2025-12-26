MERGE [DataDashboard].[CardTypes] AS target
USING (VALUES
    ('text', 'Text', 'Displays static text')
) AS source ([Code], [Name], [Description])
ON (target.[Code] = source.[Code])
WHEN NOT MATCHED THEN
    INSERT ([Code], [Name], [Description], [CreatedUtc], [CreatedBy], [ModifiedUtc], [ModifiedBy], [IsDeleted])
    VALUES (source.[Code], source.[Name], source.[Description], DATEDIFF_BIG(MILLISECOND, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(MILLISECOND, '1970-01-01', GETUTCDATE()), 'System', 0);
