-- Migration script to register the new 'Outstanding Deals Balance Brought Forward' Report
-- This enables it to show up dynamically in the Blazor frontend for both HeroHub and SMSWizard.

IF NOT EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportName = 'Outstanding Deals Balance Brought Forward')
BEGIN
    INSERT INTO dbo.Reports (ReportName, ReportQuery, Parameters, IsExcel, isHeroHub, isWizard)
    VALUES (
        'Outstanding Deals Balance Brought Forward',
        '-- Handled in service layer via ExcelReportController',
        '[{"Name": "Par1", "Label": "Start Date (yyyy-MM-dd)", "Type": "Date"},{"Name": "Par2", "Label": "End Date (yyyy-MM-dd)", "Type": "Date"}]',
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
        
    PRINT 'Inserted new report: Outstanding Deals Balance Brought Forward';
END
ELSE
BEGIN
    UPDATE dbo.Reports
    SET Parameters = '[{"Name": "Par1", "Label": "Start Date (yyyy-MM-dd)", "Type": "Date"},{"Name": "Par2", "Label": "End Date (yyyy-MM-dd)", "Type": "Date"}]',
        IsExcel = 1,
        isHeroHub = 1,
        isWizard = 1
    WHERE ReportName = 'Outstanding Deals Balance Brought Forward';
    
    DECLARE @ExistingReportID INT = (SELECT ReportID FROM dbo.Reports WHERE ReportName = 'Outstanding Deals Balance Brought Forward');
    
    -- Ensure mappings exist
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Admin')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Admin');
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Support')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Support');
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Rep')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Rep');
        
    PRINT 'Updated existing report: Outstanding Deals Balance Forward';
END
GO
