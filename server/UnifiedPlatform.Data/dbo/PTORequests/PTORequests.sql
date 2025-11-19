CREATE TABLE [dbo].[PTORequests](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[EmployeeNumber] [nvarchar](10) NOT NULL,
	[FirstName] [varchar](50) NOT NULL,
	[LastName] [varchar](50) NOT NULL,
	[SupervisorNumber] [nvarchar](10) NULL,
	[SupervisorFirstName] [varchar](50) NOT NULL,
	[SupervisorLastName] [varchar](50) NOT NULL,
	[RequestDate] [smalldatetime] NOT NULL,
	[StartDate] [smalldatetime] NOT NULL,
	[EndDate] [smalldatetime] NOT NULL,
	[TotalHours] [float] NOT NULL,
	[EmployeeNotes] [varchar](500) NULL,
	[IsApproved] [bit] NOT NULL,
	[ApprovedBy] [varchar](100) NULL,
	[ApprovedDate] [smalldatetime] NULL,
	[ApprovedNotes] [varchar](500) NULL,
	[IsDeleted] [bit] NOT NULL,
    [DeletedBy] [varchar](100) NULL,
	[DeletedDate] [smalldatetime] NULL,
	[DeletedNotes] [varchar](500) NULL
 CONSTRAINT [PK_PTORequests] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [dbo].[PTORequests] ADD  CONSTRAINT [DF_PTORequests_IsApproved]  DEFAULT ((0)) FOR [IsApproved]
GO

ALTER TABLE [dbo].[PTORequests] ADD  CONSTRAINT [DF_PTORequests_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
GO
