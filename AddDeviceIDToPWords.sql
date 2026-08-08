IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[PWords]') AND name = N'DeviceID')
BEGIN
    ALTER TABLE [dbo].[PWords] ADD [DeviceID] NVARCHAR(50) NULL;
    PRINT 'dbo.PWords: Added DeviceID column.';
END
GO
