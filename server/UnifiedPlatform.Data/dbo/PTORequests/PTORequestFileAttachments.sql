CREATE TABLE [dbo].[PTORequestFileAttachments]
(
	[PTORequestId] INT NOT NULL , 
    [FileAttachmentId] INT NOT NULL, 
    PRIMARY KEY ([PTORequestId], [FileAttachmentId]), 
    CONSTRAINT [FK_PTORequestFileAttachments_PTORequests] FOREIGN KEY ([PTORequestId]) REFERENCES [dbo].[PTORequests]([Id]),
    CONSTRAINT [FK_PTORequestFileAttachments_FileAttachments] FOREIGN KEY ([FileAttachmentId]) REFERENCES [dbo].[FileAttachments]([Id])
)
