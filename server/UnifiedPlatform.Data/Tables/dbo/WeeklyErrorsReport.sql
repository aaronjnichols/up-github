CREATE TABLE [dbo].[WeeklyErrorsReport] (
    [Id]               BIGINT         IDENTITY (1, 1) NOT NULL,
    [PeriodStartUtc]   BIGINT         NOT NULL,
    [PeriodEndUtc]     BIGINT         NOT NULL,
    [Status]           NVARCHAR (30)  NOT NULL,
    [NotificationId]   INT            NULL,
    [AttemptCount]     INT            DEFAULT ((0)) NOT NULL,
    [LastAttemptUtc]   BIGINT         NULL,
    [SentUtc]          BIGINT         NULL,
    [TotalOccurrences] INT            DEFAULT ((0)) NOT NULL,
    [IsTest]           BIT            DEFAULT ((0)) NOT NULL,
    [Subject]          NVARCHAR (300) NULL,
    [ErrorMessage]     NVARCHAR (MAX) NULL,
    [CreatedUtc]       BIGINT         NOT NULL,
    [ModifiedUtc]      BIGINT         NOT NULL,
    CONSTRAINT [PK_WeeklyErrorsReport] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_WeeklyErrorsReport_Notifications_NotificationId] FOREIGN KEY ([NotificationId]) REFERENCES [dbo].[Notifications] ([Id])
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_WeeklyErrorsReport_PeriodEndUtc]
    ON [dbo].[WeeklyErrorsReport]([PeriodEndUtc] ASC);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_WeeklyErrorsReport_NotificationId]
    ON [dbo].[WeeklyErrorsReport]([NotificationId] ASC)
    WHERE [NotificationId] IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX [IX_WeeklyErrorsReport_Status_PeriodEndUtc]
    ON [dbo].[WeeklyErrorsReport]([Status] ASC, [PeriodEndUtc] ASC);
GO
