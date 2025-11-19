CREATE TABLE [PTORequests].[PTORequests] (
    [Id]                  INT           IDENTITY (1, 1) NOT NULL,
    [EmployeeNumber]      NVARCHAR (10) NOT NULL,
    [FirstName]           VARCHAR (50)  NOT NULL,
    [LastName]            VARCHAR (50)  NOT NULL,
    [SupervisorNumber]    NVARCHAR (10) NULL,
    [SupervisorFirstName] VARCHAR (50)  NOT NULL,
    [SupervisorLastName]  VARCHAR (50)  NOT NULL,
    [RequestDate]         SMALLDATETIME NOT NULL,
    [StartDate]           SMALLDATETIME NOT NULL,
    [EndDate]             SMALLDATETIME NOT NULL,
    [TotalHours]          FLOAT         NOT NULL,
    [EmployeeNotes]       VARCHAR (500) NULL,
    [IsApproved]          BIT           NOT NULL,
    [ApprovedBy]          VARCHAR (100) NULL,
    [ApprovedDate]        SMALLDATETIME NULL,
    [ApprovedNotes]       VARCHAR (500) NULL,
    [IsDeleted]           BIT           NOT NULL,
    [DeletedBy]           VARCHAR (100) NULL,
    [DeletedDate]         SMALLDATETIME NULL,
    [DeletedNotes]        VARCHAR (500) NULL CONSTRAINT [PK_PTORequests] PRIMARY KEY CLUSTERED ([Id] ASC) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY];


GO
ALTER TABLE [PTORequests].[PTORequests]
    ADD CONSTRAINT [DF_PTORequests_IsApproved] DEFAULT ((0)) FOR [IsApproved];


GO
ALTER TABLE [PTORequests].[PTORequests]
    ADD CONSTRAINT [DF_PTORequests_IsDeleted] DEFAULT ((0)) FOR [IsDeleted];
