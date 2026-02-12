CREATE TABLE [ProjectFolderCreator].[ProjectFolderQueueEntries] (
    [Id]               INT             IDENTITY (1, 1) NOT NULL,
    [StandardId]       INT             NOT NULL,
    [ServerName]       NVARCHAR (50)   NOT NULL,
    [BaseDirectory]    NVARCHAR (255)  NOT NULL,
    [ProjectNumber]    NVARCHAR (50)   NOT NULL,
    [ProjectName]      NVARCHAR (255)  NOT NULL,
    [ParentFolderName] NVARCHAR (255)  NULL,
    [ScriptPath]       NVARCHAR (4000) NULL,
    [IsCompleted]      BIT             DEFAULT (0) NOT NULL,
    [IsErrored]        BIT             DEFAULT (0) NOT NULL,
    [Log]              NVARCHAR (MAX)  NULL,
    [CreatedUTC]       BIGINT          NOT NULL,
    [CreatedBy]        NVARCHAR (50)   NOT NULL,
    [ModifiedUTC]      BIGINT          NOT NULL,
    [ModifiedBy]       NVARCHAR (50)   NOT NULL,
    [IsDeleted]        BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ProjectFolderQueueEntries] PRIMARY KEY CLUSTERED ([Id] ASC)
);
