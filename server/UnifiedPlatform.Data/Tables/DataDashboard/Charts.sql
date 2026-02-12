CREATE TABLE [DataDashboard].[Charts] (
    [Id]                     INT            IDENTITY (1, 1) NOT NULL,
    [DashboardId]            INT            NOT NULL,
    [ChartTypeId]            INT            NOT NULL,
    [Title]                  NVARCHAR (255) NOT NULL,
    [Description]            NVARCHAR (500) NULL,
    [Content]                NVARCHAR (MAX) NULL,
    [DisplayOrder]           INT            DEFAULT (0) NOT NULL,
    [RefreshIntervalSeconds] INT            DEFAULT (0) NOT NULL,
    [IsActive]               BIT            DEFAULT (1) NOT NULL,
    [ColumnSpan]             INT            DEFAULT (1) NOT NULL,
    [ColumnOffset]           INT            DEFAULT (0) NOT NULL,
    [CreatedUTC]             BIGINT         NOT NULL,
    [CreatedBy]              NVARCHAR (50)  NOT NULL,
    [ModifiedUTC]            BIGINT         NOT NULL,
    [ModifiedBy]             NVARCHAR (50)  NOT NULL,
    [IsDeleted]              BIT            DEFAULT (0) NOT NULL,
    [SectionId]              INT            NULL,
    [ConfigurationJson]      NVARCHAR (MAX) NULL,
    CONSTRAINT [PK_Charts] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Charts_Dashboards] FOREIGN KEY ([DashboardId]) REFERENCES [DataDashboard].[Dashboards] ([Id]),
    CONSTRAINT [FK_Charts_Sections] FOREIGN KEY ([SectionId]) REFERENCES [DataDashboard].[Sections] ([Id]),
    CONSTRAINT [FK_Charts_ChartTypes] FOREIGN KEY ([ChartTypeId]) REFERENCES [DataDashboard].[ChartTypes] ([Id])
);


GO
CREATE NONCLUSTERED INDEX [IX_Charts_DashboardId]
    ON [DataDashboard].[Charts]([DashboardId]) WHERE [IsDeleted] = 0;


GO
CREATE NONCLUSTERED INDEX [IX_Charts_DisplayOrder]
    ON [DataDashboard].[Charts]([DashboardId], [DisplayOrder]) WHERE [IsDeleted] = 0;
