CREATE TABLE [DataDashboard].[Dashboards] (
    [Id]                  INT             IDENTITY (1, 1) NOT NULL,
    [ApplicationCode]     NVARCHAR (100)  NOT NULL,
    [Name]                NVARCHAR (255)  NOT NULL,
    [Description]         NVARCHAR (1000) NULL,
    [IsPublic]            BIT             DEFAULT (0) NOT NULL,
    [DisplayOrder]        INT             DEFAULT (0) NOT NULL,
    [ColumnCount]         INT             DEFAULT (2) NOT NULL,
    [ShowDateRangePicker] BIT             DEFAULT (1) NOT NULL,
    [CreatedUTC]          BIGINT          NOT NULL,
    [CreatedBy]           NVARCHAR (50)   NOT NULL,
    [ModifiedUTC]         BIGINT          NOT NULL,
    [ModifiedBy]          NVARCHAR (50)   NOT NULL,
    [IsDeleted]           BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Dashboards] PRIMARY KEY CLUSTERED ([Id] ASC)
);


GO
CREATE NONCLUSTERED INDEX [IX_Dashboards_IsPublic]
    ON [DataDashboard].[Dashboards]([IsPublic]) WHERE [IsDeleted] = 0;
