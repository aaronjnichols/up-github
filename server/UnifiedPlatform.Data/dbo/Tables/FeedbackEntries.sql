CREATE TABLE [dbo].[FeedbackEntries]
(
	[Id] INT NOT NULL PRIMARY KEY IDENTITY(1,1),
	[UserName] NVARCHAR(50) NOT NULL,
	[FeedbackText] NVARCHAR(4000) NOT NULL,
	[SubmittedDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE()
)
GO

-- Index for searching feedback by user
CREATE NONCLUSTERED INDEX [IX_FeedbackEntries_UserName] 
	ON [dbo].[FeedbackEntries] ([UserName])
	INCLUDE ([FeedbackText], [SubmittedDate])
GO

-- Index for sorting feedback by submission time
CREATE NONCLUSTERED INDEX [IX_FeedbackEntries_SubmittedAt] 
	ON [dbo].[FeedbackEntries] ([SubmittedDate] DESC)
	INCLUDE ([UserName])
GO
