-- Add isStaffLoan column to ApplicationData table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'isStaffLoan')
BEGIN
    ALTER TABLE [dbo].[ApplicationData] 
    ADD [isStaffLoan] BIT NOT NULL CONSTRAINT [DF_ApplicationData_isStaffLoan] DEFAULT 0;
END
GO
