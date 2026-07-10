-- Migration script to register 'Dealer Applications by Area code (Over 6 months)' report in the Reports table
-- This enables it to show up dynamically in the Blazor frontend.

IF NOT EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportName = 'Dealer Applications by Area code (Over 6 months)')
BEGIN
    INSERT INTO dbo.Reports (ReportName, ReportQuery, Parameters, IsExcel, isHeroHub, isWizard)
    VALUES (
        'Dealer Applications by Area code (Over 6 months)',
        '-- Handled in service layer via ExcelReportController',
        '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        1, -- IsExcel
        1, -- isHeroHub
        1  -- isWizard
    );
    PRINT 'Inserted new report: Dealer Applications by Area code (Over 6 months)';
END
ELSE
BEGIN
    UPDATE dbo.Reports
    SET Parameters = '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        IsExcel = 1,
        isHeroHub = 1,
        isWizard = 1
    WHERE ReportName = 'Dealer Applications by Area code (Over 6 months)';
    PRINT 'Updated existing report: Dealer Applications by Area code (Over 6 months)';
END
GO
