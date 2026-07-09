-- Add RepCode column to PWords table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[PWords]') AND name = N'RepCode')
BEGIN
    ALTER TABLE [dbo].[PWords] ADD [RepCode] NVARCHAR(50) NULL;
END
GO

-- Create RepTargets table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RepTargets]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[RepTargets] (
        [TargetID] INT IDENTITY(1,1) PRIMARY KEY,
        [RepCode] NVARCHAR(50) NOT NULL,
        [Year] INT NOT NULL,
        [Month] INT NOT NULL,
        [Value] DECIMAL(18, 2) NOT NULL,
        [CreatedAt] DATETIME DEFAULT GETDATE(),
        CONSTRAINT [UQ_RepTargets_RepCode_Year] UNIQUE ([RepCode], [Year])
    );
END
GO
