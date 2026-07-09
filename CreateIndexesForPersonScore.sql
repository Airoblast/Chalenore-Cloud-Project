-- Create non-clustered index on PersonScoreReport to speed up ApplicationID lookups
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PersonScoreReport_ApplicationID_ReportDate' AND object_id = OBJECT_ID('dbo.PersonScoreReport'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_PersonScoreReport_ApplicationID_ReportDate 
    ON dbo.PersonScoreReport (ApplicationID, ReportDate DESC);
END

-- Create non-clustered index on PersonScoreResult to speed up PersonScoreReportID joins
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PersonScoreResult_PersonScoreReportID_ResultType' AND object_id = OBJECT_ID('dbo.PersonScoreResult'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_PersonScoreResult_PersonScoreReportID_ResultType 
    ON dbo.PersonScoreResult (PersonScoreReportID, ResultType) 
    INCLUDE (Score);
END
