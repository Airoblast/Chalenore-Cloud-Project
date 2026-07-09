-- =============================================================================
-- AlterSeqNumbersTable_AddAuthNo.sql
-- Adds the AuthNo sequence column to SEQNUMBERS table if it does not exist,
-- and initializes it to 56610.
-- =============================================================================

IF COL_LENGTH('dbo.SEQNUMBERS', 'AuthNo') IS NULL
BEGIN
    ALTER TABLE [dbo].[SEQNUMBERS] ADD [AuthNo] [numeric](18, 0) NULL;
END

-- Initialize the sequence starting value if newly added
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SEQNUMBERS' AND COLUMN_NAME = 'AuthNo')
BEGIN
    UPDATE [dbo].[SEQNUMBERS] SET [AuthNo] = 56610 WHERE [AuthNo] IS NULL OR [AuthNo] = 0;
END
