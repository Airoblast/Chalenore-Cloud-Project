IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[PWords]') AND name = N'CrCtrlr')
BEGIN
    ALTER TABLE [dbo].[PWords] ADD [CrCtrlr] NVARCHAR(50) NULL;
    PRINT 'dbo.PWords: Added CrCtrlr column.';
END
ELSE
BEGIN
    PRINT 'dbo.PWords: CrCtrlr column already exists.';
END
GO
