CREATE TABLE [TitleResearch].[RequestSetFiles]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [FileName] NVARCHAR (4000) NOT NULL,
    [FileType] NVARCHAR (100) NOT NULL,
    [FileSize] BIGINT NOT NULL,
    [FileUrl] NVARCHAR (4000) NOT NULL,
    [RequestSetId] INT NOT NULL,
    [CreatedUTC] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUTC] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    [IsDeleted] BIT DEFAULT (0) NOT NULL,
    [ProcessingStartedUtc] BIGINT NULL,
    [ProcessingCompletedUtc] BIGINT NULL,
    [Status] NVARCHAR (50) NOT NULL DEFAULT 'PENDING',
    [Response] NVARCHAR(MAX) NULL,
    [Log] NVARCHAR (MAX) NULL,
    CONSTRAINT [PK_SetRequestFiles] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_RequestSetFiles_RequestSets] FOREIGN KEY ([RequestSetId]) REFERENCES [TitleResearch].[RequestSets]([Id])
)
