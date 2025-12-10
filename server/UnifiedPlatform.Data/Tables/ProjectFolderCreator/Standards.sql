CREATE TABLE [ProjectFolderCreator].[Standards] (
    [Id]          INT           IDENTITY (1, 1) NOT NULL,
    [Name]        NVARCHAR (50) NOT NULL,
    [IsEnabled]   BIT           DEFAULT (0) NOT NULL,
    [CreatedUTC]  BIGINT        NOT NULL,
    [CreatedBy]   NVARCHAR (50) NOT NULL,
    [ModifiedUTC] BIGINT        NOT NULL,
    [ModifiedBy]  NVARCHAR (50) NOT NULL,
    [IsDeleted]   BIT           DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Standards] PRIMARY KEY CLUSTERED ([Id] ASC)
);
