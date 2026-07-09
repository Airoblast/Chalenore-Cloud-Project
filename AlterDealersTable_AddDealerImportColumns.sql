-- =============================================================================
-- AlterDealersTable_AddDealerImportColumns.sql
-- Adds the remaining columns from the crsmswiz.csv dealer extract to
-- dbo.Dealers. Safe to re-run: every column is guarded with COL_LENGTH.
-- =============================================================================

-- VAT number
IF COL_LENGTH('dbo.Dealers', 'VATNo') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [VATNo] [varchar](20) NULL;

-- Owner name split (existing [Owner] keeps the combined "Firstname Surname")
IF COL_LENGTH('dbo.Dealers', 'OwnerFirstname') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [OwnerFirstname] [varchar](50) NULL;

IF COL_LENGTH('dbo.Dealers', 'OwnerSurname') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [OwnerSurname] [varchar](50) NULL;

-- Additional contacts
IF COL_LENGTH('dbo.Dealers', 'Contact2') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Contact2] [varchar](50) NULL;

IF COL_LENGTH('dbo.Dealers', 'ContactNo2') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [ContactNo2] [varchar](50) NULL;

IF COL_LENGTH('dbo.Dealers', 'Contact3') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Contact3] [varchar](50) NULL;

IF COL_LENGTH('dbo.Dealers', 'ContactNo3') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [ContactNo3] [varchar](50) NULL;

-- Dates
IF COL_LENGTH('dbo.Dealers', 'DateEngaged') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [DateEngaged] [datetime] NULL;

IF COL_LENGTH('dbo.Dealers', 'LastDateAmended') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [LastDateAmended] [datetime] NULL;

IF COL_LENGTH('dbo.Dealers', 'DateUpdated') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [DateUpdated] [datetime] NULL;

-- Paid flag (single character status code in the extract)
IF COL_LENGTH('dbo.Dealers', 'Paid') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Paid] [nchar](1) NULL;

-- Primary bankers details
IF COL_LENGTH('dbo.Dealers', 'Bankers') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Bankers] [varchar](50) NULL;

IF COL_LENGTH('dbo.Dealers', 'BankersBranch') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [BankersBranch] [varchar](10) NULL;

IF COL_LENGTH('dbo.Dealers', 'BankersAccount') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [BankersAccount] [varchar](20) NULL;

IF COL_LENGTH('dbo.Dealers', 'No_Type') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [No_Type] [varchar](10) NULL;

-- Spiv / bonus values
IF COL_LENGTH('dbo.Dealers', 'Orig_Spiv') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Orig_Spiv] [nchar](1) NULL;

IF COL_LENGTH('dbo.Dealers', 'Orig_Spiv_Value') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Orig_Spiv_Value] [numeric](18, 2) NULL;

IF COL_LENGTH('dbo.Dealers', 'Bonus_Val') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Bonus_Val] [numeric](18, 2) NULL;

IF COL_LENGTH('dbo.Dealers', 'Bonus_Cnt') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Bonus_Cnt] [numeric](18, 0) NULL;

IF COL_LENGTH('dbo.Dealers', 'Min_TO_PerMonth') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Min_TO_PerMonth] [numeric](18, 2) NULL;

IF COL_LENGTH('dbo.Dealers', 'Capped_PerDeal') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Capped_PerDeal] [numeric](18, 2) NULL;

-- Spiv pay-away bank accounts 1 - 3
IF COL_LENGTH('dbo.Dealers', 'Bank1') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Bank1] [varchar](50) NULL;

IF COL_LENGTH('dbo.Dealers', 'AccType1') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [AccType1] [varchar](5) NULL;

IF COL_LENGTH('dbo.Dealers', 'Branch1') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Branch1] [varchar](10) NULL;

IF COL_LENGTH('dbo.Dealers', 'BankAccNo1') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [BankAccNo1] [varchar](20) NULL;

IF COL_LENGTH('dbo.Dealers', 'Bank2') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Bank2] [varchar](50) NULL;

IF COL_LENGTH('dbo.Dealers', 'AccType2') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [AccType2] [varchar](5) NULL;

IF COL_LENGTH('dbo.Dealers', 'Branch2') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Branch2] [varchar](10) NULL;

IF COL_LENGTH('dbo.Dealers', 'BankAccNo2') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [BankAccNo2] [varchar](20) NULL;

IF COL_LENGTH('dbo.Dealers', 'Bank3') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Bank3] [varchar](50) NULL;

IF COL_LENGTH('dbo.Dealers', 'AccType3') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [AccType3] [varchar](5) NULL;

IF COL_LENGTH('dbo.Dealers', 'Branch3') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [Branch3] [varchar](10) NULL;

IF COL_LENGTH('dbo.Dealers', 'BankAccNo3') IS NULL
    ALTER TABLE [dbo].[Dealers] ADD [BankAccNo3] [varchar](20) NULL;
GO

PRINT 'dbo.Dealers import columns added / verified.';
GO
