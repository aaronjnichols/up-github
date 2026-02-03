CREATE TABLE [dbo].[EntraUsers] (
    [Id]                INT            IDENTITY (1, 1) NOT NULL,
    [EntraId]           NVARCHAR (100) NOT NULL,
    [Email]             NVARCHAR (256) NOT NULL,
    [DisplayName]       NVARCHAR (200) NOT NULL,
    [UserPrincipalName] NVARCHAR (256) NULL,
    [JobTitle]          NVARCHAR (100) NULL,
    [Department]        NVARCHAR (100) NULL,
    [OfficeLocation]    NVARCHAR (100) NULL,
    [PhotoBlobUri]      NVARCHAR (500) NULL,
    [LastSyncedUTC]     BIGINT         NOT NULL,
    [CreatedUTC]        BIGINT         NOT NULL,
    [CreatedBy]         NVARCHAR (50)  DEFAULT ('') NOT NULL,
    [ModifiedUTC]       BIGINT         NOT NULL,
    [ModifiedBy]        NVARCHAR (50)  NOT NULL,
    [IsDeleted]         BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [PK_EntraUsers] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_EntraUsers_EntraId] UNIQUE ([EntraId])
);


GO
CREATE INDEX [IX_EntraUsers_Email]
    ON [dbo].[EntraUsers]([Email]);


GO
CREATE INDEX [IX_EntraUsers_EntraId]
    ON [dbo].[EntraUsers]([EntraId]);


GO
CREATE INDEX [IX_EntraUsers_UserPrincipalName]
    ON [dbo].[EntraUsers]([UserPrincipalName]);
