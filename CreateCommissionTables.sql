-- =============================================================================
-- CreateCommissionTables.sql
-- Safely creates the database tables, indices, and foreign keys for the
-- dynamic Commission Configuration and Reporting Module.
-- =============================================================================

-- 1. CommissionProfiles
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CommissionProfiles]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[CommissionProfiles] (
        [ProfileID] INT IDENTITY(1,1) PRIMARY KEY,
        [RecipientID] NVARCHAR(50) NOT NULL, -- Corresponds to UserID in dbo.PWords
        [RecipientType] VARCHAR(20) NOT NULL, -- 'Dealer' or 'Consultant'
        [SplitType] CHAR(1) NOT NULL DEFAULT 'S', -- 'S' = Single, 'M' = Mixed (both paid)
        [IsActive] BIT NOT NULL DEFAULT 1,
        [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        [UpdatedAt] DATETIME NULL
    );

    CREATE INDEX [IX_CommissionProfiles_RecipientID] ON [dbo].[CommissionProfiles]([RecipientID]);
    PRINT 'dbo.CommissionProfiles table created.';
END
ELSE
BEGIN
    PRINT 'dbo.CommissionProfiles table already exists.';
END
GO

-- 2. CommissionRules
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CommissionRules]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[CommissionRules] (
        [RuleID] INT IDENTITY(1,1) PRIMARY KEY,
        [ProfileID] INT NOT NULL,
        [RuleType] VARCHAR(50) NOT NULL, -- 'WeeklyWages', 'FixedRandValue', 'PercentageWithThresholds', 'TieredDealArrangement', 'TargetBasedCompetition'
        [Value] DECIMAL(18, 2) NOT NULL DEFAULT 0.00,
        [MinTurnover] DECIMAL(18, 2) NULL, -- Min monthly turnover threshold
        [CappedPerDeal] DECIMAL(18, 2) NULL, -- Cap per deal
        [FallbackFlatRate] DECIMAL(18, 2) NULL, -- Fallback flat rate when turnover below MinTurnover
        [GoodsCheck] BIT NOT NULL DEFAULT 0, -- 1 = conditional check on goods
        [GoodsValue] DECIMAL(18, 2) NULL, -- value/percentage if deal has goods
        [NoGoodsValue] DECIMAL(18, 2) NULL, -- value/percentage if deal does not have goods
        [IsActive] BIT NOT NULL DEFAULT 1,
        [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_CommissionRules_CommissionProfiles] FOREIGN KEY ([ProfileID]) REFERENCES [dbo].[CommissionProfiles]([ProfileID]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_CommissionRules_ProfileID] ON [dbo].[CommissionRules]([ProfileID]);
    PRINT 'dbo.CommissionRules table created.';
END
ELSE
BEGIN
    PRINT 'dbo.CommissionRules table already exists.';
END
GO

-- 3. CommissionTierBrackets
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CommissionTierBrackets]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[CommissionTierBrackets] (
        [BracketID] INT IDENTITY(1,1) PRIMARY KEY,
        [RuleID] INT NOT NULL,
        [MinAmount] DECIMAL(18, 2) NOT NULL,
        [MaxAmount] DECIMAL(18, 2) NOT NULL,
        [Percentage] DECIMAL(18, 4) NOT NULL, -- sliding percentage, e.g. 0.0300 for 3%
        [CappedPerDeal] DECIMAL(18, 2) NULL, -- max cap per deal within bracket
        [IsActive] BIT NOT NULL DEFAULT 1,
        CONSTRAINT [FK_CommissionTierBrackets_CommissionRules] FOREIGN KEY ([RuleID]) REFERENCES [dbo].[CommissionRules]([RuleID]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_CommissionTierBrackets_RuleID] ON [dbo].[CommissionTierBrackets]([RuleID]);
    PRINT 'dbo.CommissionTierBrackets table created.';
END
ELSE
BEGIN
    PRINT 'dbo.CommissionTierBrackets table already exists.';
END
GO

-- 4. CommissionVolumeTargets
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CommissionVolumeTargets]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[CommissionVolumeTargets] (
        [TargetID] INT IDENTITY(1,1) PRIMARY KEY,
        [RuleID] INT NOT NULL,
        [MinDeals] INT NOT NULL, -- deal volume threshold, e.g. 3, 5, 10
        [PayoutPerDeal] DECIMAL(18, 2) NOT NULL, -- payout per deal for meeting this threshold
        [IsActive] BIT NOT NULL DEFAULT 1,
        CONSTRAINT [FK_CommissionVolumeTargets_CommissionRules] FOREIGN KEY ([RuleID]) REFERENCES [dbo].[CommissionRules]([RuleID]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_CommissionVolumeTargets_RuleID] ON [dbo].[CommissionVolumeTargets]([RuleID]);
    PRINT 'dbo.CommissionVolumeTargets table created.';
END
ELSE
BEGIN
    PRINT 'dbo.CommissionVolumeTargets table already exists.';
END
GO

-- 5. CommissionLedger
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[CommissionLedger]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[CommissionLedger] (
        [LedgerID] INT IDENTITY(1,1) PRIMARY KEY,
        [ApplicationID] INT NOT NULL, -- logically references dbo.ApplicationData
        [RecipientID] NVARCHAR(50) NOT NULL, -- user/store ID
        [RecipientName] NVARCHAR(100) NOT NULL, -- stored historically
        [RecipientType] VARCHAR(20) NOT NULL, -- 'Dealer' or 'Consultant'
        [Period] VARCHAR(7) NOT NULL, -- 'MM-YYYY' e.g. '06-2026'
        [DealTotalValue] DECIMAL(18, 2) NOT NULL, -- principal sum
        [HasGoods] BIT NOT NULL DEFAULT 0,
        [GoodsAmount] DECIMAL(18, 2) NOT NULL DEFAULT 0.00,
        [RuleApplied] NVARCHAR(250) NOT NULL, -- descriptive name of rule applied
        [CalculatedPayout] DECIMAL(18, 2) NOT NULL,
        [BonusPayout] DECIMAL(18, 2) NOT NULL DEFAULT 0.00,
        [TotalPaid] DECIMAL(18, 2) NOT NULL,
        [IsFinalized] BIT NOT NULL DEFAULT 0,
        [CalculatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
        [FinalizedAt] DATETIME NULL,
        [FinalizedBy] NVARCHAR(50) NULL
    );

    CREATE INDEX [IX_CommissionLedger_RecipientID_Period] ON [dbo].[CommissionLedger]([RecipientID], [Period]);
    CREATE INDEX [IX_CommissionLedger_ApplicationID] ON [dbo].[CommissionLedger]([ApplicationID]);
    PRINT 'dbo.CommissionLedger table created.';
END
ELSE
BEGIN
    PRINT 'dbo.CommissionLedger table already exists.';
END
GO
