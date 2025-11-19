CREATE TABLE [ProjectLocator].[ServerFolders] (
    [Id]                  INT             IDENTITY (1, 1) NOT NULL,
    [ServerId]            INT             NOT NULL,
    [IndexServerId]       INT             NOT NULL,
    [AbsolutePath]        NVARCHAR (4000) NOT NULL,
    [PathAlias]           NVARCHAR (4000) NULL,
    [IndexName]           NVARCHAR (50)   NULL,
    [MinutesBetweenScans] INT             NOT NULL,
    [LastScanStartedUTC]  BIGINT          NULL,
    [LastScanFinishedUTC] BIGINT          NULL,
    [IsEnabled]           BIT             DEFAULT (0) NOT NULL,
    [CreatedUTC]          BIGINT          NOT NULL,
    [ModifiedUTC]         BIGINT          NOT NULL,
    [ModifiedBy]          NVARCHAR (50)   NOT NULL,
    [IsDeleted]           BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ServerFolders] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_ServerFolders_Servers] FOREIGN KEY ([ServerId]) REFERENCES [ProjectLocator].[Servers] ([Id]),
    CONSTRAINT [FK_ServerFolders_IndexServers] FOREIGN KEY ([IndexServerId]) REFERENCES [ProjectLocator].[IndexServers] ([Id])
);
