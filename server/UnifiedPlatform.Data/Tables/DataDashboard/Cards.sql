CREATE TABLE [DataDashboard].[Cards] (
    [Id]                      INT            IDENTITY (1, 1) NOT NULL,
    [DashboardId]             INT            NOT NULL,
    [CardTypeId]              INT            NOT NULL,
    [MetricId]                INT            NULL,
    [Title]                   NVARCHAR (255) NULL,
    [Description]             NVARCHAR (500) NULL,
    [DisplayOrder]            INT            DEFAULT (0) NOT NULL,
    [CreatedUtc]              BIGINT         NOT NULL,
    [CreatedBy]               NVARCHAR (50)  NOT NULL,
    [ModifiedUtc]             BIGINT         NOT NULL,
    [ModifiedBy]              NVARCHAR (50)  NOT NULL,
    [IsActive]                BIT            DEFAULT (1) NOT NULL,
    [IsDeleted]               BIT            DEFAULT (0) NOT NULL,
    [MetricColor]             NVARCHAR (50)  DEFAULT ('text-base-content') NULL,
    [MetricSize]              NVARCHAR (50)  DEFAULT ('text-lg') NULL,
    [BackgroundColor]         NVARCHAR (50)  DEFAULT ('bg-base-100') NULL,
    [BorderStyle]             NVARCHAR (50)  DEFAULT ('solid') NULL,
    [BorderColor]             NVARCHAR (50)  DEFAULT ('border-base-content') NULL,
    [ShowBorder]              BIT            DEFAULT (1) NOT NULL,
    [ShowAggregationStrategy] BIT            DEFAULT (1) NOT NULL,
    [TitleJustify]            NVARCHAR (50)  DEFAULT ('text-left') NULL,
    [TitleColor]              NVARCHAR (50)  DEFAULT ('text-base-content') NULL,
    [TitleSize]               NVARCHAR (50)  DEFAULT ('text-lg') NULL,
    [DescriptionJustify]      NVARCHAR (50)  DEFAULT ('text-left') NULL,
    [DescriptionColor]        NVARCHAR (50)  DEFAULT ('text-base-content') NULL,
    [DescriptionSize]         NVARCHAR (50)  DEFAULT ('text-sm') NULL,
    [MetricJustify]           NVARCHAR (50)  DEFAULT ('text-left') NULL,
    [ColumnSpan]              INT            DEFAULT (1) NOT NULL,
    [Content]                 NVARCHAR (MAX) NULL,
    [SectionId]               INT            NULL,
    CONSTRAINT [PK_Cards] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Cards_Dashboards] FOREIGN KEY ([DashboardId]) REFERENCES [DataDashboard].[Dashboards] ([Id]),
    CONSTRAINT [FK_Cards_CardTypes] FOREIGN KEY ([CardTypeId]) REFERENCES [DataDashboard].[CardTypes] ([Id]),
    CONSTRAINT [FK_Cards_Sections] FOREIGN KEY ([SectionId]) REFERENCES [DataDashboard].[Sections] ([Id]),
    CONSTRAINT [FK_Cards_Metrics] FOREIGN KEY ([MetricId]) REFERENCES [DataDashboard].[Metrics] ([Id])
);


GO
CREATE NONCLUSTERED INDEX [IX_Cards_DashboardId_DisplayOrder]
    ON [DataDashboard].[Cards]([DashboardId] ASC, [DisplayOrder] ASC) WHERE [IsDeleted] = 0;


GO
CREATE NONCLUSTERED INDEX [IX_Cards_MetricId]
    ON [DataDashboard].[Cards]([MetricId] ASC) WHERE [IsDeleted] = 0;
