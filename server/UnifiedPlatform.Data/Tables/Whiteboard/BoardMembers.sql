CREATE TABLE [Whiteboard].[BoardMembers] (
    [Id]          INT            IDENTITY (1, 1) PRIMARY KEY,
    [BoardId]     INT            NOT NULL,
    [EntraUserId] INT            NOT NULL,
    [Role]        NVARCHAR (50)  NOT NULL,
    [CreatedUtc]  BIGINT         NOT NULL,
    [CreatedBy]   NVARCHAR (255) NOT NULL,
    [ModifiedUtc] BIGINT         NOT NULL,
    [ModifiedBy]  NVARCHAR (255) NOT NULL,
    [IsDeleted]   BIT            DEFAULT 0 NOT NULL,
    CONSTRAINT [FK_BoardMembers_Boards] FOREIGN KEY ([BoardId]) REFERENCES [Whiteboard].[Boards] ([Id]),
    CONSTRAINT [FK_BoardMembers_EntraUsers] FOREIGN KEY ([EntraUserId]) REFERENCES [dbo].[EntraUsers] ([Id])
);


GO
CREATE INDEX [IX_BoardMembers_BoardId_EntraUserId_Active]
    ON [Whiteboard].[BoardMembers]([BoardId], [EntraUserId])
    INCLUDE ([Role])
    WHERE [IsDeleted] = 0;


GO
CREATE INDEX [IX_BoardMembers_EntraUserId_BoardId_Active]
    ON [Whiteboard].[BoardMembers]([EntraUserId], [BoardId])
    INCLUDE ([Role])
    WHERE [IsDeleted] = 0;
