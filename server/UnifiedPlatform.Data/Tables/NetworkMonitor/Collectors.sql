CREATE TABLE [NetworkMonitor].[Collectors] (
    [Id]                      INT            IDENTITY (1, 1) NOT NULL,
    [CollectorIdentifier]     NVARCHAR (100) NOT NULL,
    [DisplayName]             NVARCHAR (200) NOT NULL,
    [HostName]                NVARCHAR (200) NOT NULL,
    [LastRegistrationUtc]     BIGINT         NULL,
    [LastRegistrationAddress] NVARCHAR (45)  NULL,
    [LastRegistrationVersion] NVARCHAR (50)  NULL,
    [LastHeartbeatUtc]        BIGINT         NULL,
    [LastHeartbeatAddress]    NVARCHAR (45)  NULL,
    [LastHeartbeatVersion]    NVARCHAR (50)  NULL,
    [HeartbeatIntervalSeconds] INT           NOT NULL CONSTRAINT [DF_Collectors_HeartbeatIntervalSeconds] DEFAULT (60),
    [OfflineThresholdSeconds]  INT           NOT NULL CONSTRAINT [DF_Collectors_OfflineThresholdSeconds] DEFAULT (300),
    [CollectorAuthTokenHash]  NVARCHAR (64)  NULL,
    [CollectorAuthTokenIssuedUtc] BIGINT     NULL,
    [CreatedUtc]              BIGINT         NOT NULL,
    [CreatedBy]               NVARCHAR (100) NOT NULL,
    [ModifiedUtc]             BIGINT         NOT NULL,
    [ModifiedBy]              NVARCHAR (100) NOT NULL,
    [IsDeleted]               BIT            DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Collectors] PRIMARY KEY CLUSTERED ([Id] ASC)
 );


GO
CREATE UNIQUE INDEX [UQ_Collectors_CollectorIdentifier]
    ON [NetworkMonitor].[Collectors]([CollectorIdentifier])
    WHERE [IsDeleted] = 0;


GO
CREATE INDEX [IX_Collectors_LastHeartbeatUtc]
    ON [NetworkMonitor].[Collectors]([LastHeartbeatUtc] DESC)
    WHERE [IsDeleted] = 0;
