-- Create RepComments table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RepComments]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[RepComments] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [RepUserId] VARCHAR(50) NOT NULL,          -- Logged-in Rep's ID (corresponds to PWords.ID)
        [AccountUserId] VARCHAR(50) NOT NULL,      -- Dealer or Consultant's ID (corresponds to PWords.ID)
        [CommentText] NVARCHAR(MAX) NOT NULL,
        [CreatedDate] DATETIME DEFAULT GETDATE(),
        [MonthEndValue] VARCHAR(10) NULL,           -- Format MM-yyyy e.g. "05-2026", or NULL if active/current
        CONSTRAINT [FK_RepComments_RepUser] FOREIGN KEY ([RepUserId]) REFERENCES [dbo].[PWords] ([ID]),
        CONSTRAINT [FK_RepComments_AccountUser] FOREIGN KEY ([AccountUserId]) REFERENCES [dbo].[PWords] ([ID])
    );

    CREATE NONCLUSTERED INDEX [IX_RepComments_AccountUserId_MonthEndValue] ON [dbo].[RepComments] ([AccountUserId], [MonthEndValue]);
END
GO

-- Month End Process Script for comments:
-- This script updates all active comments (where MonthEndValue is NULL) to the current month's MM-yyyy string.
-- Note: Replace @MonthEndValue with the target month-end identifier (e.g. '05-2026')
-- UPDATE [dbo].[RepComments]
-- SET [MonthEndValue] = @MonthEndValue
-- WHERE [MonthEndValue] IS NULL;
