CREATE TABLE [ProjectFolderCreator].[Servers] (
    [Id]                     INT             IDENTITY (1, 1) NOT NULL,
    [Name]                   NVARCHAR (50)   NOT NULL,
    [Alias]                  NVARCHAR (50)   NULL,
    [BaseDirectory]          NVARCHAR (4000) NOT NULL,
    [OfficeId]               INT             NOT NULL,
    [IsParentFolderRequired] BIT             DEFAULT (0) NOT NULL,
    [ScriptPath]             NVARCHAR (4000) NULL,
    [CreatedUTC]             BIGINT          NOT NULL,
    [CreatedBy]              NVARCHAR (50)   NOT NULL,
    [ModifiedUTC]            BIGINT          NOT NULL,
    [ModifiedBy]             NVARCHAR (50)   NOT NULL,
    [IsDeleted]              BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Servers] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Servers_Offices] FOREIGN KEY ([OfficeId]) REFERENCES [ProjectFolderCreator].[Offices] ([Id])
);
