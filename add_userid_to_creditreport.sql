IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[CreditReport]') AND name = 'UserID')
BEGIN
    ALTER TABLE [dbo].[CreditReport] ADD [UserID] NVARCHAR(100) DEFAULT 'System';
END
GO

-- Update existing records to 'System'
UPDATE [dbo].[CreditReport] SET [UserID] = 'System' WHERE [UserID] IS NULL;
GO
