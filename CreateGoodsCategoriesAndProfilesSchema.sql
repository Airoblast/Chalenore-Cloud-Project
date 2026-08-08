-- =============================================================================
-- CreateGoodsCategoriesAndProfilesSchema.sql
-- Safely creates tables, indices, foreign keys, default data, and column updates
-- for Goods Categories, Interest Rate Profiles, and Application Sources.
-- Safe to re-run multiple times.
-- =============================================================================

-- 1. Create InterestRateProfiles table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[InterestRateProfiles]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[InterestRateProfiles] (
        [ProfileID] INT IDENTITY(1,1) PRIMARY KEY,
        [ProfileCode] VARCHAR(50) NOT NULL UNIQUE,
        [ProfileName] VARCHAR(100) NOT NULL,
        [RuleType] VARCHAR(50) NOT NULL DEFAULT 'Standard', -- 'Standard', 'Developmental', 'Fixed', 'Custom'
        [BaseMargin] DECIMAL(5,2) NOT NULL DEFAULT 21.00,    -- % added to active Repo Rate (e.g. Repo + 21%)
        [LowIncomeMargin] DECIMAL(5,2) NULL DEFAULT 27.00, -- % added to active Repo Rate for Low Income (e.g. Repo + 27%)
        [IncomeThreshold] DECIMAL(18,2) NULL DEFAULT 7500.00, -- Income threshold in ZAR for low income rule
        [IsActive] BIT NOT NULL DEFAULT 1,
        [DateCreated] DATETIME NOT NULL DEFAULT GETDATE()
    );
    PRINT 'dbo.InterestRateProfiles table created.';
END
GO

-- Seed default InterestRateProfiles
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[InterestRateProfiles]') AND type in (N'U'))
BEGIN
    -- Standard Rate Profile (Repo + 21%)
    IF NOT EXISTS (SELECT 1 FROM [dbo].[InterestRateProfiles] WHERE ProfileCode = 'STANDARD')
    BEGIN
        INSERT INTO [dbo].[InterestRateProfiles] (ProfileCode, ProfileName, RuleType, BaseMargin, LowIncomeMargin, IncomeThreshold, IsActive)
        VALUES ('STANDARD', 'Standard Rate Profile (Repo + 21%)', 'Standard', 21.00, NULL, NULL, 1);
    END

    -- Developmental Rate Profile (Repo + 27% if Income < R7,500, else Repo + 21%)
    IF NOT EXISTS (SELECT 1 FROM [dbo].[InterestRateProfiles] WHERE ProfileCode = 'DEVELOPMENTAL')
    BEGIN
        INSERT INTO [dbo].[InterestRateProfiles] (ProfileCode, ProfileName, RuleType, BaseMargin, LowIncomeMargin, IncomeThreshold, IsActive)
        VALUES ('DEVELOPMENTAL', 'Developmental Finance Profile (Repo + 27% / 21%)', 'Developmental', 21.00, 27.00, 7500.00, 1);
    END

    -- Promotional Rate Profile
    IF NOT EXISTS (SELECT 1 FROM [dbo].[InterestRateProfiles] WHERE ProfileCode = 'PROMOTIONAL')
    BEGIN
        INSERT INTO [dbo].[InterestRateProfiles] (ProfileCode, ProfileName, RuleType, BaseMargin, LowIncomeMargin, IncomeThreshold, IsActive)
        VALUES ('PROMOTIONAL', 'Promotional Special Rate Profile', 'Fixed', 15.00, NULL, NULL, 1);
    END
    PRINT 'dbo.InterestRateProfiles default data seeded.';
END
GO


-- 2. Create GoodsCategories table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[GoodsCategories]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[GoodsCategories] (
        [CategoryID] INT IDENTITY(1,1) PRIMARY KEY,
        [CategoryName] VARCHAR(50) NOT NULL UNIQUE,
        [Description] VARCHAR(250) NULL,
        [ProfileID] INT NOT NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [DateCreated] DATETIME NOT NULL DEFAULT GETDATE(),
        [LastModified] DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_GoodsCategories_InterestRateProfiles] FOREIGN KEY ([ProfileID]) REFERENCES [dbo].[InterestRateProfiles]([ProfileID])
    );
    CREATE INDEX [IX_GoodsCategories_IsActive] ON [dbo].[GoodsCategories]([IsActive]);
    PRINT 'dbo.GoodsCategories table created.';
END
GO

