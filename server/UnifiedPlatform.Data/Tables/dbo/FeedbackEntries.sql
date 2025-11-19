CREATE TABLE [dbo].[FeedbackEntries] (
    [Id]            INT             IDENTITY (1, 1) NOT NULL PRIMARY KEY,
    [UserName]      NVARCHAR (50)   NOT NULL,
    [FeedbackText]  NVARCHAR (4000) NOT NULL,
    [SubmittedDate] DATETIME2       DEFAULT GETUTCDATE() NOT NULL
);


GO
CREATE NONCLUSTERED INDEX [IX_FeedbackEntries_UserName]
    ON [dbo].[FeedbackEntries]([UserName])
    INCLUDE([FeedbackText], [SubmittedDate]);


GO
CREATE NONCLUSTERED INDEX [IX_FeedbackEntries_SubmittedAt]
    ON [dbo].[FeedbackEntries]([SubmittedDate] DESC)
    INCLUDE([UserName]);
