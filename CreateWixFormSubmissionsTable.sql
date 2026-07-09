-- Create WixFormSubmissions Table
-- This table stores raw JSON webhook payloads received from Wix Form submissions

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[WixFormSubmissions]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[WixFormSubmissions] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [SubmissionId] NVARCHAR(100) NULL,
        [FormId] NVARCHAR(100) NULL,
        [FormName] NVARCHAR(255) NULL,
        [Payload] NVARCHAR(MAX) NOT NULL,
        [ReceivedAt] DATETIME NOT NULL CONSTRAINT [DF_WixFormSubmissions_ReceivedAt] DEFAULT GETDATE(),
        [Processed] BIT NOT NULL CONSTRAINT [DF_WixFormSubmissions_Processed] DEFAULT 0,
        CONSTRAINT [PK_WixFormSubmissions] PRIMARY KEY CLUSTERED ([Id] ASC)
    );

    -- Indexes for efficient querying and reporting
    CREATE NONCLUSTERED INDEX [IX_WixFormSubmissions_SubmissionId] ON [dbo].[WixFormSubmissions] ([SubmissionId] ASC);
    CREATE NONCLUSTERED INDEX [IX_WixFormSubmissions_ReceivedAt] ON [dbo].[WixFormSubmissions] ([ReceivedAt] DESC);
END
GO
