CREATE TABLE [DueDiligence].[Services] (
    [Id]          INT             IDENTITY (1, 1) NOT NULL,
    [Code]        NVARCHAR (50)   NOT NULL,
    [Name]        NVARCHAR (255)  NOT NULL,
    [Description] NVARCHAR (4000) NOT NULL,
    [IsActive]    BIT             DEFAULT (1) NOT NULL,
    [CreatedUTC]  BIGINT          NOT NULL,
    [CreatedBy]   NVARCHAR (50)   NOT NULL,
    [ModifiedUTC] BIGINT          NOT NULL,
    [ModifiedBy]  NVARCHAR (50)   NOT NULL,
    [IsDeleted]   BIT             DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Services] PRIMARY KEY CLUSTERED ([Id] ASC)
);
