CREATE TABLE [DataDashboard].[Categories] (
    [Id]              INT            IDENTITY (1, 1) NOT NULL,
    [ApplicationCode] NVARCHAR (100) NOT NULL,
    [Name]            NVARCHAR (255) NOT NULL,
    [CreatedUTC]      BIGINT         NOT NULL,
    [CreatedBy]       NVARCHAR (50)  NOT NULL,
    [ModifiedUTC]     BIGINT         NOT NULL,
    [ModifiedBy]      NVARCHAR (50)  NOT NULL,
    [IsDeleted]       BIT            DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY CLUSTERED ([Id] ASC)
);
