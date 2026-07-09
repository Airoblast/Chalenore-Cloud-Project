-- Add ApplicationSource column to ApplicationData table
-- Default will be 'D' for Dealer applications, and 'W' will represent Wix web submissions.

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'ApplicationSource')
BEGIN
    ALTER TABLE [dbo].[ApplicationData] 
    ADD [ApplicationSource] CHAR(1) NOT NULL CONSTRAINT [DF_ApplicationData_ApplicationSource] DEFAULT 'D';
END
GO
