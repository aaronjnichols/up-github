CREATE TABLE [DueDiligence].[ReportRequests]
(
  [Id] INT IDENTITY (1, 1) NOT NULL,
  [ProjectName] NVARCHAR (255) NOT NULL,
  [ProjectNumber] NVARCHAR (255) NOT NULL,
  [CompanyName] NVARCHAR (255) NOT NULL,
  [DrawnBy] NVARCHAR (255) NOT NULL,
  [LogoUrl] NVARCHAR (255) NOT NULL,
  [MapScale] INT NOT NULL,
  [IncludeReport] BIT NOT NULL DEFAULT (0),
  [PromptProfileId] INT NULL,
  [CreatedUTC] BIGINT NOT NULL,
  [CreatedBy] NVARCHAR (50) NOT NULL,
  [ModifiedUTC] BIGINT NOT NULL,
  [ModifiedBy] NVARCHAR (50) NOT NULL,
  [IsDeleted] BIT DEFAULT (0) NOT NULL,
  [ProcessingStartedUtc] BIGINT NULL,
  [ProcessingCompletedUtc] BIGINT NULL,
  [Status] NVARCHAR (50) NOT NULL DEFAULT 'PENDING',
  CONSTRAINT [PK_ReportRequests] PRIMARY KEY CLUSTERED ([Id] ASC),
  CONSTRAINT [FK_ReportRequests_ReportPromptProfiles] FOREIGN KEY ([PromptProfileId]) REFERENCES [DueDiligence].[ReportPromptProfiles]([Id])
);
