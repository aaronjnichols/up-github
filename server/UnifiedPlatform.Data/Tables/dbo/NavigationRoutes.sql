CREATE TABLE [dbo].[NavigationRoutes] (
    [Id]             INT             IDENTITY NOT NULL PRIMARY KEY,
    [Name]           NVARCHAR (200)  NOT NULL,
    [Description]    NVARCHAR (500)  NULL,
    [RouteCode]      NVARCHAR (100)  NOT NULL UNIQUE,
    [IconCode]       NVARCHAR (50)   NULL,
    [ExternalURI]    NVARCHAR (200)  NULL,
    [SecurityGroups] NVARCHAR (500)  NOT NULL,
    [EntraGroupIds]  NVARCHAR (1000) NULL,
    [ModuleCode]     NVARCHAR (100)  NULL,
    [OpenInNewTab]   BIT             DEFAULT 0 NOT NULL,
    [IsEnabled]      BIT             DEFAULT 0 NOT NULL,
    [IsBeta]         BIT             DEFAULT 0 NOT NULL
);
