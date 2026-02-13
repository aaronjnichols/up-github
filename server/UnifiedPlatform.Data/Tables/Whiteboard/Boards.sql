CREATE TABLE [Whiteboard].[Boards]
(
    [Id] INT IDENTITY (1, 1) NOT NULL PRIMARY KEY,
    [Name] NVARCHAR (200) NOT NULL,
    [ElementsJson] NVARCHAR (MAX) NOT NULL,
    [ViewportJson] NVARCHAR (MAX) NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [CreatedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [IsDeleted] BIT DEFAULT (0) NOT NULL,
    [RowVersion] ROWVERSION NOT NULL
);


GO
CREATE INDEX IX_Boards_CreatedBy
    ON [Whiteboard].[Boards]([CreatedBy]) WHERE [IsDeleted] = 0;


GO
CREATE INDEX IX_Boards_IsDeleted
    ON [Whiteboard].[Boards]([IsDeleted]);
