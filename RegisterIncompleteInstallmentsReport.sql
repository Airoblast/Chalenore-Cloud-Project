-- Migration script to register 'Incomplete Installments Report' in Dynamic Reports

IF NOT EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportName = 'Incomplete Installments Report')
BEGIN
    INSERT INTO dbo.Reports (ReportName, ReportQuery, Parameters, IsExcel, isHeroHub, isWizard)
    VALUES (
        'Incomplete Installments Report',
        '-- Handled in service layer via ExcelReportController',
        '[{"Name": "Par1", "Label": "Start Date (yyyy-MM-dd)", "Type": "Date"},{"Name": "Par2", "Label": "End Date (yyyy-MM-dd)", "Type": "Date"},{"Name": "Par3", "Label": "Credit Controller (CrCtrlr)", "Type": "Text"}]',
        1, -- IsExcel
        1, -- isHeroHub
        1  -- isWizard
    );
    
    DECLARE @ReportID INT = SCOPE_IDENTITY();
    
    INSERT INTO dbo.ReportRoles (ReportID, Role)
    VALUES 
        (@ReportID, 'Admin'),
        (@ReportID, 'Support'),
        (@ReportID, 'Manager'),
        (@ReportID, 'Rep');
        
    PRINT 'Inserted new report: Incomplete Installments Report';
END
ELSE
BEGIN
    UPDATE dbo.Reports
    SET Parameters = '[{"Name": "Par1", "Label": "Start Date (yyyy-MM-dd)", "Type": "Date"},{"Name": "Par2", "Label": "End Date (yyyy-MM-dd)", "Type": "Date"},{"Name": "Par3", "Label": "Credit Controller (CrCtrlr)", "Type": "Text"}]',
        IsExcel = 1,
        isHeroHub = 1,
        isWizard = 1
    WHERE ReportName = 'Incomplete Installments Report';
    
    DECLARE @ExistingReportID INT = (SELECT ReportID FROM dbo.Reports WHERE ReportName = 'Incomplete Installments Report');
    
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Admin')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Admin');
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Support')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Support');
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Manager')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Manager');
    IF NOT EXISTS (SELECT 1 FROM dbo.ReportRoles WHERE ReportID = @ExistingReportID AND Role = 'Rep')
        INSERT INTO dbo.ReportRoles (ReportID, Role) VALUES (@ExistingReportID, 'Rep');
        
    PRINT 'Updated existing report: Incomplete Installments Report';
END
GO
