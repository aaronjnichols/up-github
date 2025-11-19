CREATE TABLE [dbo].[FileAttachments] (
    [Id]          INT              IDENTITY (1, 1) NOT NULL PRIMARY KEY,
    [UniqueId]    UNIQUEIDENTIFIER NOT NULL,
    [FileName]    NVARCHAR (255)   NOT NULL,
    [ContentType] NVARCHAR (150)   NOT NULL,
    [AzureUri]    NVARCHAR (4000)  NOT NULL
) ON [PRIMARY];
