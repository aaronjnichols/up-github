CREATE TABLE [Support].[TrendingIssueSnapshots]
(
    [Id]                BIGINT IDENTITY(1,1) NOT NULL,
    [CapturedAt]        BIGINT NOT NULL,
    [ErrorCode]         NVARCHAR(100) NOT NULL,
    [DisplayText]       NVARCHAR(200) NOT NULL,
    [Title]             NVARCHAR(200) NOT NULL DEFAULT (''),
    [Summary]           NVARCHAR(500) NULL,
    [Count]             INT NOT NULL,
    [AffectedUsers]     INT NULL,
    [FirstSeen]         BIGINT NULL,
    [LastSeen]          BIGINT NULL,
    [TopOperationName]  NVARCHAR(200) NULL,
    [TopExceptionType]  NVARCHAR(200) NULL,
    [DeltaCount]        INT NULL,
    [PercentChange]     DECIMAL(9,2) NULL,
    [RecentErrorsJson]  NVARCHAR(MAX) NULL,
    [HasArticle]        BIT NOT NULL DEFAULT 0,
    [ArticleId]         INT NULL,
    
    CONSTRAINT [PK_Support_TrendingIssueSnapshots] PRIMARY KEY CLUSTERED ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_TrendingIssueSnapshots_CapturedAt] 
    ON [Support].[TrendingIssueSnapshots] ([CapturedAt] DESC);
GO

