IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[GeminiErrorLogs]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[GeminiErrorLogs](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[ApplicationID] [nvarchar](50) NULL,
	[ErrorCode] [nvarchar](max) NULL,
	[DateCreated] [datetime] NOT NULL DEFAULT (getdate()),
 CONSTRAINT [PK_GeminiErrorLogs] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)
)
END
