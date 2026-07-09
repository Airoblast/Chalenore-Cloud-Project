UPDATE dbo.Reports
SET Parameters = '[{"Name": "Par1", "Label": "Month End", "Type": "String"},{"Name": "Par2", "Label": "Per Deal GP CAP", "Type": "Number", "DefaultValue": "50000"}]'
WHERE ReportName = 'Concluded Deals by Sales Reps';
GO
