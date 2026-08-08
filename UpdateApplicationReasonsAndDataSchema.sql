-- SQL Migration: Add Category to ApplicationReasons, seed 20 categorized decline reasons, and add DeclineCategory & SecondaryReason to ApplicationData

-- 1. Add Category column to ApplicationReasons table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationReasons]') AND name = 'Category')
BEGIN
    ALTER TABLE [dbo].[ApplicationReasons] 
    ADD [Category] NVARCHAR(100) NULL;
END
GO

-- 2. Add DeclineCategory and SecondaryReason to ApplicationData table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'DeclineCategory')
BEGIN
    ALTER TABLE [dbo].[ApplicationData] 
    ADD [DeclineCategory] NVARCHAR(100) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'SecondaryReason')
BEGIN
    ALTER TABLE [dbo].[ApplicationData] 
    ADD [SecondaryReason] NVARCHAR(255) NULL;
END
GO

-- 3. Seed/Update Decline Reasons ('D') with Categories
-- Clear old decline reasons if any (or keep existing and update)
MERGE INTO [dbo].[ApplicationReasons] AS Target
USING (VALUES 
    -- Affordability
    ('D', 'Affordability', 'Unable to Afford After Bank Statements', 0, 1, 1),
    ('D', 'Affordability', 'Income Could Not Be Verified', 0, 2, 1),
    ('D', 'Affordability', 'Income Insufficient', 0, 3, 1),
    ('D', 'Affordability', 'Expenses Higher Than Declared', 0, 4, 1),

    -- Employment
    ('D', 'Employment', 'Employment Not Confirmed', 0, 5, 1),
    ('D', 'Employment', 'Employment Does Not Meet Lending Policy', 0, 6, 1),
    ('D', 'Employment', 'Self-Employed Requirements Not Met', 0, 7, 1),

    -- Credit Concerns
    ('D', 'Credit Concerns', 'Poor Credit Profile', 0, 8, 1),
    ('D', 'Credit Concerns', 'Excessive Recent Credit Activity', 0, 9, 1),
    ('D', 'Credit Concerns', 'High Existing Debt Exposure', 0, 10, 1),

    -- Information & Documents
    ('D', 'Information & Documents', 'Information Could Not Be Verified', 0, 11, 1),
    ('D', 'Information & Documents', 'Documents Unsatisfactory', 0, 12, 1),
    ('D', 'Information & Documents', 'Required Supporting Documents Invalid', 0, 13, 1),

    -- Fraud & Compliance
    ('D', 'Fraud & Compliance', 'Suspected Fraud', 0, 14, 1),
    ('D', 'Fraud & Compliance', 'Identity Could Not Be Verified', 0, 15, 1),
    ('D', 'Fraud & Compliance', 'FICA Requirements Not Met', 0, 16, 1),

    -- Internal / Policy
    ('D', 'Internal / Policy', 'Internal Lending Policy', 0, 17, 1),
    ('D', 'Internal / Policy', 'Management Decision', 0, 18, 1),
    ('D', 'Internal / Policy', 'Duplicate / Invalid Application', 0, 19, 1),
    ('D', 'Internal / Policy', 'Other (comment required)', 1, 20, 1)
) AS Source ([ReasonType], [Category], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
ON Target.[ReasonType] = Source.[ReasonType] AND Target.[ReasonText] = Source.[ReasonText]
WHEN MATCHED THEN
    UPDATE SET 
        Target.[Category] = Source.[Category],
        Target.[RequiresComments] = Source.[RequiresComments],
        Target.[DisplayOrder] = Source.[DisplayOrder],
        Target.[IsActive] = Source.[IsActive]
WHEN NOT MATCHED THEN
    INSERT ([ReasonType], [Category], [ReasonText], [RequiresComments], [DisplayOrder], [IsActive])
    VALUES (Source.[ReasonType], Source.[Category], Source.[ReasonText], Source.[RequiresComments], Source.[DisplayOrder], Source.[IsActive]);
GO

-- Ensure all 'Other' reasons have RequiresComments = 1
UPDATE [dbo].[ApplicationReasons]
SET RequiresComments = 1
WHERE ReasonText LIKE 'Other%';
GO
