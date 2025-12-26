CREATE TABLE [DataDashboard].[CardAggregations] (
    [Id]              INT           IDENTITY (1, 1) NOT NULL,
    [CardId]          INT           NOT NULL,
    [AggregationType] NVARCHAR (50) NOT NULL,
    [CreatedUtc]      BIGINT        NOT NULL,
    [CreatedBy]       NVARCHAR (50) NOT NULL,
    [ModifiedUtc]     BIGINT        NOT NULL,
    [ModifiedBy]      NVARCHAR (50) NOT NULL,
    [IsDeleted]       BIT           DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_CardAggregations] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_CardAggregations_Cards] FOREIGN KEY ([CardId]) REFERENCES [DataDashboard].[Cards] ([Id]),
    CONSTRAINT [UQ_CardAggregations_CardId] UNIQUE ([CardId])
);
