-- SQL Script to add SkipRepeatCust column to Rules table
IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[Rules]') 
      AND name = 'SkipRepeatCust'
)
BEGIN
    ALTER TABLE [dbo].[Rules] ADD [SkipRepeatCust] BIT NOT NULL DEFAULT 0;
END
GO
