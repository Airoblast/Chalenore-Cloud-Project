IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Reports]') AND name = N'Parameters')
BEGIN
    ALTER TABLE [dbo].[Reports] ADD [Parameters] NVARCHAR(MAX) NULL;
END
GO
