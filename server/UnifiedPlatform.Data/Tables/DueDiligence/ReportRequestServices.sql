CREATE TABLE [DueDiligence].[ReportRequestServices]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [ReportRequestId] INT NOT NULL,
    [ServiceId] INT NOT NULL,
    [ServiceOptionsJson] NVARCHAR(MAX) NULL,
    [SelectedOutputsJson] NVARCHAR(MAX) NULL,
    [Status] NVARCHAR (50) NOT NULL DEFAULT 'PENDING',
    [ProcessingStartedUtc] BIGINT NULL,
    [ProcessingCompletedUtc] BIGINT NULL,
    [CreatedUTC] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUTC] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    [IsDeleted] BIT DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ReportRequestServices] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ReportRequestServices_ReportRequests] FOREIGN KEY ([ReportRequestId]) REFERENCES [DueDiligence].[ReportRequests] ([Id]),
    CONSTRAINT [FK_ReportRequestServices_Services] FOREIGN KEY ([ServiceId]) REFERENCES [DueDiligence].[Services] ([Id])
);
