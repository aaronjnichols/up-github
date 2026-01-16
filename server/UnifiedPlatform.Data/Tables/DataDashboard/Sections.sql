CREATE TABLE [DataDashboard].[Sections] (
    [Id]                   INT            IDENTITY (1, 1) NOT NULL,
    [DashboardId]          INT            NOT NULL,
    [Title]                NVARCHAR (255) NULL,
    [Description]          NVARCHAR (500) NULL,
    [DisplayOrder]         INT            DEFAULT (0) NOT NULL,
    [ColumnCount]          INT            DEFAULT (2) NOT NULL,
    [ColumnSpan]           INT            DEFAULT (1) NOT NULL,
    [IsCollapsible]        BIT            DEFAULT (0) NOT NULL,
    [IsCollapsedByDefault] BIT            DEFAULT (0) NOT NULL,
    [BackgroundColor]      NVARCHAR (50)  DEFAULT ('bg-base-100') NULL,
    [BorderStyle]          NVARCHAR (50)  DEFAULT ('solid') NULL,
    [BorderColor]          NVARCHAR (50)  DEFAULT ('border-base-content') NULL,
    [ShowBorder]           BIT            DEFAULT (1) NOT NULL,
    [TitleJustify]         NVARCHAR (50)  DEFAULT ('text-left') NULL,
    [TitleSize]            NVARCHAR (50)  DEFAULT ('text-lg') NULL,
    [DescriptionJustify]   NVARCHAR (50)  DEFAULT ('text-left') NULL,
    [DescriptionSize]      NVARCHAR (50)  DEFAULT ('text-base') NULL,
    [TextColor]            NVARCHAR (50)  DEFAULT ('text-base-content') NULL,
    [Padding]              NVARCHAR (50)  DEFAULT ('p-4') NULL,
    [IsActive]             BIT            DEFAULT (1) NOT NULL,
    [CreatedUtc]           BIGINT         NOT NULL,
    [CreatedBy]            NVARCHAR (50)  NOT NULL,
    [ModifiedUtc]          BIGINT         NOT NULL,
    [ModifiedBy]           NVARCHAR (50)  NOT NULL,
    [IsDeleted]            BIT            DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Sections] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Sections_Dashboards] FOREIGN KEY ([DashboardId]) REFERENCES [DataDashboard].[Dashboards] ([Id])
);


GO
CREATE NONCLUSTERED INDEX [IX_Sections_DashboardId_DisplayOrder]
    ON [DataDashboard].[Sections]([DashboardId] ASC, [DisplayOrder] ASC) WHERE [IsDeleted] = 0;
