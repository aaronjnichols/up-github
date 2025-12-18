CREATE TABLE [dbo].[Roles] (
    [Id]          INT            IDENTITY NOT NULL PRIMARY KEY,
    [Name]        NVARCHAR (100) NOT NULL CONSTRAINT [UQ_Roles_Name] UNIQUE,
    [CreatedUTC]  BIGINT         NOT NULL,
    [CreatedBy]   NVARCHAR (50)  DEFAULT ('') NOT NULL,
    [ModifiedUTC] BIGINT         NOT NULL,
    [ModifiedBy]  NVARCHAR (50)  NOT NULL,
    [IsDeleted]   BIT            DEFAULT (0) NOT NULL
);
