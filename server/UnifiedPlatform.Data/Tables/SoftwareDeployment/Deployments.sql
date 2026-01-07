CREATE TABLE [SoftwareDeployment].[Deployments] (
    [Id]                INT              IDENTITY (1, 1) NOT NULL,
    [PackageId]         NVARCHAR (256)   NOT NULL,
    [PackageName]       NVARCHAR (512)   NOT NULL,
    [PackageVersion]    NVARCHAR (128)   NOT NULL,
    [ComputerId]        NVARCHAR (256)   NOT NULL,
    [ComputerName]      NVARCHAR (256)   NOT NULL,
    [DeploymentStatus]  NVARCHAR (50)    NOT NULL,
    [ScheduledDate]     BIGINT           NULL,
    [DeploymentDateUTC] BIGINT           NULL,
    [CompletedDateUTC]  BIGINT           NULL,
    [ErrorMessage]      NVARCHAR (4000)  NULL,
    [PDQDeploymentId]   NVARCHAR (256)   NULL,
    [CreatedUTC]        BIGINT           NOT NULL,
    [CreatedBy]         NVARCHAR (50)    NOT NULL,
    [ModifiedUTC]       BIGINT           NOT NULL,
    [ModifiedBy]        NVARCHAR (50)    NOT NULL,
    [IsDeleted]         BIT              DEFAULT (0) NOT NULL,
    CONSTRAINT [PK_Deployments] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'PDQ Package ID',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'PackageId'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Human-readable package name',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'PackageName'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Package version from PDQ',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'PackageVersion'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Reference to computer in system',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'ComputerId'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Computer name for display',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'ComputerName'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Pending, Scheduled, Deployed, Failed, etc.',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'DeploymentStatus'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'NULL for immediate, datetime for scheduled',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'ScheduledDate'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'When deployment was sent to PDQ',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'DeploymentDateUTC'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'When deployment completed',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'CompletedDateUTC'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Error details if failed',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'ErrorMessage'
WITH RESULT SETS NONE;
GO

EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'PDQ''s deployment ID for tracking',
    @level0type = N'Schema', @level0name = N'SoftwareDeployment',
    @level1type = N'Table',  @level1name = N'Deployments',
    @level2type = N'Column', @level2name = N'PDQDeploymentId'
WITH RESULT SETS NONE;
GO
