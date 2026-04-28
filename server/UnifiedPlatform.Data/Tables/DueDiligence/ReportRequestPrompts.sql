CREATE TABLE [DueDiligence].[ReportRequestPrompts]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [ReportRequestId] INT NOT NULL,
    [PromptId] INT NOT NULL,
    [PromptType] NVARCHAR (50) NOT NULL,
    [CreatedUTC] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUTC] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    [IsDeleted] BIT DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ReportRequestPrompts] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ReportRequestPrompts_ReportRequests] FOREIGN KEY ([ReportRequestId]) REFERENCES [DueDiligence].[ReportRequests]([Id]),
    CONSTRAINT [FK_ReportRequestPrompts_Prompts] FOREIGN KEY ([PromptId]) REFERENCES [DueDiligence].[Prompts]([Id])
);
