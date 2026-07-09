/* =========================================================
   CreateUserHierarchyAuditTrigger.sql
   Creates an audit trigger on dbo.UserHierarchy that logs 
   all changes (inserts, updates, deletes) into dbo.AuditTrail.
   
   Run against the SMSWizard database.
   ========================================================= */

IF OBJECT_ID('dbo.trg_UserHierarchy_Audit', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_UserHierarchy_Audit;
GO

CREATE TRIGGER dbo.trg_UserHierarchy_Audit
ON dbo.UserHierarchy
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- Avoid infinite loops or issues if triggers are nested/recursive
    IF TRIGGER_NESTLEVEL() > 1 RETURN;

    DECLARE @User NVARCHAR(128) = ISNULL(CAST(SESSION_CONTEXT(N'UserID') AS NVARCHAR(128)), SYSTEM_USER);
    DECLARE @Date DATETIME2 = SYSDATETIME();

    -- 1. Handle INSERT (rows in inserted, none in deleted)
    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.AuditTrail (TableName, RecordID, Action, OldValues, NewValues, ChangedBy, ChangedDate)
        SELECT 
            'UserHierarchy',
            CAST(i.HierarchyID AS NVARCHAR(128)),
            'INSERT',
            NULL,
            (
                SELECT 
                    i.ParentID,
                    i.ChildID,
                    i.RelationType,
                    i.IsActive
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
            ),
            @User,
            @Date
        FROM inserted i;
    END

    -- 2. Handle DELETE (rows in deleted, none in inserted)
    IF EXISTS (SELECT 1 FROM deleted) AND NOT EXISTS (SELECT 1 FROM inserted)
    BEGIN
        INSERT INTO dbo.AuditTrail (TableName, RecordID, Action, OldValues, NewValues, ChangedBy, ChangedDate)
        SELECT 
            'UserHierarchy',
            CAST(d.HierarchyID AS NVARCHAR(128)),
            'DELETE',
            (
                SELECT 
                    d.ParentID,
                    d.ChildID,
                    d.RelationType,
                    d.IsActive
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
            ),
            NULL,
            @User,
            @Date
        FROM deleted d;
    END

    -- 3. Handle UPDATE (rows in both inserted and deleted)
    IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.AuditTrail (TableName, RecordID, Action, OldValues, NewValues, ChangedBy, ChangedDate)
        SELECT 
            'UserHierarchy',
            CAST(i.HierarchyID AS NVARCHAR(128)),
            'UPDATE',
            (
                SELECT 
                    d.ParentID,
                    d.ChildID,
                    d.RelationType,
                    d.IsActive
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
            ),
            (
                SELECT 
                    i.ParentID,
                    i.ChildID,
                    i.RelationType,
                    i.IsActive
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
            ),
            @User,
            @Date
        FROM inserted i
        INNER JOIN deleted d ON i.HierarchyID = d.HierarchyID; -- Match by PK
    END
END
GO
