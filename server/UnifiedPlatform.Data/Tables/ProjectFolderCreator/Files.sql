CREATE TABLE [ProjectFolderCreator].[Files] (
    [Id]               INT             IDENTITY (1, 1) NOT NULL,
    [Name]             NVARCHAR (4000) NOT NULL,
    [StandardId]       INT             NOT NULL,
    [FolderId]         INT             NULL,
    [FileAttachmentId] INT             NOT NULL,
    [CreatedUTC]       BIGINT          NOT NULL,
    [CreatedBy]        NVARCHAR (50)   NOT NULL,
    [ModifiedUTC]      BIGINT          NOT NULL,
    [ModifiedBy]       NVARCHAR (50)   NOT NULL,
    [IsDeleted]        BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Files] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Files_Standards] FOREIGN KEY ([StandardId]) REFERENCES [ProjectFolderCreator].[Standards] ([Id]),
    CONSTRAINT [FK_Files_Folders] FOREIGN KEY ([FolderId]) REFERENCES [ProjectFolderCreator].[Folders] ([Id]),
    CONSTRAINT [FK_Files_FileAttachments] FOREIGN KEY ([FileAttachmentId]) REFERENCES [dbo].[FileAttachments] ([Id])
);


GO
CREATE NONCLUSTERED INDEX [IX_Files_StandardId]
    ON [ProjectFolderCreator].[Files]([StandardId]);
