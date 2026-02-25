CREATE TABLE [DataDashboard].[TableColumns]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [TableId] INT NOT NULL,
    [PropertyName] NVARCHAR (255) NOT NULL,
    [HeaderName] NVARCHAR (255) NOT NULL,
    [ValueFormatter] NVARCHAR (50) NULL,
    [DisplayOrder] INT DEFAULT (0) NOT NULL,
    [Width] INT NULL,
    [CreatedUtc] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUtc] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    CONSTRAINT [PK_TableColumns] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_TableColumns_Tables] FOREIGN KEY ([TableId]) REFERENCES [DataDashboard].[Tables] ([Id]) ON DELETE CASCADE
);
GO
CREATE NONCLUSTERED INDEX [IX_TableColumns_TableId_DisplayOrder]
    ON [DataDashboard].[TableColumns]([TableId] ASC, [DisplayOrder] ASC);
