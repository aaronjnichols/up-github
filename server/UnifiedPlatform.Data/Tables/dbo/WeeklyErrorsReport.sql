CREATE TABLE [dbo].[WeeklyErrorsReport] (
    [Id]               BIGINT         IDENTITY (1, 1) NOT NULL,
    [PeriodStartUtc]   BIGINT         NOT NULL,
    [PeriodEndUtc]     BIGINT         NOT NULL,
    [Status]           NVARCHAR (30)  NOT NULL,
    [AttemptCount]     INT            DEFAULT ((0)) NOT NULL,
    [LastAttemptUtc]   BIGINT         NULL,
    [SentUtc]          BIGINT         NULL,
    [TotalOccurrences] INT            DEFAULT ((0)) NOT NULL,
    [IsTest]           BIT            DEFAULT ((0)) NOT NULL,
    [Subject]          NVARCHAR (300) NULL,
    [ErrorMessage]     NVARCHAR (MAX) NULL,
    [CreatedUtc]       BIGINT         NOT NULL,
    [ModifiedUtc]      BIGINT         NOT NULL,
    CONSTRAINT [PK_WeeklyErrorsReport] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_WeeklyErrorsReport_PeriodEndUtc]
    ON [dbo].[WeeklyErrorsReport]([PeriodEndUtc] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_WeeklyErrorsReport_Status_PeriodEndUtc]
    ON [dbo].[WeeklyErrorsReport]([Status] ASC, [PeriodEndUtc] ASC);
GO
