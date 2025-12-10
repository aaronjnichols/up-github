CREATE TABLE [ProjectFolderCreator].[ServerStandards] (
    [ServerId]    INT           NOT NULL,
    [StandardId]  INT           NOT NULL,
    CONSTRAINT [PK_ServerStandards] PRIMARY KEY CLUSTERED ([ServerId] ASC, [StandardId] ASC),
    CONSTRAINT [FK_ServerStandards_Servers] FOREIGN KEY ([ServerId]) REFERENCES [ProjectFolderCreator].[Servers] ([Id]),
    CONSTRAINT [FK_ServerStandards_Standards] FOREIGN KEY ([StandardId]) REFERENCES [ProjectFolderCreator].[Standards] ([Id])
);
