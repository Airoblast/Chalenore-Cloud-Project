-- Migration script to register the new 'Sales Stats by Area Code' Report
-- This enables it to show up dynamically in the Blazor frontend for both HeroHub and SMSWizard.

IF NOT EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportName = 'Sales Stats by Area Code')
BEGIN
    INSERT INTO dbo.Reports (ReportName, ReportQuery, Parameters, IsExcel, isHeroHub, isWizard)
    VALUES (
        'Sales Stats by Area Code',
        '-- Handled in service layer via ExcelReportController',
        '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        1, -- IsExcel
        1, -- isHeroHub
        1  -- isWizard
    );
    
    DECLARE @ReportID INT = SCOPE_IDENTITY();
    
    -- Map to roles: Admin, Support, Rep
    INSERT INTO dbo.ReportRoles (ReportID, Role)
    VALUES 
        (@ReportID, 'Admin'),
        (@ReportID, 'Support'),
        (@ReportID, 'Rep');
        
    PRINT 'Inserted new report: Sales Stats by Area Code';
END
ELSE
BEGIN
    UPDATE dbo.Reports
    SET Parameters = '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        IsExcel = 1,
        isHeroHub = 1,
        isWizard = 1
    WHERE ReportName = 'Sales Stats by Area Code';
    
    DECLARE @ExistingReportID INT = (SELECT ReportID FROM dbo.Reports WHERE ReportName = 'Sales Stats by Area Code');
    
    -- Ensure mappings exist
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Admin')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Admin');
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Support')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Support');
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Rep')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Rep');
        
    PRINT 'Updated existing report: Sales Stats by Area Code';
END
GO
