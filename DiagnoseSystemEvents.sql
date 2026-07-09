/* =========================================================
   DiagnoseSystemEvents.sql
   Run this in SSMS against the SMSWizard database on
   41.76.214.177 (the database the APIs connect to).
   Read the PRINT/result output top to bottom.
   ========================================================= */

-- 0. Are we in the right database?
SELECT DB_NAME() AS CurrentDatabase, @@SERVERNAME AS ServerName;

-- 1. Does the table exist?
IF OBJECT_ID('dbo.SystemEvents', 'U') IS NULL
    PRINT '>>> PROBLEM: dbo.SystemEvents table DOES NOT EXIST in this database. Run CreateSystemEventsTable.sql here.';
ELSE
    PRINT 'OK: dbo.SystemEvents table exists.';

-- 2. Does the stored procedure exist?
IF OBJECT_ID('dbo.usp_SystemEvents_Log', 'P') IS NULL
    PRINT '>>> PROBLEM: dbo.usp_SystemEvents_Log procedure DOES NOT EXIST. Run CreateSystemEventsTable.sql here.';
ELSE
    PRINT 'OK: dbo.usp_SystemEvents_Log procedure exists.';

-- 3. Can the application login execute it?
--    The APIs connect as [SMSWizardREST]. A newly created proc is NOT
--    executable by that login unless it is db_owner or explicitly granted.
SELECT
    dp.name                             AS AppUser,
    dp.type_desc                        AS UserType,
    ISNULL(r.RoleNames, 'none')         AS DatabaseRoles,
    HAS_PERMS_BY_NAME('dbo.usp_SystemEvents_Log', 'OBJECT', 'EXECUTE') AS CurrentLoginCanExec
FROM sys.database_principals dp
OUTER APPLY (
    SELECT STUFF((SELECT ',' + rp.name
                  FROM sys.database_role_members rm
                  JOIN sys.database_principals rp ON rp.principal_id = rm.role_principal_id
                  WHERE rm.member_principal_id = dp.principal_id
                  FOR XML PATH('')), 1, 1, '') AS RoleNames
) r
WHERE dp.name = 'SMSWizardREST';

-- 4. FIX: grant execute to the application login (safe to run repeatedly)
IF OBJECT_ID('dbo.usp_SystemEvents_Log', 'P') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'SMSWizardREST')
BEGIN
    GRANT EXECUTE ON dbo.usp_SystemEvents_Log TO [SMSWizardREST];
    GRANT SELECT, INSERT, UPDATE ON dbo.SystemEvents TO [SMSWizardREST];
    PRINT 'OK: EXECUTE granted on usp_SystemEvents_Log (and DML on SystemEvents) to [SMSWizardREST].';
END

-- 5. Manual end-to-end test: insert one event exactly like the APIs do
IF OBJECT_ID('dbo.usp_SystemEvents_Log', 'P') IS NOT NULL
BEGIN
    EXEC dbo.usp_SystemEvents_Log
        @EventCode = 'DIAG_TEST',
        @Event     = 'Manual SSMS Test Event',
        @User      = 'SSMS',
        @Details   = N'{"source":"DiagnoseSystemEvents.sql"}',
        @Source    = 'Manual';
    PRINT 'OK: manual proc execution completed.';
END

-- 6. What is in the table?
IF OBJECT_ID('dbo.SystemEvents', 'U') IS NOT NULL
    SELECT TOP (20) ID, EventDateTime, EventCode, [Event], [User], [Source],
                    ClientID, ApplicationID, LastSeen, DuplicateCount
    FROM dbo.SystemEvents
    ORDER BY ID DESC;
