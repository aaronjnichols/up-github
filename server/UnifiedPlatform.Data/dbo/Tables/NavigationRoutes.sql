CREATE TABLE [dbo].[NavigationRoutes]
(
	[Id] INT NOT NULL PRIMARY KEY IDENTITY, 
    [Name] NVARCHAR(200) NOT NULL, 
    [RouteCode] NVARCHAR(100) NOT NULL UNIQUE, 
    [IconCode] NVARCHAR(50) NULL, 
    [ExternalURI] NVARCHAR(200) NULL,
    [SecurityGroup] NVARCHAR(100) NOT NULL ,
    [OpenInNewTab] BIT NOT NULL DEFAULT 0,
    [IsEnabled] BIT NOT NULL DEFAULT 0
)
