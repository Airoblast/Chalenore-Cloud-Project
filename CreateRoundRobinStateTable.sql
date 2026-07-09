-- Create RoundRobinState Table to persist lead distribution state
-- This table is used to track the last assigned dealer code for round-robin web applications.

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RoundRobinState]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[RoundRobinState] (
        [Key] NVARCHAR(100) NOT NULL,
        [LastValue] NVARCHAR(100) NOT NULL,
        [UpdatedAt] DATETIME NOT NULL CONSTRAINT [DF_RoundRobinState_UpdatedAt] DEFAULT GETDATE(),
        CONSTRAINT [PK_RoundRobinState] PRIMARY KEY CLUSTERED ([Key] ASC)
    );
END
GO
