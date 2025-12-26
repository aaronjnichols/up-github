CREATE TABLE [DataDashboard].[ChartAggregations] (
    [Id]              INT           IDENTITY (1, 1) NOT NULL,
    [ChartId]         INT           NOT NULL,
    [AggregationType] NVARCHAR (50) NOT NULL,
    [GroupByInterval] NVARCHAR (50) NULL,
    [CreatedUTC]      BIGINT        NOT NULL,
    [CreatedBy]       NVARCHAR (50) NOT NULL,
    [ModifiedUTC]     BIGINT        NOT NULL,
    [ModifiedBy]      NVARCHAR (50) NOT NULL,
    [IsDeleted]       BIT           DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ChartAggregations] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ChartAggregations_Charts] FOREIGN KEY ([ChartId]) REFERENCES [DataDashboard].[Charts] ([Id]),
    CONSTRAINT [UQ_ChartAggregations_ChartId] UNIQUE ([ChartId])
);
