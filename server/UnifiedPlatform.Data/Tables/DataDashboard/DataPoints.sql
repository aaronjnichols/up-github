CREATE TABLE [DataDashboard].[DataPoints] (
    [Id]           INT             IDENTITY (1, 1) NOT NULL,
    [MetricId]     INT             NOT NULL,
    [ValueTypeId]  INT             NOT NULL,
    [NumericValue] DECIMAL (18, 4) NULL,
    [TextValue]    NVARCHAR (MAX)  NULL,
    [EntryDateUTC] BIGINT          NOT NULL,
    [CreatedUTC]   BIGINT          NOT NULL,
    [CreatedBy]    NVARCHAR (50)   NOT NULL,
    [ModifiedUTC]  BIGINT          NOT NULL,
    [ModifiedBy]   NVARCHAR (50)   NOT NULL,
    [IsDeleted]    BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_DataPoints] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_DataPoints_Metrics] FOREIGN KEY ([MetricId]) REFERENCES [DataDashboard].[Metrics] ([Id]),
    CONSTRAINT [FK_DataPoints_ValueTypes] FOREIGN KEY ([ValueTypeId]) REFERENCES [DataDashboard].[ValueTypes] ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_DataPoints_EntryDateUTC]
    ON [DataDashboard].[DataPoints]([EntryDateUTC]);
GO
