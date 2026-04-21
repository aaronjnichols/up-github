CREATE TABLE [TaskTracker].[TaskCustomFieldValues] (
    [Id]                      INT             IDENTITY (1, 1) NOT NULL,
    [TaskId]                  INT             NOT NULL,
    [CustomFieldDefinitionId] INT             NOT NULL,
    [TextValue]               NVARCHAR (MAX)  NULL,
    [NumberValue]             DECIMAL (18, 4) NULL,
    [DateValue]               DATE            NULL,
    [BooleanValue]            BIT             NULL,
    [EntraUserId]             INT             NULL,
    [OptionId]                INT             NULL,
    [CreatedUtc]              BIGINT          NOT NULL,
    [CreatedBy]               NVARCHAR (100)  NOT NULL,
    [ModifiedUtc]             BIGINT          NOT NULL,
    [ModifiedBy]              NVARCHAR (100)  NOT NULL,
    CONSTRAINT [PK_TaskCustomFieldValues] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_TaskCustomFieldValues_Tasks] FOREIGN KEY ([TaskId]) REFERENCES [TaskTracker].[Tasks] ([Id]),
    CONSTRAINT [FK_TaskCustomFieldValues_CustomFieldDefinitions] FOREIGN KEY ([CustomFieldDefinitionId]) REFERENCES [TaskTracker].[CustomFieldDefinitions] ([Id]),
    CONSTRAINT [FK_TaskCustomFieldValues_EntraUsers] FOREIGN KEY ([EntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id]),
    CONSTRAINT [FK_TaskCustomFieldValues_CustomFieldOptions] FOREIGN KEY ([OptionId]) REFERENCES [TaskTracker].[CustomFieldOptions] ([Id]),
    CONSTRAINT [UQ_TaskCustomFieldValues_TaskField] UNIQUE ([TaskId], [CustomFieldDefinitionId])
);


GO
CREATE INDEX [IX_TaskCustomFieldValues_TaskId]
    ON [TaskTracker].[TaskCustomFieldValues]([TaskId]);


GO
CREATE INDEX [IX_TaskCustomFieldValues_CustomFieldDefinitionId]
    ON [TaskTracker].[TaskCustomFieldValues]([CustomFieldDefinitionId]);


GO
CREATE INDEX [IX_TaskCustomFieldValues_EntraUserId]
    ON [TaskTracker].[TaskCustomFieldValues]([EntraUserId]);
