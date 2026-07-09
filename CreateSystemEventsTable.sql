/* =========================================================
   SystemEvents - centralized audit/event log
   Serves: SMSWizardREST, HeroHubRest, SMSWizardServiceNew
   Run once against the SMSWizard database.
   ========================================================= */

IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE object_id = OBJECT_ID(N'dbo.SystemEvents') AND type = 'U')
BEGIN
    CREATE TABLE dbo.SystemEvents
    (
        ID              BIGINT IDENTITY(1,1) NOT NULL
                        CONSTRAINT PK_SystemEvents PRIMARY KEY CLUSTERED,
        ClientID        VARCHAR(13)    NULL,              -- SA National ID number
        ApplicationID   NUMERIC(18,0)  NULL,              -- nullable: ad-hoc comms have no loan app
        EventDateTime   DATETIME       NOT NULL
                        CONSTRAINT DF_SystemEvents_EventDateTime DEFAULT (GETDATE()),
        EventCode       VARCHAR(50)    NOT NULL,          -- machine-filterable, e.g. 'WA_SENT'
        [Event]         VARCHAR(255)   NOT NULL,          -- human summary, e.g. 'WhatsApp Sent'
        [User]          VARCHAR(100)   NULL,              -- username / 'System' / service name
        Details         NVARCHAR(MAX)  NULL,              -- JSON payload, error stack, old/new state
        DetailsHash     BINARY(32)     NULL,              -- SHA2_256(Details): cheap de-dup compare
        IPAddress       VARCHAR(50)    NULL,              -- caller IP or host name of the service
        [Source]        VARCHAR(50)    NOT NULL
                        CONSTRAINT DF_SystemEvents_Source DEFAULT ('Unknown'),
                                                          -- 'SMSWizardREST' | 'HeroHubRest' | 'SMSWizardService'
        LastSeen        DATETIME       NULL,              -- bumped instead of inserting a duplicate
        DuplicateCount  INT            NOT NULL
                        CONSTRAINT DF_SystemEvents_DupCount DEFAULT (0)
    );
END
GO

-- Customer-centric timeline lookups ("show me everything for this client")
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SystemEvents_Client' AND object_id = OBJECT_ID('dbo.SystemEvents'))
    CREATE NONCLUSTERED INDEX IX_SystemEvents_Client
        ON dbo.SystemEvents (ClientID, EventDateTime DESC)
        INCLUDE (EventCode, ApplicationID, [Event]);
GO

-- De-duplication seek: EventCode first (most selective in the window check)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SystemEvents_Dedup' AND object_id = OBJECT_ID('dbo.SystemEvents'))
    CREATE NONCLUSTERED INDEX IX_SystemEvents_Dedup
        ON dbo.SystemEvents (EventCode, ClientID, ApplicationID, EventDateTime DESC)
        INCLUDE (DetailsHash, LastSeen);
GO

-- Loan-application timeline; filtered so null-app comms events don't inflate it
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SystemEvents_Application' AND object_id = OBJECT_ID('dbo.SystemEvents'))
    CREATE NONCLUSTERED INDEX IX_SystemEvents_Application
        ON dbo.SystemEvents (ApplicationID, EventDateTime DESC)
        INCLUDE (EventCode, [Event])
        WHERE ApplicationID IS NOT NULL;
GO

/* =========================================================
   usp_SystemEvents_Log - atomic insert with 5-minute
   de-dup window (single round-trip, single-row touch).

   De-dup rule: same EventCode + ClientID + ApplicationID
   (null-safe on both) + identical Details hash within the
   window -> bump LastSeen/DuplicateCount instead of insert.
   A different Details payload (e.g. new error code) inserts.

   If @ClientID is not supplied but @ApplicationID is, the
   client SA ID number is resolved from ApplicationData.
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

    -- Resolution 1: loan application -> SA ID number (best-effort, never blocks the event)
    IF @ClientID IS NULL AND @ApplicationID IS NOT NULL
    BEGIN
        BEGIN TRY
            SELECT TOP (1) @ClientID = NULLIF(LEFT(LTRIM(RTRIM(Id_number)), 13), '')
            FROM dbo.ApplicationData
            WHERE ApplicationID = @ApplicationID;
        END TRY
        BEGIN CATCH
            SET @ClientID = NULL;
        END CATCH
    END

    -- Resolution 2: customer master [data] by phone number (Cell or Tel_Home),
    -- trying the 27... and 0... dialling variants
    IF @ClientID IS NULL AND LTRIM(RTRIM(ISNULL(@CellNo, ''))) <> ''
    BEGIN
        BEGIN TRY
            DECLARE @c VARCHAR(25) =
                REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@CellNo)), ' ', ''), '-', ''), '+', '');

            IF @c NOT LIKE '%[^0-9]%' AND LEN(@c) >= 9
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
            SET @ClientID = NULL;
        END CATCH
    END

    DECLARE @Hash   BINARY(32) = CASE WHEN @Details IS NULL THEN NULL
                                      ELSE HASHBYTES('SHA2_256', @Details) END;
    DECLARE @Cutoff DATETIME   = DATEADD(MINUTE, -@DedupWindowMinutes, GETDATE());

    -- 1) Identical event seen inside the window? Touch it instead of inserting.
    UPDATE TOP (1) e
       SET e.LastSeen       = GETDATE(),
           e.DuplicateCount = e.DuplicateCount + 1
      FROM dbo.SystemEvents e WITH (UPDLOCK, ROWLOCK, READPAST)
     WHERE e.EventCode = @EventCode
       AND (e.ClientID      = @ClientID      OR (e.ClientID      IS NULL AND @ClientID      IS NULL))
       AND (e.ApplicationID = @ApplicationID OR (e.ApplicationID IS NULL AND @ApplicationID IS NULL))
       AND COALESCE(e.LastSeen, e.EventDateTime) >= @Cutoff
       AND (e.DetailsHash   = @Hash          OR (e.DetailsHash   IS NULL AND @Hash          IS NULL));

    -- 2) No identical recent event (or the payload differs): insert normally.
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

-- The application login is not db_owner: without this grant the APIs'
-- calls fail silently (masked by the logger's circuit breaker).
IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'SMSWizardREST')
BEGIN
    GRANT EXECUTE ON dbo.usp_SystemEvents_Log TO [SMSWizardREST];
    GRANT SELECT, INSERT, UPDATE ON dbo.SystemEvents TO [SMSWizardREST];
END
GO
