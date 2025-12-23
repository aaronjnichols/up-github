CREATE TABLE [DocumentProcessing].[DocumentGroups] (
    [Id]          INT              IDENTITY NOT NULL PRIMARY KEY,
    [Code]        UNIQUEIDENTIFIER NOT NULL,
    [Name]        NVARCHAR (200)   NOT NULL,
    [Description] NVARCHAR (1000)  NOT NULL,
    [SearchHint]  NVARCHAR (2000)  NULL,
    [IsActive]    BIT              DEFAULT (1) NOT NULL,
    [CreatedUTC]  BIGINT           NOT NULL,
    [CreatedBy]   NVARCHAR (50)    DEFAULT ('') NOT NULL,
    [ModifiedUTC] BIGINT           NOT NULL,
    [ModifiedBy]  NVARCHAR (50)    NOT NULL,
    [IsDeleted]   BIT              DEFAULT (0) NOT NULL
);
