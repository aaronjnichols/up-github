CREATE TABLE [DataDashboard].[ValueTypes] (
    [Id]          INT            IDENTITY (1, 1) NOT NULL,
    [TypeCode]    NVARCHAR (50)  NOT NULL,
    [TypeName]    NVARCHAR (255) NOT NULL,
    [CreatedUTC]  BIGINT         NOT NULL,
    [CreatedBy]   NVARCHAR (50)  NOT NULL,
    [ModifiedUTC] BIGINT         NOT NULL,
    [ModifiedBy]  NVARCHAR (50)  NOT NULL,
    [IsDeleted]   BIT            DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ValueTypes] PRIMARY KEY CLUSTERED ([Id] ASC)
);
