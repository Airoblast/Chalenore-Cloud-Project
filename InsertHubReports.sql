-- Migration script to register the two new Hub Reports in the Reports table
-- This enables them to show up dynamically in the Blazor frontend for both HeroHub and SMSWizard.

-- 1. Register 'Hub Applications Summary by Store'
IF NOT EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportName = 'Hub Applications Summary by Store')
BEGIN
    INSERT INTO dbo.Reports (ReportName, ReportQuery, Parameters, IsExcel, isHeroHub, isWizard)
    VALUES (
        'Hub Applications Summary by Store',
        '-- Handled in service layer via ExcelReportController',
        '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        1, -- IsExcel
        1, -- isHeroHub
        1  -- isWizard
    );
    PRINT 'Inserted new report: Hub Applications Summary by Store';
END
ELSE
BEGIN
    UPDATE dbo.Reports
    SET Parameters = '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        IsExcel = 1,
        isHeroHub = 1,
        isWizard = 1
    WHERE ReportName = 'Hub Applications Summary by Store';
    PRINT 'Updated existing report: Hub Applications Summary by Store';
END

-- 2. Register 'Hub Approved Goods Sum by Store'
IF NOT EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportName = 'Hub Approved Goods Sum by Store')
BEGIN
    INSERT INTO dbo.Reports (ReportName, ReportQuery, Parameters, IsExcel, isHeroHub, isWizard)
    VALUES (
        'Hub Approved Goods Sum by Store',
        '-- Handled in service layer via ExcelReportController',
        '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        1, -- IsExcel
        1, -- isHeroHub
        1  -- isWizard
    );
    PRINT 'Inserted new report: Hub Approved Goods Sum by Store';
END
ELSE
BEGIN
    UPDATE dbo.Reports
    SET Parameters = '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        IsExcel = 1,
        isHeroHub = 1,
        isWizard = 1
    WHERE ReportName = 'Hub Approved Goods Sum by Store';
    PRINT 'Updated existing report: Hub Approved Goods Sum by Store';
END
GO
