IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[LoanAgreementAudit]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[LoanAgreementAudit](
	[AuditID] [int] IDENTITY(1,1) NOT NULL,
	[ApplicationID] [int] NOT NULL,
	[Amount] [decimal](18, 2) NULL,
	[Term] [int] NULL,
	[Installment] [decimal](18, 2) NULL,
	[UpdateType] [varchar](50) NOT NULL,
	[UpdateDateTime] [datetime] NOT NULL,
	[UserID] [varchar](150) NULL,
	[ClientGuid] [uniqueidentifier] NULL,
 CONSTRAINT [PK_LoanAgreementAudit] PRIMARY KEY CLUSTERED 
(
	[AuditID] ASC
)
) ON [PRIMARY]
END
GO

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DF_LoanAgreementAudit_UpdateDateTime]') AND type = 'D')
BEGIN
ALTER TABLE [dbo].[LoanAgreementAudit] ADD  CONSTRAINT [DF_LoanAgreementAudit_UpdateDateTime]  DEFAULT (getdate()) FOR [UpdateDateTime]
END
GO
