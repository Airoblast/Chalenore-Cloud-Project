-- Migration script to register 'Vetting Dept. Action Report' in the Reports table
-- This enables it to show up dynamically in the Blazor frontend for HeroHub and Wizard applications.

IF NOT EXISTS (SELECT 1 FROM Reports WHERE ReportName = 'Vetting Dept. Action Report')
BEGIN
    INSERT INTO Reports (ReportName, ReportQuery, Parameters, IsExcel, isHeroHub, isWizard)
    VALUES (
        'Vetting Dept. Action Report',
        'SELECT 1',
        '[{"Name": "Par1", "Label": "Start Date", "Type": "Date"},{"Name": "Par2", "Label": "End Date", "Type": "Date"}]',
        1,
        1,
        1
    );
    PRINT 'Inserted new report: Vetting Dept. Action Report';
END
ELSE
BEGIN
    UPDATE Reports
    SET Parameters = '[{"Name": "Par1", "Label": "Start Date", "Type": "Date"},{"Name": "Par2", "Label": "End Date", "Type": "Date"}]',
        IsExcel = 1,
        isHeroHub = 1,
        isWizard = 1
    WHERE ReportName = 'Vetting Dept. Action Report';
    PRINT 'Updated existing report: Vetting Dept. Action Report';
END

DECLARE @ReportID INT;
SELECT @ReportID = ReportID FROM Reports WHERE ReportName = 'Vetting Dept. Action Report';

IF @ReportID IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM ReportRoles WHERE ReportID = @ReportID AND Role = 'Admin')
    BEGIN
        INSERT INTO ReportRoles (ReportID, Role) VALUES (@ReportID, 'Admin');
        PRINT 'Granted Admin role access to report';
    END
        
    IF NOT EXISTS (SELECT 1 FROM ReportRoles WHERE ReportID = @ReportID AND Role = 'Support')
    BEGIN
        INSERT INTO ReportRoles (ReportID, Role) VALUES (@ReportID, 'Support');
        PRINT 'Granted Support role access to report';
    END
END
GO
