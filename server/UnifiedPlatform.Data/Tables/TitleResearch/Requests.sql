CREATE TABLE [TitleResearch].[Requests]
(
  [Id] INT IDENTITY (1, 1) NOT NULL,
  [Name] NVARCHAR (255) NOT NULL,
  [CreatedUTC] BIGINT NOT NULL,
  [CreatedBy] NVARCHAR (50) NOT NULL,
  [ModifiedUTC] BIGINT NOT NULL,
  [ModifiedBy] NVARCHAR (50) NOT NULL,
  [IsDeleted] BIT DEFAULT (0) NOT NULL,
  [ProcessingStartedUtc] BIGINT NULL,
  [ProcessingCompletedUtc] BIGINT NULL,
  [Status] NVARCHAR (50) NOT NULL DEFAULT 'PENDING',
  CONSTRAINT [PK_Requests] PRIMARY KEY CLUSTERED ([Id] ASC)
)
