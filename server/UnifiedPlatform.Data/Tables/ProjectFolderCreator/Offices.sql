CREATE TABLE [ProjectFolderCreator].[Offices] (
    [Id]          INT           IDENTITY (1, 1) NOT NULL,
    [Name]        NVARCHAR (50) NOT NULL,
    [IsEnabled]   BIT           NOT NULL,
    [CreatedBy]   NVARCHAR (50) NOT NULL,
    [CreatedUTC]  BIGINT        NOT NULL,
    [ModifiedUTC] BIGINT        NOT NULL,
    [ModifiedBy]  NVARCHAR (50) NOT NULL,
    [IsDeleted]   BIT           DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Offices] PRIMARY KEY CLUSTERED ([Id] ASC)
);
