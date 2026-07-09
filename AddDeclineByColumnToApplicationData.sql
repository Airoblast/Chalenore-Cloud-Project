-- Add DeclineBy column to ApplicationData table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'DeclineBy')
BEGIN
    ALTER TABLE [dbo].[ApplicationData] 
    ADD [DeclineBy] VARCHAR(50) NULL;
END
GO
