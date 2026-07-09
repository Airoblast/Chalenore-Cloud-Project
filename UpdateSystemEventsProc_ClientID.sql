/* =========================================================
   UpdateSystemEventsProc_ClientID.sql
   Run against the SMSWizard database on 41.76.214.177.

   1. Upgrades usp_SystemEvents_Log with ClientID resolution:
        - by ApplicationID  -> ApplicationData.Id_number
        - by phone number   -> data.ID_No (Cell or Tel_Home,
                               trying 27... and 0... variants)
      If no match is found ClientID stays NULL (allowed).
   2. Backfills ClientID on existing rows.

   Run this BEFORE deploying the new API builds (the new code
   passes an extra @CellNo parameter that this script adds).
   Old binaries keep working: @CellNo has a default.
   ========================================================= */

CREATE OR ALTER PROCEDURE dbo.usp_SystemEvents_Log
    @ClientID           VARCHAR(13)   = NULL,
    @ApplicationID      NUMERIC(18,0) = NULL,
    @EventCode          VARCHAR(50),
    @Event              VARCHAR(255),
    @User               VARCHAR(100)  = NULL,
    @Details            NVARCHAR(MAX) = NULL,
    @IPAddress          VARCHAR(50)   = NULL,
    @Source             VARCHAR(50)   = 'Unknown',
    @DedupWindowMinutes INT           = 5,
    @CellNo             VARCHAR(25)   = NULL   -- phone number for comms events (SMS/WhatsApp)
AS
BEGIN
    SET NOCOUNT ON;

    IF LTRIM(RTRIM(ISNULL(@ClientID, ''))) = '' SET @ClientID = NULL;

    -- Resolution 1: loan application -> SA ID number
    IF @ClientID IS NULL AND @ApplicationID IS NOT NULL
    BEGIN
        BEGIN TRY
            SELECT TOP (1) @ClientID = NULLIF(LEFT(LTRIM(RTRIM(Id_number)), 13), '')
            FROM dbo.ApplicationData
            WHERE ApplicationID = @ApplicationID;
        END TRY
        BEGIN CATCH
            SET @ClientID = NULL; -- resolution is best-effort, never block the event
        END CATCH
    END

    -- Resolution 2: customer master [data] by phone number (Cell or Tel_Home)
    IF @ClientID IS NULL AND LTRIM(RTRIM(ISNULL(@CellNo, ''))) <> ''
    BEGIN
        BEGIN TRY
            DECLARE @c VARCHAR(25) =
                REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@CellNo)), ' ', ''), '-', ''), '+', '');

            IF @c NOT LIKE '%[^0-9]%' AND LEN(@c) >= 9   -- digits only, sane length
            BEGIN
                DECLARE @cLocal VARCHAR(25) = CASE WHEN @c LIKE '27%' AND LEN(@c) >= 11
                                                   THEN '0' + SUBSTRING(@c, 3, 23) ELSE @c END;
                DECLARE @cIntl  VARCHAR(25) = CASE WHEN @c LIKE '0%'
                                                   THEN '27' + SUBSTRING(@c, 2, 23) ELSE @c END;

                SELECT TOP (1) @ClientID = NULLIF(LEFT(LTRIM(RTRIM(ID_No)), 13), '')
                FROM dbo.data
                WHERE Cell IN (@c, @cLocal, @cIntl)
                   OR Tel_Home IN (@c, @cLocal, @cIntl);
            END
        END TRY
        BEGIN CATCH
            SET @ClientID = NULL; -- best-effort only
        END CATCH
    END

    DECLARE @Hash   BINARY(32) = CASE WHEN @Details IS NULL THEN NULL
                                      ELSE HASHBYTES('SHA2_256', @Details) END;
    DECLARE @Cutoff DATETIME   = DATEADD(MINUTE, -@DedupWindowMinutes, GETDATE());

    -- Identical event inside the window? Touch it instead of inserting.
    UPDATE TOP (1) e
       SET e.LastSeen       = GETDATE(),
           e.DuplicateCount = e.DuplicateCount + 1
      FROM dbo.SystemEvents e WITH (UPDLOCK, ROWLOCK, READPAST)
     WHERE e.EventCode = @EventCode
       AND (e.ClientID      = @ClientID      OR (e.ClientID      IS NULL AND @ClientID      IS NULL))
       AND (e.ApplicationID = @ApplicationID OR (e.ApplicationID IS NULL AND @ApplicationID IS NULL))
       AND COALESCE(e.LastSeen, e.EventDateTime) >= @Cutoff
       AND (e.DetailsHash   = @Hash          OR (e.DetailsHash   IS NULL AND @Hash          IS NULL));

    IF @@ROWCOUNT = 0
    BEGIN
        INSERT INTO dbo.SystemEvents
            (ClientID, ApplicationID, EventCode, [Event], [User],
             Details, DetailsHash, IPAddress, [Source])
        VALUES
            (@ClientID, @ApplicationID, @EventCode, @Event, @User,
             @Details, @Hash, @IPAddress, @Source);
    END
END
GO

-- CREATE OR ALTER keeps existing grants, but re-grant to be certain.
IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'SMSWizardREST')
    GRANT EXECUTE ON dbo.usp_SystemEvents_Log TO [SMSWizardREST];
GO

/* =========================================================
   Backfill A: existing rows that have an ApplicationID
   ========================================================= */
UPDATE e
   SET e.ClientID = NULLIF(LEFT(LTRIM(RTRIM(a.Id_number)), 13), '')
FROM dbo.SystemEvents e
JOIN dbo.ApplicationData a ON a.ApplicationID = e.ApplicationID
WHERE e.ClientID IS NULL
  AND e.ApplicationID IS NOT NULL;

PRINT CAST(@@ROWCOUNT AS VARCHAR(10)) + ' rows backfilled from ApplicationData.';
GO

/* =========================================================
   Backfill B (requires SQL Server 2016+): comms events whose
   Details JSON carries the number in "to". Skip if it errors.
   ========================================================= */
UPDATE e
   SET e.ClientID = NULLIF(LEFT(LTRIM(RTRIM(d.ID_No)), 13), '')
FROM dbo.SystemEvents e
CROSS APPLY (SELECT REPLACE(REPLACE(REPLACE(JSON_VALUE(e.Details, '$.to'), ' ', ''), '-', ''), '+', '') AS CellNo) j
JOIN dbo.data d
  ON d.Cell     IN (j.CellNo,
                    CASE WHEN j.CellNo LIKE '27%' THEN '0' + SUBSTRING(j.CellNo, 3, 23) ELSE j.CellNo END,
                    CASE WHEN j.CellNo LIKE '0%'  THEN '27' + SUBSTRING(j.CellNo, 2, 23) ELSE j.CellNo END)
  OR d.Tel_Home IN (j.CellNo,
                    CASE WHEN j.CellNo LIKE '27%' THEN '0' + SUBSTRING(j.CellNo, 3, 23) ELSE j.CellNo END,
                    CASE WHEN j.CellNo LIKE '0%'  THEN '27' + SUBSTRING(j.CellNo, 2, 23) ELSE j.CellNo END)
WHERE e.ClientID IS NULL
  AND e.ApplicationID IS NULL
  AND e.EventCode IN ('SMS_SENT', 'WA_SENT', 'WA_TEMPLATE_SENT')
  AND ISJSON(e.Details) = 1
  AND JSON_VALUE(e.Details, '$.to') IS NOT NULL;

PRINT CAST(@@ROWCOUNT AS VARCHAR(10)) + ' comms rows backfilled from [data].';
GO
