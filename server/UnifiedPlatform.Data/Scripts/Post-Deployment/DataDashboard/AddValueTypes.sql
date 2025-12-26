MERGE [DataDashboard].[ValueTypes] AS target
USING (VALUES
    ('POINT_IN_TIME', 'Point in Time'),
    ('MONTH_TO_DATE', 'Month to Date'),
    ('YEAR_TO_DATE', 'Year to Date')
) AS source ([TypeCode], [TypeName])
ON (target.[TypeCode] = source.[TypeCode])
WHEN NOT MATCHED THEN
    INSERT ([TypeCode], [TypeName], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy])
    VALUES (source.[TypeCode], source.[TypeName], DATEDIFF_BIG(MILLISECOND, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(MILLISECOND, '1970-01-01', GETUTCDATE()), 'System');
