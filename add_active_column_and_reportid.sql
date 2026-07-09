-- 1. Add Active column to AffordabilityReport table
IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID('dbo.AffordabilityReport') 
      AND name = 'Active'
)
BEGIN
    ALTER TABLE dbo.AffordabilityReport ADD Active BIT NOT NULL CONSTRAINT DF_AffordabilityReport_Active DEFAULT 1;
END
GO

-- 2. Add AffordabilityReportId column to ApplicationsBankTransactions table
IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID('dbo.ApplicationsBankTransactions') 
      AND name = 'AffordabilityReportId'
)
BEGIN
    ALTER TABLE dbo.ApplicationsBankTransactions ADD AffordabilityReportId INT NULL;
END
GO

-- 3. Set existing reports as active
UPDATE dbo.AffordabilityReport SET Active = 1 WHERE Active = 0 OR Active IS NULL;
GO

-- 4. Associate existing raw transactions with the corresponding active report
UPDATE abt
SET abt.AffordabilityReportId = ar.AffordabilityReportId
FROM dbo.ApplicationsBankTransactions abt
INNER JOIN dbo.AffordabilityReport ar ON abt.ApplicationID = ar.ApplicationId
WHERE ar.Active = 1 AND abt.AffordabilityReportId IS NULL;
GO
