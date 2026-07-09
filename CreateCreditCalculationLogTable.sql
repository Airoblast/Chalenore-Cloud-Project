IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CreditCalculationLog]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[CreditCalculationLog](
	[LogID] [int] IDENTITY(1,1) NOT NULL,
	[ApplicationID] [varchar](50) NOT NULL,
	[CalculationDateTime] [datetime] NOT NULL,
	
	-- Request Parameters
	[NetIncome] [decimal](18, 2) NOT NULL,
	[LivingExpenses] [decimal](18, 2) NOT NULL,
	[ExistingDebtInstalments] [decimal](18, 2) NOT NULL,
	[Rent] [decimal](18, 2) NOT NULL,
	[CreditScore] [int] NOT NULL,
	[Term] [int] NOT NULL,
	[RequestType] [varchar](50) NULL,
	[EmploymentType] [varchar](50) NULL,
	
	-- Response Outcome
	[IsQualified] [bit] NOT NULL,
	[QualificationMessage] [varchar](500) NULL,
	[CalculatedFreeCash] [decimal](18, 2) NOT NULL,
	[SurplusRatio] [decimal](18, 6) NOT NULL,
	[MaxTotalInstallment] [decimal](18, 2) NOT NULL,
	[MaxLoanInstallment] [decimal](18, 2) NOT NULL,
	[AnnualInterestRate] [decimal](18, 4) NOT NULL,
	[MonthlyInterestRate] [decimal](18, 4) NOT NULL,
	[MaxLoanAmountCap] [decimal](18, 2) NOT NULL,
	[CapReason] [varchar](250) NULL,
	
	-- Vetting Suggestion
	[VettingOffer] [decimal](18, 2) NULL,
	[VettingDate] [datetime] NULL,
	[VettingUser] [varchar](150) NULL,

 CONSTRAINT [PK_CreditCalculationLog] PRIMARY KEY CLUSTERED 
(
	[LogID] ASC
)
) ON [PRIMARY]
END
GO

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DF_CreditCalculationLog_CalculationDateTime]') AND type = 'D')
BEGIN
ALTER TABLE [dbo].[CreditCalculationLog] ADD  CONSTRAINT [DF_CreditCalculationLog_CalculationDateTime]  DEFAULT (getdate()) FOR [CalculationDateTime]
END
GO
