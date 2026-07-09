IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'Site_Company')
BEGIN
    ALTER TABLE [dbo].[ApplicationData] ADD Site_Company VARCHAR(255);
END
GO
