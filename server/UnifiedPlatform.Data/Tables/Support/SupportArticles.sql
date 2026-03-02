CREATE TABLE [Support].[SupportArticles]
(
    -- Primary Key
    [Id]                INT IDENTITY(1,1) NOT NULL,
    
    -- Core Fields
    [Slug]              NVARCHAR(120) NOT NULL,
    [Title]             NVARCHAR(200) NOT NULL,
    [Summary]           NVARCHAR(500) NOT NULL,
    [ContentJson]       NVARCHAR(MAX) NOT NULL,
    
    -- Status Management
    [Status]            TINYINT NOT NULL DEFAULT 0,
    
    -- Audit Fields (UnixMS)
    [CreatedAt]         BIGINT NOT NULL,
    [CreatedBy]         NVARCHAR(100) NOT NULL,
    [ModifiedAt]        BIGINT NULL,
    [ModifiedBy]        NVARCHAR(100) NULL,
    
    CONSTRAINT [PK_Support_SupportArticles] PRIMARY KEY CLUSTERED ([Id]),
    CONSTRAINT [UQ_Support_SupportArticles_Slug] UNIQUE NONCLUSTERED ([Slug])
);
GO

CREATE NONCLUSTERED INDEX [IX_SupportArticles_Status] 
    ON [Support].[SupportArticles] ([Status]);
GO

CREATE NONCLUSTERED INDEX [IX_SupportArticles_ModifiedAt] 
    ON [Support].[SupportArticles] ([ModifiedAt] DESC) 
    WHERE [Status] = 0;
GO

