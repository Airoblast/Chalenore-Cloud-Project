USE [SMSWizard-PPR]
GO

PRINT 'Starting migration to allow multiple affordability reports per application...';

-- 1. Check if the unique constraint exists and drop it
IF EXISTS (
    SELECT 1 
    FROM sys.key_constraints 
    WHERE name = 'UQ_AffordabilityReport_ApplicationId' 
      AND parent_object_id = OBJECT_ID('dbo.AffordabilityReport')
)
BEGIN
    ALTER TABLE [dbo].[AffordabilityReport] DROP CONSTRAINT [UQ_AffordabilityReport_ApplicationId];
    PRINT 'Successfully dropped unique constraint UQ_AffordabilityReport_ApplicationId.';
END
-- 2. Check if it was created as a unique index instead of a constraint, and drop it
ELSE IF EXISTS (
    SELECT 1 
    FROM sys.indexes 
    WHERE name = 'UQ_AffordabilityReport_ApplicationId' 
      AND object_id = OBJECT_ID('dbo.AffordabilityReport')
)
BEGIN
    DROP INDEX [UQ_AffordabilityReport_ApplicationId] ON [dbo].[AffordabilityReport];
    PRINT 'Successfully dropped unique index UQ_AffordabilityReport_ApplicationId.';
END
ELSE
BEGIN
    PRINT 'Warning: Unique constraint or index UQ_AffordabilityReport_ApplicationId was not found. It may have already been dropped.';
END
GO

PRINT 'Migration complete. Multiple affordability reports are now supported per application.';
GO
