CREATE TABLE [DataDashboard].[CardDateRangeFilters] (
    [Id]           INT           IDENTITY (1, 1) NOT NULL,
    [CardId]       INT           NOT NULL,
    [StartDateUtc] BIGINT        NOT NULL,
    [EndDateUtc]   BIGINT        NOT NULL,
    [CreatedUtc]   BIGINT        NOT NULL,
    [CreatedBy]    NVARCHAR (50) NOT NULL,
    [ModifiedUtc]  BIGINT        NOT NULL,
    [ModifiedBy]   NVARCHAR (50) NOT NULL,
    [IsDeleted]    BIT           DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_CardDateRangeFilters] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_CardDateRangeFilters_Cards] FOREIGN KEY ([CardId]) REFERENCES [DataDashboard].[Cards] ([Id]),
    CONSTRAINT [UQ_CardDateRangeFilters_CardId] UNIQUE ([CardId])
);


GO
CREATE NONCLUSTERED INDEX [IX_CardDateRangeFilters_CardId]
    ON [DataDashboard].[CardDateRangeFilters]([CardId] ASC) WHERE [IsDeleted] = 0;
