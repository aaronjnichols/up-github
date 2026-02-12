CREATE TABLE [dbo].[Notifications] (
    [Id]                   INT            IDENTITY (1, 1) NOT NULL,
    [Type]                 NVARCHAR (50)  NOT NULL,
    [SenderIdentifier]     NVARCHAR (255) NOT NULL,
    [Recipient]            NVARCHAR (255) NOT NULL,
    [Subject]              NVARCHAR (500) NULL,
    [Body]                 NVARCHAR (MAX) NOT NULL,
    [IsHtml]               BIT            DEFAULT ((0)) NOT NULL,
    [Metadata]             NVARCHAR (MAX) NULL,
    [Priority]             INT            DEFAULT ((0)) NOT NULL,
    [ScheduledSendTimeUTC] BIGINT         NOT NULL,
    [SentTimeUTC]          BIGINT         NULL,
    [ReadTimeUTC]          BIGINT         NULL,
    [Status]               NVARCHAR (50)  DEFAULT ('Pending') NOT NULL,
    [RetryCount]           INT            DEFAULT ((0)) NOT NULL,
    [NextRetryTimeUTC]     BIGINT         NULL,
    [LockedUntilUTC]       BIGINT         NULL,
    [LockedBy]             NVARCHAR (100) NULL,
    [ErrorMessage]         NVARCHAR (MAX) NULL,
    [CreatedUTC]           BIGINT         NOT NULL,
    [CreatedBy]            NVARCHAR (50)  NOT NULL,
    [ModifiedUTC]          BIGINT         NOT NULL,
    [ModifiedBy]           NVARCHAR (50)  NOT NULL,
    [IsDeleted]            BIT            DEFAULT ((0)) NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY CLUSTERED ([Id] ASC)
);


GO
EXECUTE sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Email, SMS, Push, etc.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Notifications', @level2type = N'COLUMN', @level2name = N'Type';


GO
EXECUTE sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Email: sender username, SMS: sender phone, etc.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Notifications', @level2type = N'COLUMN', @level2name = N'SenderIdentifier';


GO
EXECUTE sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Recipient (email, phone number, etc.)', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Notifications', @level2type = N'COLUMN', @level2name = N'Recipient';


GO
EXECUTE sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Subject (for email) or null for SMS', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Notifications', @level2type = N'COLUMN', @level2name = N'Subject';


GO
EXECUTE sys.sp_addextendedproperty @name = N'MS_Description', @value = N'JSON for channel-specific options', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Notifications', @level2type = N'COLUMN', @level2name = N'Metadata';


GO
EXECUTE sys.sp_addextendedproperty @name = N'MS_Description', @value = N'0 = Normal, 1 = High, 2 = Critical', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Notifications', @level2type = N'COLUMN', @level2name = N'Priority';


GO
EXECUTE sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Pending, Processing, Sent, Failed, Abandoned', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Notifications', @level2type = N'COLUMN', @level2name = N'Status';


GO
CREATE NONCLUSTERED INDEX [IX_Notifications_Type_Status_Priority_ScheduledSendTimeUTC]
    ON [dbo].[Notifications]([Type] ASC, [Status] ASC, [Priority] DESC, [ScheduledSendTimeUTC] ASC)
    INCLUDE([LockedUntilUTC], [NextRetryTimeUTC]);
