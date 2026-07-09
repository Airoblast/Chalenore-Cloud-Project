-- Idempotent script to add ResetCounter column to ApplicationFiles table
IF NOT EXISTS (
    SELECT 1 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationFiles]') 
      AND name = N'ResetCounter'
)
BEGIN
    ALTER TABLE [dbo].[ApplicationFiles]
    ADD [ResetCounter] INT NOT NULL CONSTRAINT DF_ApplicationFiles_ResetCounter DEFAULT 0;
END
GO
