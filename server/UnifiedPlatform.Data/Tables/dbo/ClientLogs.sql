CREATE TABLE [dbo].[ClientLogs] (
    [Id]         INT            IDENTITY (1, 1) NOT NULL,
    [LogLevel]   NVARCHAR (50)  NOT NULL,
    [LogMessage] NVARCHAR (MAX) NOT NULL,
    [Data]       NVARCHAR (MAX) NULL,
    [UserName]   NVARCHAR (50)  NULL,
    [Source]     NVARCHAR (MAX) NULL,
    [Timestamp]  DATETIME       DEFAULT (getdate()) NOT NULL,
    CONSTRAINT [PK_ClientLogs] PRIMARY KEY CLUSTERED ([Id] ASC) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY];


GO
CREATE NONCLUSTERED INDEX [IX_ClientLogs_LogLevel]
    ON [dbo].[ClientLogs]([LogLevel] ASC);


GO
CREATE NONCLUSTERED INDEX [IX_ClientLogs_UserName]
    ON [dbo].[ClientLogs]([UserName] ASC);
