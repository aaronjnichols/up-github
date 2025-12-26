CREATE TABLE [DataDashboard].[ChartTypes] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [Code]        NVARCHAR (50)  NOT NULL,
    [Name]        NVARCHAR (255) NOT NULL,
    [Description] NVARCHAR (500) NULL,
    [IsActive]    BIT            DEFAULT (1) NOT NULL,
    [CreatedUTC]  BIGINT         NOT NULL,
    [CreatedBy]   NVARCHAR (50)  NOT NULL,
    [ModifiedUTC] BIGINT         NOT NULL,
    [ModifiedBy]  NVARCHAR (50)  NOT NULL,
    [IsDeleted]   BIT            DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ChartTypes] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_ChartTypes_Code] UNIQUE ([Code])
);

GO
CREATE NONCLUSTERED INDEX [IX_ChartTypes_IsActive]
    ON [DataDashboard].[ChartTypes]([IsActive]) WHERE [IsDeleted] = 0;
