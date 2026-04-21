CREATE TABLE [dbo].[EmailSubscriptions] (
    [Id]                    INT             IDENTITY (1, 1) NOT NULL,
    [ModuleCode]            NVARCHAR (50)   NOT NULL,
    [SubscriberUsername]     NVARCHAR (100)  NOT NULL,
    [SubscriberEmail]       NVARCHAR (256)  NOT NULL,
    [SubscriberDisplayName] NVARCHAR (200)  NOT NULL,
    [Subject]               NVARCHAR (200)  NOT NULL,
    [FilterConfigJson]      NVARCHAR (MAX)  NOT NULL,
    [ScheduleConfigJson]    NVARCHAR (MAX)  NOT NULL,
    [TimeZoneId]            NVARCHAR (100)  NOT NULL,
    [RollingWindowDays]     INT             NOT NULL,
    [IsActive]              BIT             DEFAULT ((1)) NOT NULL,
    [LastExecutionUtc]      BIGINT          NULL,
    [NextExecutionUtc]      BIGINT          NULL,
    [LastErrorMessage]      NVARCHAR (MAX)  NULL,
    [ConsecutiveFailures]   INT             DEFAULT ((0)) NOT NULL,
    [CreatedUtc]            BIGINT          NOT NULL,
    [CreatedBy]             NVARCHAR (50)   NOT NULL,
    [ModifiedUtc]           BIGINT          NOT NULL,
    [ModifiedBy]            NVARCHAR (50)   NOT NULL,
    [IsDeleted]             BIT             DEFAULT ((0)) NOT NULL,
    CONSTRAINT [PK_EmailSubscriptions] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_EmailSubscriptions_NextExecution]
    ON [dbo].[EmailSubscriptions]([IsActive] ASC, [IsDeleted] ASC, [NextExecutionUtc] ASC)
    WHERE [IsActive] = 1 AND [IsDeleted] = 0;
GO

CREATE NONCLUSTERED INDEX [IX_EmailSubscriptions_Subscriber]
    ON [dbo].[EmailSubscriptions]([SubscriberUsername] ASC, [ModuleCode] ASC)
    WHERE [IsDeleted] = 0;
