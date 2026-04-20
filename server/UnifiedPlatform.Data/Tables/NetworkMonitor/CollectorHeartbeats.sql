CREATE TABLE [NetworkMonitor].[CollectorHeartbeats] (
    [Id]                       BIGINT           IDENTITY (1, 1) NOT NULL,
    [CollectorId]              INT              NOT NULL,
    [HeartbeatId]              UNIQUEIDENTIFIER NOT NULL,
    [CollectorHeartbeatUtc]    BIGINT           NOT NULL,
    [ReceivedUtc]              BIGINT           NOT NULL,
    [RemoteAddress]            NVARCHAR (45)    NULL,
    [CollectorVersion]         NVARCHAR (50)    NULL,
    [HeartbeatIntervalSeconds] INT              NOT NULL,
    [CreatedUtc]               BIGINT           NOT NULL,
    [CreatedBy]                NVARCHAR (100)   NOT NULL,
    CONSTRAINT [PK_CollectorHeartbeats] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_CollectorHeartbeats_Collectors] FOREIGN KEY ([CollectorId]) REFERENCES [NetworkMonitor].[Collectors] ([Id])
);


GO
CREATE UNIQUE INDEX [UQ_CollectorHeartbeats_CollectorId_HeartbeatId]
    ON [NetworkMonitor].[CollectorHeartbeats]([CollectorId], [HeartbeatId]);


GO
CREATE INDEX [IX_CollectorHeartbeats_CollectorId_ReceivedUtc]
    ON [NetworkMonitor].[CollectorHeartbeats]([CollectorId], [ReceivedUtc] DESC);
