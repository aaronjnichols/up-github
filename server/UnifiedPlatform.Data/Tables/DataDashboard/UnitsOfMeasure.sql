CREATE TABLE [DataDashboard].[UnitsOfMeasure] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [Name]        NVARCHAR (255) NOT NULL,
    [CreatedUTC]  BIGINT         NOT NULL,
    [CreatedBy]   NVARCHAR (50)  NOT NULL,
    [ModifiedUTC] BIGINT         NOT NULL,
    [ModifiedBy]  NVARCHAR (50)  NOT NULL,
    [IsDeleted]   BIT            DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_UnitsOfMeasure] PRIMARY KEY CLUSTERED ([Id] ASC)
);
