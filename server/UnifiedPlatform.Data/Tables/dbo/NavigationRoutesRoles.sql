CREATE TABLE [dbo].[NavigationRoutesRoles] (
    [NavigationRouteId] INT NOT NULL,
    [RoleId]            INT NOT NULL,
    CONSTRAINT [PK_NavigationRoutesRoles] PRIMARY KEY CLUSTERED ([NavigationRouteId] ASC, [RoleId] ASC)
);


GO
ALTER TABLE [dbo].[NavigationRoutesRoles]
    ADD CONSTRAINT [FK_NavigationRoutesRoles_NavigationRoutes] FOREIGN KEY ([NavigationRouteId]) REFERENCES [dbo].[NavigationRoutes] ([Id]);


GO
ALTER TABLE [dbo].[NavigationRoutesRoles]
    ADD CONSTRAINT [FK_NavigationRoutesRoles_Roles] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Roles] ([Id]);
