CREATE TABLE [DueDiligence].[ReportRequestFiles] (
    [Id]              INT             IDENTITY (1, 1) NOT NULL,
    [ReportRequestId] INT             NOT NULL,
    [FileName]        NVARCHAR (4000) NOT NULL,
    [FileType]        NVARCHAR (100)  NOT NULL,
    [FileSize]        BIGINT          NOT NULL,
    [FileUrl]         NVARCHAR (4000) NOT NULL,
    [CreatedUTC]      BIGINT          NOT NULL,
    [CreatedBy]       NVARCHAR (50)   NOT NULL,
    [ModifiedUTC]     BIGINT          NOT NULL,
    [ModifiedBy]      NVARCHAR (50)   NOT NULL,
    [IsDeleted]       BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ReportRequestFiles] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ReportRequestFiles_ReportRequests] FOREIGN KEY ([ReportRequestId]) REFERENCES [DueDiligence].[ReportRequests] ([Id]) ON DELETE CASCADE
);
