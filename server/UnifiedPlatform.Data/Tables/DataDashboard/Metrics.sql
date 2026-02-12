CREATE TABLE [DataDashboard].[Metrics] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [CategoryId]      INT            NOT NULL,
    [Name]            NVARCHAR (255) NOT NULL,
    [DataType]        NVARCHAR (50)  DEFAULT 'Numeric' NOT NULL,
    [UnitOfMeasureId] INT            NULL,
    [CreatedUTC]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (50)  NOT NULL,
    [ModifiedUTC]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (50)  NOT NULL,
    [IsDeleted]       BIT            DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Metrics] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Metrics_Categories] FOREIGN KEY ([CategoryId]) REFERENCES [DataDashboard].[Categories] ([Id]),
    CONSTRAINT [FK_Metrics_UnitOfMeasures] FOREIGN KEY ([UnitOfMeasureId]) REFERENCES [DataDashboard].[UnitsOfMeasure] ([Id])
);
