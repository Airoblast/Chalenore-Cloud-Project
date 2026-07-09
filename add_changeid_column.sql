-- MSSQL Script to add ChangeID column to CreditCalculationLog table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[CreditCalculationLog]') AND name = N'ChangeID')
BEGIN
    ALTER TABLE [dbo].[CreditCalculationLog] ADD [ChangeID] INT NULL;
END
GO
