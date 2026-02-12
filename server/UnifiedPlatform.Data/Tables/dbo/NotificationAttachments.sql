CREATE TABLE [dbo].[NotificationAttachments] (
    [NotificationId]    INT NOT NULL,
    [FileAttachmentId]  INT NOT NULL,

    CONSTRAINT [PK_NotificationAttachments] PRIMARY KEY CLUSTERED ([NotificationId] ASC, [FileAttachmentId] ASC),
    CONSTRAINT [FK_NotificationAttachments_Notifications] FOREIGN KEY ([NotificationId]) REFERENCES [dbo].[Notifications] ([Id]),
    CONSTRAINT [FK_NotificationAttachments_FileAttachments] FOREIGN KEY ([FileAttachmentId]) REFERENCES [dbo].[FileAttachments] ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_NotificationAttachments_FileAttachmentId]
    ON [dbo].[NotificationAttachments]([FileAttachmentId] ASC);
