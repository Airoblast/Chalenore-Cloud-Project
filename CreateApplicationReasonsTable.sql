-- Create ApplicationReasons table and seed cancel/decline reasons

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationReasons]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[ApplicationReasons] (
        [ReasonID] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ReasonType] CHAR(1) NOT NULL, -- 'C' for Cancel, 'D' for Decline
        [ReasonText] NVARCHAR(255) NOT NULL,
        [RequiresComments] BIT NOT NULL DEFAULT 0,
        [DisplayOrder] INT NOT NULL DEFAULT 0,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [CreatedDate] DATETIME NOT NULL DEFAULT GETDATE()
    );
END
GO

-- Seed Cancel Reasons ('C')
IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'C' AND [ReasonText] = 'Apply Later')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('C', 'Apply Later', 0, 1, 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'C' AND [ReasonText] = 'Used Other Finance')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('C', 'Used Other Finance', 0, 2, 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'C' AND [ReasonText] = 'Offer Too Low')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('C', 'Offer Too Low', 0, 3, 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'C' AND [ReasonText] = 'Terms Not Suitable')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('C', 'Terms Not Suitable', 0, 4, 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'C' AND [ReasonText] = 'Missing Documents')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('C', 'Missing Documents', 0, 5, 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'C' AND [ReasonText] = 'Can''t Contact Customer')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('C', 'Can''t Contact Customer', 0, 6, 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'C' AND [ReasonText] = 'Plans Changed')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('C', 'Plans Changed', 0, 7, 1);

IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'C' AND [ReasonText] = 'Other (Comments Required)')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('C', 'Other (Comments Required)', 1, 99, 1);

-- Seed Decline Reasons ('D')
IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationReasons] WHERE [ReasonType] = 'D' AND [ReasonText] = 'Other (Comments Required)')
    INSERT INTO [dbo].[ApplicationReasons] ([ReasonType], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES ('D', 'Other (Comments Required)', 1, 99, 1);
GO
