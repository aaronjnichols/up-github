CREATE TABLE [Observatory].[ObservatoryActivity] (
    [Id]               UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_ObservatoryActivity_Id] DEFAULT NEWSEQUENTIALID(),
    [Username]         NVARCHAR (100)   NOT NULL,
    [ModuleCode]       NVARCHAR (100)   NOT NULL,
    [Route]            NVARCHAR (1000)  NOT NULL,
    [Started]          BIGINT           NOT NULL,
    [LastSeen]         BIGINT           NOT NULL,
    [Ended]            BIGINT           NULL,
    [EndReason]        NVARCHAR (32)    NULL,
    [InteractionCount] INT              NOT NULL CONSTRAINT [DF_ObservatoryActivity_InteractionCount] DEFAULT 0,
    CONSTRAINT [PK_ObservatoryActivity] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [CK_ObservatoryActivity_EndReason] CHECK ([EndReason] IS NULL OR ([EndReason]='Timeout' OR [EndReason]='NavigatedAway'))
);

GO
CREATE NONCLUSTERED INDEX [IX_ObservatoryActivity_User_Module_Active]
    ON [Observatory].[ObservatoryActivity]([Username] ASC, [ModuleCode] ASC, [Ended] ASC, [LastSeen] DESC);

GO
CREATE NONCLUSTERED INDEX [IX_ObservatoryActivity_History]
    ON [Observatory].[ObservatoryActivity]([Ended] ASC, [LastSeen] DESC, [ModuleCode] ASC);
