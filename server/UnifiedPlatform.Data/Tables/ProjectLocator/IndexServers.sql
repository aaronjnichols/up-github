CREATE TABLE [ProjectLocator].[IndexServers] (
    [Id]          INT             IDENTITY (1, 1) NOT NULL,
    [Name]        NVARCHAR (50)   NOT NULL,
    [Description] NVARCHAR (4000) NOT NULL,
    [Url]         NVARCHAR (4000) NOT NULL,
    [CreatedUTC]  BIGINT          NOT NULL,
    [CreatedBy]   NVARCHAR (50)   DEFAULT ('') NOT NULL,
    [ModifiedUTC] BIGINT          NOT NULL,
    [ModifiedBy]  NVARCHAR (50)   NOT NULL,
    [IsDeleted]   BIT             DEFAULT (0) NOT NULL,
    [IsEnabled]   BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_IndexServers] PRIMARY KEY CLUSTERED ([Id] ASC)
);
