CREATE TABLE [DueDiligence].[ServiceOutputOptions]
(
  [Id] INT IDENTITY (1, 1) NOT NULL,
  [Code] NVARCHAR (50) NOT NULL,
  [TypeCode] NVARCHAR (50) NOT NULL,
  [Name] NVARCHAR (255) NOT NULL,
  [DefaultValue] NVARCHAR (255) NOT NULL,
  [IsActive] BIT DEFAULT (1) NOT NULL,
  [ServiceId] INT NOT NULL,
  [CreatedUTC] BIGINT NOT NULL,
  [CreatedBy] NVARCHAR (50) NOT NULL,
  [ModifiedUTC] BIGINT NOT NULL,
  [ModifiedBy] NVARCHAR (50) NOT NULL,
  [IsDeleted] BIT DEFAULT (0) NOT NULL,
  CONSTRAINT [PK_ServiceOutputOptions] PRIMARY KEY CLUSTERED ([Id] ASC),
  CONSTRAINT [UQ_ServiceOutputOptions_ServiceId_Code] UNIQUE NONCLUSTERED ([ServiceId] ASC, [Code] ASC),
  CONSTRAINT [FK_ServiceOutputOptions_Services] FOREIGN KEY ([ServiceId]) REFERENCES [DueDiligence].[Services] ([Id])
);
