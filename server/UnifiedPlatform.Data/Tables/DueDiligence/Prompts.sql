CREATE TABLE [DueDiligence].[Prompts]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [PromptProfileId] INT NOT NULL,
    [PromptType] NVARCHAR (50) NOT NULL,
    [Prompt] NVARCHAR (MAX) NOT NULL,
    [CreatedUTC] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUTC] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    [IsDeleted] BIT DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Prompts] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Prompts_ReportPromptProfiles] FOREIGN KEY ([PromptProfileId]) REFERENCES [DueDiligence].[ReportPromptProfiles]([Id])
);
