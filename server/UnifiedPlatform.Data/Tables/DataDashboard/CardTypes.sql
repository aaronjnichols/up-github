CREATE TABLE [DataDashboard].[CardTypes] (
    [Id]          INT             IDENTITY (1, 1) NOT NULL,
    [Code]        NVARCHAR (50)   NOT NULL,
    [Name]        NVARCHAR (255)  NOT NULL,
    [Description] NVARCHAR (MAX)  NULL,
    [CreatedUtc]  BIGINT          NOT NULL,
    [CreatedBy]   NVARCHAR (50)   NOT NULL,
    [ModifiedUtc] BIGINT          NOT NULL,
    [ModifiedBy]  NVARCHAR (50)   NOT NULL,
    [IsDeleted]   BIT             DEFAULT 0 NOT NULL,
    [IsMetric]    BIT             DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_CardTypes] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_CardTypes_Code] UNIQUE ([Code])
);
