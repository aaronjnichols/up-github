CREATE TABLE [TaskTracker].[TaskAttachments] (
    [TaskId]           INT NOT NULL,
    [FileAttachmentId] INT NOT NULL,
    CONSTRAINT [PK_TaskAttachments] PRIMARY KEY CLUSTERED ([TaskId] ASC, [FileAttachmentId] ASC),
    CONSTRAINT [FK_TaskAttachments_FileAttachments] FOREIGN KEY ([FileAttachmentId])
        REFERENCES [dbo].[FileAttachments] ([Id]),
    CONSTRAINT [FK_TaskAttachments_Tasks] FOREIGN KEY ([TaskId])
        REFERENCES [TaskTracker].[Tasks] ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_TaskAttachments_FileAttachmentId]
    ON [TaskTracker].[TaskAttachments]([FileAttachmentId] ASC);
GO
