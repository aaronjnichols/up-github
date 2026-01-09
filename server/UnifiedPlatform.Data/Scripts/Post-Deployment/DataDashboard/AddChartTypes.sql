MERGE [DataDashboard].[ChartTypes] AS target
USING (VALUES
    ('bar', 'Bar Chart', 'Standard bar chart', 1),
    ('line', 'Line Chart', 'Line chart for trends', 1),
    ('pie', 'Pie Chart', 'Pie chart for parts of a whole', 1),
    ('scatter', 'Scatter Plot', 'Scatter plot for correlation', 1),
    ('mixed', 'Mixed / Multi-axis', 'Combination of different chart types and axes', 1),
    ('gauge', 'Gauge Chart', 'Gauge chart for displaying single metric as a dial', 1)
) AS source ([Code], [Name], [Description], [IsActive])
ON (target.[Code] = source.[Code])
WHEN NOT MATCHED THEN
    INSERT ([Code], [Name], [Description], [IsActive], [CreatedUTC], [CreatedBy], [ModifiedUTC], [ModifiedBy])
    VALUES (source.[Code], source.[Name], source.[Description], source.[IsActive], DATEDIFF_BIG(MILLISECOND, '1970-01-01', GETUTCDATE()), 'System', DATEDIFF_BIG(MILLISECOND, '1970-01-01', GETUTCDATE()), 'System');
