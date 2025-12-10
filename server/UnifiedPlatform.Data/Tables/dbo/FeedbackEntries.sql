CREATE TABLE [dbo].[FeedbackEntries] (
    [Id]           INT             IDENTITY (1, 1) NOT NULL,
    [Route]        NVARCHAR (255)  NOT NULL,
    [FeedbackText] NVARCHAR (4000) NOT NULL,
    [CreatedUTC]   BIGINT          NOT NULL,
    [CreatedBy]    NVARCHAR (50)   NOT NULL,
    [ModifiedUTC]  BIGINT          NOT NULL,
    [ModifiedBy]   NVARCHAR (50)   NOT NULL,
    [IsDeleted]    BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_FeedbackEntries] PRIMARY KEY CLUSTERED ([Id] ASC)
);
