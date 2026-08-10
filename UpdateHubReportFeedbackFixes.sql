-- Database Script: UpdateHubReportFeedbackFixes.sql
-- Applies DB updates and permissions for HUB Report Feedback fixes

-- 1. Ensure Rep Role has access to Applications History (MenuItemID 22)
IF EXISTS (SELECT * FROM [dbo].[MenuItems] WHERE [MenuItemID] = 22)
BEGIN
    IF NOT EXISTS (SELECT * FROM [dbo].[MenuRoles] WHERE [MenuItemID] = 22 AND [Role] = 'Rep')
    BEGIN
        INSERT INTO [dbo].[MenuRoles] ([MenuItemID], [Role]) VALUES (22, 'Rep');
        PRINT 'Granted Rep role permission to Applications History (MenuItem 22)';
    END
END

-- 2. Update report names in Reports table if present
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Reports]') AND type in (N'U'))
BEGIN
    UPDATE [dbo].[Reports]
    SET [ReportName] = 'Credit Vetting Performance Monthly'
    WHERE [ReportName] LIKE '%Credit Vetting Performance%' AND [ReportName] NOT LIKE '%Monthly%';

    UPDATE [dbo].[Reports]
    SET [ReportName] = 'ACTIVE 3 months'
    WHERE [ReportName] LIKE '%SalesByConsultant 3 MONTHS%' OR [ReportName] LIKE '%Sales By Consultant 3 Months%';

    UPDATE [dbo].[Reports]
    SET [ReportName] = 'SALES ACTIVITY SUMMARY (Goods only)'
    WHERE [ReportName] LIKE '%SALES ACTIVITY SUMMARY BY REP%' OR [ReportName] LIKE '%Sales Activity Summary%';
END

-- 3. Add ReinstatedDatetime column to ApplicationData if not present
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND type in (N'U'))
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'ReinstatedDatetime')
    BEGIN
        ALTER TABLE [dbo].[ApplicationData] ADD [ReinstatedDatetime] DATETIME NULL;
        PRINT 'Added ReinstatedDatetime column to ApplicationData';
    END
END
GO
