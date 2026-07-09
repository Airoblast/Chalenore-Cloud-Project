-- Create DealerFormSubmissions Table
-- This table stores parsed Wix Dealer Form submissions
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DealerFormSubmissions]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[DealerFormSubmissions] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [SubmissionId] NVARCHAR(100) NULL,
        [FormId] NVARCHAR(100) NULL,
        [FormName] NVARCHAR(255) NULL,
        [FullName] NVARCHAR(255) NULL,
        [CompanyName] NVARCHAR(255) NULL,
        [Phone] NVARCHAR(100) NULL,
        [Email] NVARCHAR(255) NULL,
        [Interest] NVARCHAR(255) NULL,
        [Message] NVARCHAR(MAX) NULL,
        [SubmissionTime] DATETIME NULL,
        [Payload] NVARCHAR(MAX) NULL,
        [Comments] NVARCHAR(MAX) NULL,
        [CreatedAt] DATETIME NOT NULL CONSTRAINT [DF_DealerFormSubmissions_CreatedAt] DEFAULT GETDATE(),
        [UpdatedAt] DATETIME NULL,
        CONSTRAINT [PK_DealerFormSubmissions] PRIMARY KEY CLUSTERED ([Id] ASC)
    );

    -- Indexes for efficient querying
    CREATE NONCLUSTERED INDEX [IX_DealerFormSubmissions_SubmissionId] ON [dbo].[DealerFormSubmissions] ([SubmissionId] ASC);
    CREATE NONCLUSTERED INDEX [IX_DealerFormSubmissions_CreatedAt] ON [dbo].[DealerFormSubmissions] ([CreatedAt] DESC);
END
