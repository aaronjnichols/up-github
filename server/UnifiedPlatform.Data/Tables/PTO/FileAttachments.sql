CREATE TABLE [PTO].[FileAttachments] (
    [PTORequestId]     INT NOT NULL,
    [FileAttachmentId] INT NOT NULL,
    CONSTRAINT [PK_FileAttachments] PRIMARY KEY CLUSTERED ([PTORequestId] ASC, [FileAttachmentId] ASC),
    CONSTRAINT [FK_FileAttachments_Requests] FOREIGN KEY ([PTORequestId]) REFERENCES [PTO].[Requests] ([Id]),
    CONSTRAINT [FK_FileAttachments_FileAttachments] FOREIGN KEY ([FileAttachmentId]) REFERENCES [dbo].[FileAttachments] ([Id])
);
