CREATE TABLE [DocumentProcessing].[Documents] (
    [Id]               INT             IDENTITY NOT NULL PRIMARY KEY,
    [DocumentGroupId]  INT             NOT NULL,
    [FileName]         NVARCHAR (4000) NOT NULL,
    [FileType]         NVARCHAR (100)  NOT NULL,
    [FileSize]         BIGINT          NOT NULL,
    [FileUrl]          NVARCHAR (4000) NOT NULL,
    [ChunkingStartUTC] BIGINT          NULL,
    [ChunkingEndUTC]   BIGINT          NULL,
    [EmbedStartUTC]    BIGINT          NULL,
    [EmbedEndUTC]      BIGINT          NULL,
    [CreatedUTC]       BIGINT          NOT NULL,
    [CreatedBy]        NVARCHAR (50)   DEFAULT ('') NOT NULL,
    [ModifiedUTC]      BIGINT          NOT NULL,
    [ModifiedBy]       NVARCHAR (50)   NOT NULL,
    [IsDeleted]        BIT             DEFAULT (0) NOT NULL
);


GO
ALTER TABLE [DocumentProcessing].[Documents]
    ADD CONSTRAINT [FK_Document_DocumentGroups] FOREIGN KEY ([DocumentGroupId]) REFERENCES [DocumentProcessing].[DocumentGroups] ([Id]);
