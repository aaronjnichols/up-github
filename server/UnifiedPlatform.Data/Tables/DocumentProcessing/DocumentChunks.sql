CREATE TABLE [DocumentProcessing].[DocumentChunks] (
    [Id]            BIGINT          IDENTITY NOT NULL PRIMARY KEY,
    [DocumentId]    INT             NOT NULL,
    [ChunkId]       INT             NOT NULL,
    [Headings]      NVARCHAR (4000) NOT NULL,
    [Content]       NVARCHAR (MAX)  NOT NULL,
    [ElementType]   NVARCHAR (100)  NULL,
    [PageNumber]    INT             NULL,
    [BBoxL]         DECIMAL (6, 3)  NULL,
    [BBoxT]         DECIMAL (6, 3)  NULL,
    [BBoxR]         DECIMAL (6, 3)  NULL,
    [BBoxB]         DECIMAL (6, 3)  NULL,
    [BBoxOrigin]    NVARCHAR (50)   NULL,
    [CharSpanStart] INT             NULL,
    [CharSpanEnd]   INT             NULL,
    [Embedding]     VECTOR(768)     NULL,
    [CreatedUTC]    BIGINT          NOT NULL,
    [CreatedBy]     NVARCHAR (50)   DEFAULT ('') NOT NULL,
    [ModifiedUTC]   BIGINT          NOT NULL,
    [ModifiedBy]    NVARCHAR (50)   NOT NULL,
    [IsDeleted]     BIT             DEFAULT (0) NOT NULL
);


GO
ALTER TABLE [DocumentProcessing].[DocumentChunks]
    ADD CONSTRAINT [FK_DocumentChunks_Documents] FOREIGN KEY ([DocumentId]) REFERENCES [DocumentProcessing].[Documents] ([Id]);
