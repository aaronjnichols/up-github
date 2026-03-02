CREATE TABLE [Support].[ErrorCodeMappings]
(
    [Id]            INT IDENTITY(1,1) NOT NULL,
    [ErrorCode]     NVARCHAR(100) NOT NULL,
    [ArticleId]     INT NOT NULL,
    [Description]   NVARCHAR(200) NOT NULL,
    [IsActive]      BIT NOT NULL DEFAULT 1,
    [CreatedAt]     BIGINT NOT NULL,
    [CreatedBy]     NVARCHAR(100) NOT NULL,
    
    CONSTRAINT [PK_Support_ErrorCodeMappings] PRIMARY KEY CLUSTERED ([Id]),
    CONSTRAINT [UQ_Support_ErrorCodeMappings_ErrorCode_ArticleId] UNIQUE NONCLUSTERED ([ErrorCode], [ArticleId]),
    CONSTRAINT [FK_ErrorCodeMappings_Article] 
        FOREIGN KEY ([ArticleId]) 
        REFERENCES [Support].[SupportArticles]([Id]) 
        ON DELETE CASCADE
);
GO

CREATE NONCLUSTERED INDEX [IX_ErrorCodeMappings_IsActive] 
ON [Support].[ErrorCodeMappings] ([IsActive]) 
WHERE [IsActive] = 1;
GO

CREATE NONCLUSTERED INDEX [IX_ErrorCodeMappings_ErrorCode]
ON [Support].[ErrorCodeMappings] ([ErrorCode]);
GO
