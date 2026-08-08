-- Migration Script: Add DualMandate column
IF NOT EXISTS (
    SELECT 1 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') 
      AND name = N'DualMandate'
)
BEGIN
    ALTER TABLE [dbo].[ApplicationData] ADD [DualMandate] BIT NULL;
END
