CREATE TABLE [TitleResearch].[RequestSets]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [Name] NVARCHAR (255) NOT NULL,
    [RequestId] INT NOT NULL,
    [CreatedUTC] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUTC] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    [IsDeleted] BIT DEFAULT (0) NOT NULL,
    [ProcessingStartedUtc] BIGINT NULL,
    [ProcessingCompletedUtc] BIGINT NULL,
    [Status] NVARCHAR (50) NOT NULL DEFAULT 'PENDING',
    [OutputUrl] NVARCHAR (4000) NULL,
    CONSTRAINT [PK_SetRequests] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_RequestSets_Requests] FOREIGN KEY ([RequestId]) REFERENCES [TitleResearch].[Requests]([Id])
)
