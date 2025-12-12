CREATE TABLE [ProjectFolderCreator].[Folders] (
    [Id]             INT             IDENTITY (1, 1) NOT NULL,
    [StandardId]     INT             NOT NULL,
    [ParentFolderId] INT             NULL,
    [Name]           NVARCHAR (4000) NOT NULL,
    [CreatedUTC]     BIGINT          NOT NULL,
    [CreatedBy]      NVARCHAR (50)   NOT NULL,
    [ModifiedUTC]    BIGINT          NOT NULL,
    [ModifiedBy]     NVARCHAR (50)   NOT NULL,
    [IsDeleted]      BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Folders] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Folders_Standards] FOREIGN KEY ([StandardId]) REFERENCES [ProjectFolderCreator].[Standards] ([Id]),
    CONSTRAINT [FK_Folders_ParentFolders] FOREIGN KEY ([ParentFolderId]) REFERENCES [ProjectFolderCreator].[Folders] ([Id])
);


GO
CREATE NONCLUSTERED INDEX [IX_Folders_StandardId]
    ON [ProjectFolderCreator].[Folders]([StandardId]);
