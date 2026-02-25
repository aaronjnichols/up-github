CREATE TABLE [DataDashboard].[Tables]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [DashboardId] INT NOT NULL,
    [SectionId] INT NULL,
    [MetricId] INT NULL,
    [Title] NVARCHAR (255) NULL,
    [Description] NVARCHAR (500) NULL,
    [DisplayOrder] INT DEFAULT (0) NOT NULL,
    [IsActive] BIT DEFAULT (1) NOT NULL,
    [ColumnSpan] INT DEFAULT (1) NOT NULL,
    [ColumnOffset] INT DEFAULT (0) NOT NULL,
    [BackgroundColor] NVARCHAR (50) DEFAULT ('bg-base-100') NULL,
    [BorderStyle] NVARCHAR (50) DEFAULT ('solid') NULL,
    [BorderColor] NVARCHAR (50) DEFAULT ('border-base-content') NULL,
    [ShowBorder] BIT DEFAULT (1) NOT NULL,
    [Content] NVARCHAR (MAX) NULL,
    [CreatedUtc] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    [IsDeleted] BIT DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Tables] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Tables_Dashboards] FOREIGN KEY ([DashboardId]) REFERENCES [DataDashboard].[Dashboards] ([Id]),
    CONSTRAINT [FK_Tables_Sections] FOREIGN KEY ([SectionId]) REFERENCES [DataDashboard].[Sections] ([Id]),
    CONSTRAINT [FK_Tables_Metrics] FOREIGN KEY ([MetricId]) REFERENCES [DataDashboard].[Metrics] ([Id])
);
GO
CREATE NONCLUSTERED INDEX [IX_Tables_DashboardId_DisplayOrder]
    ON [DataDashboard].[Tables]([DashboardId] ASC, [DisplayOrder] ASC) WHERE [IsDeleted] = 0;
GO
CREATE NONCLUSTERED INDEX [IX_Tables_MetricId]
    ON [DataDashboard].[Tables]([MetricId] ASC) WHERE [IsDeleted] = 0;