-- Seed default GoodsCategories
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[GoodsCategories]') AND type in (N'U'))
BEGIN
    DECLARE @DevProfileID INT = (SELECT TOP 1 ProfileID FROM [dbo].[InterestRateProfiles] WHERE ProfileCode = 'DEVELOPMENTAL');
    DECLARE @StdProfileID INT = (SELECT TOP 1 ProfileID FROM [dbo].[InterestRateProfiles] WHERE ProfileCode = 'STANDARD');

    -- Seed Hardware
    IF NOT EXISTS (SELECT 1 FROM [dbo].[GoodsCategories] WHERE CategoryName = 'Hardware')
    BEGIN
        INSERT INTO [dbo].[GoodsCategories] (CategoryName, Description, ProfileID, IsActive)
        VALUES ('Hardware', 'Building materials and hardware products', @DevProfileID, 1);
    END

    -- Seed Loans
    IF NOT EXISTS (SELECT 1 FROM [dbo].[GoodsCategories] WHERE CategoryName = 'Loans')
    BEGIN
        INSERT INTO [dbo].[GoodsCategories] (CategoryName, Description, ProfileID, IsActive)
        VALUES ('Loans', 'Direct micro-finance & personal loan products', @DevProfileID, 1);
    END

    -- Seed Furniture
    IF NOT EXISTS (SELECT 1 FROM [dbo].[GoodsCategories] WHERE CategoryName = 'Furniture')
    BEGIN
        INSERT INTO [dbo].[GoodsCategories] (CategoryName, Description, ProfileID, IsActive)
        VALUES ('Furniture', 'Home furniture and living items', @StdProfileID, 1);
    END

    -- Seed Motorbikes
    IF NOT EXISTS (SELECT 1 FROM [dbo].[GoodsCategories] WHERE CategoryName = 'Motorbikes')
    BEGIN
        INSERT INTO [dbo].[GoodsCategories] (CategoryName, Description, ProfileID, IsActive)
        VALUES ('Motorbikes', 'Motorbikes and light transport vehicles', @StdProfileID, 1);
    END

    -- Seed Firearms
    IF NOT EXISTS (SELECT 1 FROM [dbo].[GoodsCategories] WHERE CategoryName = 'Firearms')
    BEGIN
        INSERT INTO [dbo].[GoodsCategories] (CategoryName, Description, ProfileID, IsActive)
        VALUES ('Firearms', 'Firearms and security equipment', @StdProfileID, 1);
    END

    -- Seed Website
    IF NOT EXISTS (SELECT 1 FROM [dbo].[GoodsCategories] WHERE CategoryName = 'Website')
    BEGIN
        INSERT INTO [dbo].[GoodsCategories] (CategoryName, Description, ProfileID, IsActive)
        VALUES ('Website', 'Online website applications', @DevProfileID, 1);
    END
    PRINT 'dbo.GoodsCategories default data seeded.';
END
GO


-- 3. Create ApplicationSources table (Maps business channels to default Goods Category)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationSources]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[ApplicationSources] (
        [SourceCode] VARCHAR(20) NOT NULL PRIMARY KEY,
        [SourceName] VARCHAR(100) NOT NULL,
        [DefaultGoodsCategoryID] INT NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        CONSTRAINT [FK_ApplicationSources_GoodsCategories] FOREIGN KEY ([DefaultGoodsCategoryID]) REFERENCES [dbo].[GoodsCategories]([CategoryID])
    );
    PRINT 'dbo.ApplicationSources table created.';
END
GO

-- Seed ApplicationSources
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationSources]') AND type in (N'U'))
BEGIN
    DECLARE @WebsiteCatID INT = (SELECT TOP 1 CategoryID FROM [dbo].[GoodsCategories] WHERE CategoryName = 'Website');
    DECLARE @LoansCatID INT = (SELECT TOP 1 CategoryID FROM [dbo].[GoodsCategories] WHERE CategoryName = 'Loans');

    IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationSources] WHERE SourceCode = 'W')
    BEGIN
        INSERT INTO [dbo].[ApplicationSources] (SourceCode, SourceName, DefaultGoodsCategoryID, IsActive)
        VALUES ('W', 'Website Application', @WebsiteCatID, 1);
    END

    IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationSources] WHERE SourceCode = 'L')
    BEGIN
        INSERT INTO [dbo].[ApplicationSources] (SourceCode, SourceName, DefaultGoodsCategoryID, IsActive)
        VALUES ('L', 'Loan Agent Application', @LoansCatID, 1);
    END

    IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationSources] WHERE SourceCode = 'HR')
    BEGIN
        INSERT INTO [dbo].[ApplicationSources] (SourceCode, SourceName, DefaultGoodsCategoryID, IsActive)
        VALUES ('HR', 'HR Programme Application', @LoansCatID, 1);
    END

    IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationSources] WHERE SourceCode = 'D')
    BEGIN
        INSERT INTO [dbo].[ApplicationSources] (SourceCode, SourceName, DefaultGoodsCategoryID, IsActive)
        VALUES ('D', 'Partner Branch / Dealer Application', NULL, 1);
    END

    IF NOT EXISTS (SELECT 1 FROM [dbo].[ApplicationSources] WHERE SourceCode = 'H')
    BEGIN
        INSERT INTO [dbo].[ApplicationSources] (SourceCode, SourceName, DefaultGoodsCategoryID, IsActive)
        VALUES ('H', 'Hero Network Application', NULL, 1);
    END
    PRINT 'dbo.ApplicationSources default data seeded.';
