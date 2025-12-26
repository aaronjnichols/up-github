CREATE TABLE [DataDashboard].[ChartDateRangeFilters] (
    [Id]               INT           IDENTITY (1, 1) NOT NULL,
    [ChartId]          INT           NOT NULL,
    [StartDateUTC]     BIGINT        NULL,
    [EndDateUTC]       BIGINT        NULL,
    [UseRelativeRange] BIT           DEFAULT (0) NOT NULL,
    [RelativeDays]     INT           NULL,
    [CreatedUTC]       BIGINT        NOT NULL,
    [CreatedBy]        NVARCHAR (50) NOT NULL,
    [ModifiedUTC]      BIGINT        NOT NULL,
    [ModifiedBy]       NVARCHAR (50) NOT NULL,
    [IsDeleted]        BIT           DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ChartDateRangeFilters] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ChartDateRangeFilters_Charts] FOREIGN KEY ([ChartId]) REFERENCES [DataDashboard].[Charts] ([Id]),
    CONSTRAINT [UQ_ChartDateRangeFilters_ChartId] UNIQUE ([ChartId])
);
