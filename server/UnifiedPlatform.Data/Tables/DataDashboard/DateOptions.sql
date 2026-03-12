CREATE TABLE [DataDashboard].[DateOptions] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [DashboardId]     INT            NOT NULL,
    [SectionId]       INT            NULL,
    [Label]           NVARCHAR (100) NOT NULL,
    [DateRangeType]   NVARCHAR (20)  NOT NULL,
    [RelativeCode]    NVARCHAR (30)  NULL,
    [Year]            INT            NULL,
    [Month]           INT            NULL,
    [Quarter]         INT            NULL,
    [CustomStartDate] DATE           NULL,
    [CustomEndDate]   DATE           NULL,
    [DisplayOrder]    INT            NOT NULL DEFAULT 0,
    [IsDefault]       BIT            NOT NULL DEFAULT 0,
    [IsDeleted]       BIT            NOT NULL DEFAULT 0,
    [CreatedUtc]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (256) NOT NULL,
    [ModifiedUtc]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (256) NOT NULL,
    CONSTRAINT [PK_DataDashboard_DateOptions] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_DataDashboard_DateOptions_Dashboards] FOREIGN KEY ([DashboardId])
        REFERENCES [DataDashboard].[Dashboards] ([Id]),
    CONSTRAINT [FK_DataDashboard_DateOptions_Sections] FOREIGN KEY ([SectionId])
        REFERENCES [DataDashboard].[Sections] ([Id]),
    CONSTRAINT [CK_DataDashboard_DateOptions_DateRangeType] CHECK ([DateRangeType]='Custom' OR [DateRangeType]='Annual' OR [DateRangeType]='Monthly' OR [DateRangeType]='Quarterly' OR [DateRangeType]='Relative')
);