END
GO


-- 4. Add GoodsCategoryID columns to existing tables
-- A. PartnerOrganisations
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerOrganisations]') AND type in (N'U'))
BEGIN
    IF COL_LENGTH('dbo.PartnerOrganisations', 'GoodsCategoryID') IS NULL
    BEGIN
        ALTER TABLE [dbo].[PartnerOrganisations] ADD [GoodsCategoryID] INT NULL;
        ALTER TABLE [dbo].[PartnerOrganisations] ADD CONSTRAINT [FK_PartnerOrganisations_GoodsCategories] 
            FOREIGN KEY ([GoodsCategoryID]) REFERENCES [dbo].[GoodsCategories]([CategoryID]);
        PRINT 'dbo.PartnerOrganisations: Added GoodsCategoryID column.';
    END
END
GO

-- B. PartnerBranches
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerBranches]') AND type in (N'U'))
BEGIN
    IF COL_LENGTH('dbo.PartnerBranches', 'GoodsCategoryID') IS NULL
    BEGIN
        ALTER TABLE [dbo].[PartnerBranches] ADD [GoodsCategoryID] INT NULL;
        ALTER TABLE [dbo].[PartnerBranches] ADD CONSTRAINT [FK_PartnerBranches_GoodsCategories] 
            FOREIGN KEY ([GoodsCategoryID]) REFERENCES [dbo].[GoodsCategories]([CategoryID]);
        PRINT 'dbo.PartnerBranches: Added GoodsCategoryID column.';
    END
END
GO

-- C. Dealers (Account / Dealer Level)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Dealers]') AND type in (N'U'))
BEGIN
    IF COL_LENGTH('dbo.Dealers', 'GoodsCategoryID') IS NULL
    BEGIN
        ALTER TABLE [dbo].[Dealers] ADD [GoodsCategoryID] INT NULL;
        ALTER TABLE [dbo].[Dealers] ADD CONSTRAINT [FK_Dealers_GoodsCategories] 
            FOREIGN KEY ([GoodsCategoryID]) REFERENCES [dbo].[GoodsCategories]([CategoryID]);
        PRINT 'dbo.Dealers: Added GoodsCategoryID column.';
    END
END
GO

-- D. PWords (User / Consultant Level)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PWords]') AND type in (N'U'))
BEGIN
    IF COL_LENGTH('dbo.PWords', 'GoodsCategoryID') IS NULL
    BEGIN
        ALTER TABLE [dbo].[PWords] ADD [GoodsCategoryID] INT NULL;
        ALTER TABLE [dbo].[PWords] ADD CONSTRAINT [FK_PWords_GoodsCategories] 
            FOREIGN KEY ([GoodsCategoryID]) REFERENCES [dbo].[GoodsCategories]([CategoryID]);
        PRINT 'dbo.PWords: Added GoodsCategoryID column.';
    END
END
GO

-- E. ApplicationData (Snapshot evaluated category on application)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND type in (N'U'))
BEGIN
    IF COL_LENGTH('dbo.ApplicationData', 'GoodsCategoryID') IS NULL
    BEGIN
        ALTER TABLE [dbo].[ApplicationData] ADD [GoodsCategoryID] INT NULL;
        ALTER TABLE [dbo].[ApplicationData] ADD CONSTRAINT [FK_ApplicationData_GoodsCategories] 
            FOREIGN KEY ([GoodsCategoryID]) REFERENCES [dbo].[GoodsCategories]([CategoryID]);
        PRINT 'dbo.ApplicationData: Added GoodsCategoryID column.';
    END
END
GO

PRINT '=============================================================================';
PRINT 'CreateGoodsCategoriesAndProfilesSchema.sql completed successfully.';
PRINT '=============================================================================';
