CREATE TABLE [DueDiligence].[ServiceOptions]
(
    [Id] INT IDENTITY (1, 1) NOT NULL,
    [Code] NVARCHAR (50) NOT NULL,
    [TypeCode] NVARCHAR (50) NOT NULL,
    [Name] NVARCHAR (255) NOT NULL,
    [DefaultValue] NVARCHAR (255) NOT NULL,
    [Metadata] NVARCHAR(MAX) NULL,
    [IsActive] BIT DEFAULT (1) NOT NULL,
    [ServiceId] INT NOT NULL,
    [CreatedUTC] BIGINT NOT NULL,
    [CreatedBy] NVARCHAR (50) NOT NULL,
    [ModifiedUTC] BIGINT NOT NULL,
    [ModifiedBy] NVARCHAR (50) NOT NULL,
    [IsDeleted] BIT DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_ServiceOptions] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_ServiceOptions_ServiceId_Code] UNIQUE NONCLUSTERED ([ServiceId] ASC, [Code] ASC),
    CONSTRAINT [FK_ServiceOptions_Services] FOREIGN KEY ([ServiceId]) REFERENCES [DueDiligence].[Services] ([Id])
);
