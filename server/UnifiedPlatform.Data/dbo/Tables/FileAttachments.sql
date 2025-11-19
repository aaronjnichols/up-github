CREATE TABLE [dbo].[FileAttachments](
	[Id] [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [UniqueId] UNIQUEIDENTIFIER NOT NULL,
	[FileName] [nvarchar](255) NOT NULL,
	[ContentType] [nvarchar](150) NOT NULL,
	[AzureUri] [nvarchar](4000) NOT NULL, 
) ON [PRIMARY]
