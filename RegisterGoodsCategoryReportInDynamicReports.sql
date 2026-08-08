-- ===============================================================================
-- Register Goods Category Performance Report in SMSWizard / HeroHub Reports Table
-- ===============================================================================

IF NOT EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportName = 'Goods Category Performance Report')
BEGIN
    INSERT INTO dbo.Reports (ReportName, reportfile, Parameters, IsExcel, isWizard)
    VALUES (
        'Goods Category Performance Report',
        'GoodsCategoryPerformance',
        '[{"Name":"Par1","Label":"Start Date","Type":"Date"},{"Name":"Par2","Label":"End Date","Type":"Date"}]',
        1,
        1
    );
    PRINT 'Goods Category Performance Report registered in dbo.Reports.';
END
ELSE
BEGIN
    UPDATE dbo.Reports
    SET 
        Parameters = '[{"Name":"Par1","Label":"Start Date","Type":"Date"},{"Name":"Par2","Label":"End Date","Type":"Date"}]',
        IsExcel = 1,
        isWizard = 1
    WHERE ReportName = 'Goods Category Performance Report';
    PRINT 'Goods Category Performance Report registration updated in dbo.Reports.';
END
GO
