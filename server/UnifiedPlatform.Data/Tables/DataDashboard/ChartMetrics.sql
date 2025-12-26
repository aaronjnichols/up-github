CREATE TABLE [DataDashboard].[ChartMetrics] (
    [Id]                 INT           IDENTITY (1, 1) NOT NULL,
    [ChartId]            INT           NOT NULL,
    [MetricId]           INT           NOT NULL,
    [DisplayOrder]       INT           DEFAULT (0) NOT NULL,
    [IsVisibleByDefault] BIT           DEFAULT (1) NOT NULL,
    [Color]              NVARCHAR (50) NULL,
    [ChartType]          NVARCHAR (50) NULL,
    [YAxisId]            NVARCHAR (50) NULL,
    [CreatedUTC]         BIGINT        NOT NULL,
    [CreatedBy]          NVARCHAR (50) NOT NULL,
    [ModifiedUTC]        BIGINT        NOT NULL,
    [ModifiedBy]         NVARCHAR (50) NOT NULL,
    [IsDeleted]          BIT           DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ChartMetrics] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ChartMetrics_Charts] FOREIGN KEY ([ChartId]) REFERENCES [DataDashboard].[Charts] ([Id]),
    CONSTRAINT [FK_ChartMetrics_Metrics] FOREIGN KEY ([MetricId]) REFERENCES [DataDashboard].[Metrics] ([Id]),
    CONSTRAINT [UQ_ChartMetrics_ChartMetric] UNIQUE ([ChartId], [MetricId])
);

GO
CREATE NONCLUSTERED INDEX [IX_ChartMetrics_MetricId]
    ON [DataDashboard].[ChartMetrics]([MetricId]) WHERE [IsDeleted] = 0;
