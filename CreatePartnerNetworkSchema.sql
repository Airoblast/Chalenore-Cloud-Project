-- =============================================================================
-- CreatePartnerNetworkSchema.sql
-- Safely creates the database tables, indices, foreign keys, and triggers
-- for the Module 3 Partner Network Structure (Hybrid Model).
-- =============================================================================

-- 1. Create PartnerTypes lookup table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerTypes]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[PartnerTypes] (
        [TypeID] INT IDENTITY(1,1) PRIMARY KEY,
        [TypeName] VARCHAR(50) NOT NULL UNIQUE,
        [IsActive] BIT NOT NULL DEFAULT 1
    );
    PRINT 'dbo.PartnerTypes table created.';
END
GO

-- Seed default partner types
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerTypes]') AND type in (N'U'))
BEGIN
    INSERT INTO [dbo].[PartnerTypes] (TypeName, IsActive)
    SELECT val, 1 FROM (
        VALUES ('Dealer'), ('Employer'), ('HR Partner'), ('Hero'), ('Broker'), ('Referral Partner')
    ) AS tmp(val)
    WHERE NOT EXISTS (SELECT 1 FROM [dbo].[PartnerTypes] WHERE TypeName = tmp.val);
    PRINT 'dbo.PartnerTypes seeded.';
END
GO

-- 2. Create PartnerOrganisations table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerOrganisations]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[PartnerOrganisations] (
        [OrganisationID] INT IDENTITY(1,1) PRIMARY KEY,
        [OrgName] VARCHAR(100) NOT NULL,
        [TypeID] INT NULL,
        [RegistrationNumber] VARCHAR(50) NULL,
        [VATNumber] VARCHAR(20) NULL,
        [Industry] VARCHAR(50) NULL,
        [AgreementStatus] VARCHAR(20) NOT NULL DEFAULT 'Pending', -- Pending, Signed, Suspended
        [DateOnboarded] DATETIME NOT NULL DEFAULT GETDATE(),
        [BankName] VARCHAR(100) NULL,
        [BankAccNo] VARCHAR(50) NULL,
        [AccountName] VARCHAR(100) NULL,
        [BranchCode] VARCHAR(20) NULL,
        [PaymentArrangement] VARCHAR(100) NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [SendNotifications] BIT NOT NULL DEFAULT 0,
        [Notes] NVARCHAR(MAX) NULL,
        CONSTRAINT [FK_PartnerOrganisations_PartnerTypes] FOREIGN KEY ([TypeID]) REFERENCES [dbo].[PartnerTypes]([TypeID])
    );
    CREATE INDEX [IX_PartnerOrganisations_IsActive] ON [dbo].[PartnerOrganisations]([IsActive]);
    PRINT 'dbo.PartnerOrganisations table created.';
END
GO

-- 3. Create PartnerBranches table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerBranches]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[PartnerBranches] (
        [BranchID] INT IDENTITY(1,1) PRIMARY KEY,
        [OrganisationID] INT NOT NULL,
        [BranchName] VARCHAR(100) NOT NULL,
        [PhysicalAddress] VARCHAR(250) NULL,
        [City] VARCHAR(100) NULL,
        [Province] VARCHAR(50) NULL,
        [PostalCode] VARCHAR(10) NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [DateCreated] DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_PartnerBranches_PartnerOrganisations] FOREIGN KEY ([OrganisationID]) REFERENCES [dbo].[PartnerOrganisations]([OrganisationID]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_PartnerBranches_OrganisationID] ON [dbo].[PartnerBranches]([OrganisationID]);
    PRINT 'dbo.PartnerBranches table created.';
END
GO

-- 4. Create PartnerBranchAssignments table (Tracks rep assignments historically)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerBranchAssignments]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[PartnerBranchAssignments] (
        [AssignmentID] INT IDENTITY(1,1) PRIMARY KEY,
        [BranchID] INT NOT NULL,
        [SalesRepUserID] NVARCHAR(50) NOT NULL, -- References PWords.ID
        [SalesAreaID] VARCHAR(50) NULL,
        [EffectiveFrom] DATETIME NOT NULL DEFAULT GETDATE(),
        [EffectiveTo] DATETIME NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        CONSTRAINT [FK_PartnerBranchAssignments_PartnerBranches] FOREIGN KEY ([BranchID]) REFERENCES [dbo].[PartnerBranches]([BranchID]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_PartnerBranchAssignments_BranchID] ON [dbo].[PartnerBranchAssignments]([BranchID]);
    CREATE INDEX [IX_PartnerBranchAssignments_SalesRep] ON [dbo].[PartnerBranchAssignments]([SalesRepUserID], [IsActive]);
    PRINT 'dbo.PartnerBranchAssignments table created.';
END
GO

-- 5. Create PartnerTimeline table
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerTimeline]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[PartnerTimeline] (
        [EventID] INT IDENTITY(1,1) PRIMARY KEY,
        [OrganisationID] INT NOT NULL,
        [EventType] VARCHAR(50) NOT NULL, -- e.g., Onboarded, AgreementSigned, Suspended, DetailsChanged
        [Description] VARCHAR(250) NOT NULL,
        [ChangedBy] NVARCHAR(128) NOT NULL,
        [Timestamp] DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT [FK_PartnerTimeline_PartnerOrganisations] FOREIGN KEY ([OrganisationID]) REFERENCES [dbo].[PartnerOrganisations]([OrganisationID]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_PartnerTimeline_Organisation] ON [dbo].[PartnerTimeline]([OrganisationID]);
    PRINT 'dbo.PartnerTimeline table created.';
END
GO

-- 6. Add mapping columns to existing tables
-- Add PartnerOrganisationID and PartnerBranchID to PWords (Users)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PWords]') AND type in (N'U'))
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[PWords]') AND name = 'PartnerOrganisationID')
    BEGIN
        ALTER TABLE [dbo].[PWords] ADD [PartnerOrganisationID] VARCHAR(50) NULL;
        PRINT 'PWords: Added PartnerOrganisationID column.';
    END

    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[PWords]') AND name = 'PartnerBranchID')
    BEGIN
        ALTER TABLE [dbo].[PWords] ADD [PartnerBranchID] VARCHAR(50) NULL;
        PRINT 'PWords: Added PartnerBranchID column.';
    END
END
GO

-- Add snapshot fields to ApplicationData
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND type in (N'U'))
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'PartnerOrganisationID')
    BEGIN
        ALTER TABLE [dbo].[ApplicationData] ADD [PartnerOrganisationID] VARCHAR(50) NULL;
        PRINT 'ApplicationData: Added PartnerOrganisationID column.';
    END

    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'PartnerBranchID')
    BEGIN
        ALTER TABLE [dbo].[ApplicationData] ADD [PartnerBranchID] VARCHAR(50) NULL;
        PRINT 'ApplicationData: Added PartnerBranchID column.';
    END

    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'PartnerConsultantID')
    BEGIN
        ALTER TABLE [dbo].[ApplicationData] ADD [PartnerConsultantID] VARCHAR(50) NULL;
        PRINT 'ApplicationData: Added PartnerConsultantID column.';
    END

    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'SalesAreaID')
    BEGIN
        ALTER TABLE [dbo].[ApplicationData] ADD [SalesAreaID] VARCHAR(50) NULL;
        PRINT 'ApplicationData: Added SalesAreaID column.';
    END

    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'SalesRepresentativeID')
    BEGIN
        ALTER TABLE [dbo].[ApplicationData] ADD [SalesRepresentativeID] VARCHAR(50) NULL;
        PRINT 'ApplicationData: Added SalesRepresentativeID column.';
    END
END
GO


-- 7. TRIGGERS FOR BACKWARD COMPATIBILITY

-- Trigger A: Synchronize PartnerBranches to legacy Dealers table
IF OBJECT_ID('dbo.trg_SyncPartnerBranchToDealers', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_SyncPartnerBranchToDealers;
GO

CREATE TRIGGER dbo.trg_SyncPartnerBranchToDealers
ON dbo.PartnerBranches
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Avoid recursive loops
    IF TRIGGER_NESTLEVEL() > 1 RETURN;

    -- Update legacy Dealers table on insert/update of PartnerBranches
    -- Generate DealerCode as 'DLR' + BranchID
    MERGE dbo.Dealers AS target
    USING (
        SELECT 
            b.BranchID,
            'DLR' + CAST(b.BranchID AS VARCHAR(12)) AS DealerCode,
            org.OrgName + ' - ' + b.BranchName AS DealerName,
            b.PhysicalAddress AS Address,
            b.City AS City,
            b.PostalCode AS PostalCode,
            -- Resolve active representative assigned to this branch
            (
                SELECT TOP 1 p.RepCode 
                FROM dbo.PartnerBranchAssignments a
                INNER JOIN dbo.PWords p ON a.SalesRepUserID = p.ID
                WHERE a.BranchID = b.BranchID AND a.IsActive = 1
                ORDER BY a.EffectiveFrom DESC
            ) AS SalesRep
        FROM inserted b
        INNER JOIN dbo.PartnerOrganisations org ON b.OrganisationID = org.OrganisationID
    ) AS source
    ON (target.DealerCode = source.DealerCode)
    WHEN MATCHED THEN
        UPDATE SET 
            target.DealerName = source.DealerName,
            target.Address = source.Address,
            target.City = source.City,
            target.PostalCode = source.PostalCode,
            target.SalesRep = ISNULL(source.SalesRep, target.SalesRep)
    WHEN NOT MATCHED THEN
        INSERT (DealerCode, DealerName, Address, City, PostalCode, SalesRep, Dlr_Type_HFO, No_Deals_Y_N)
        VALUES (source.DealerCode, source.DealerName, source.Address, source.City, source.PostalCode, source.SalesRep, 'Dealer', 'Y');
END
GO

-- Trigger B: Synchronize PartnerBranchAssignments to legacy Dealers SalesRep and UserHierarchy
IF OBJECT_ID('dbo.trg_SyncPartnerAssignmentToDealersAndHierarchy', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_SyncPartnerAssignmentToDealersAndHierarchy;
GO

CREATE TRIGGER dbo.trg_SyncPartnerAssignmentToDealersAndHierarchy
ON dbo.PartnerBranchAssignments
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF TRIGGER_NESTLEVEL() > 1 RETURN;

    -- 1. Sync SalesRep to legacy Dealers table
    UPDATE d
    SET d.SalesRep = p.RepCode
    FROM dbo.Dealers d
    INNER JOIN inserted a ON d.DealerCode = 'DLR' + CAST(a.BranchID AS VARCHAR(12))
    INNER JOIN dbo.PWords p ON a.SalesRepUserID = p.ID
    WHERE a.IsActive = 1;

    -- 2. Sync relationships in UserHierarchy for Dealer accounts linked to this branch
    -- Delete old rep mappings for Dealer users in UserHierarchy
    DELETE uh
    FROM dbo.UserHierarchy uh
    INNER JOIN dbo.PWords u ON uh.ChildID = u.ID
    INNER JOIN inserted a ON u.PartnerBranchID = CAST(a.BranchID AS VARCHAR(12))
    WHERE u.Role = 'Dealer' AND a.IsActive = 1;

    -- Insert new mappings: Rep (Parent) -> Dealer User (Child)
    INSERT INTO dbo.UserHierarchy (ParentID, ChildID, RelationType, IsActive)
    SELECT DISTINCT
        a.SalesRepUserID AS ParentID,
        u.ID AS ChildID,
        'Rep-Dealer' AS RelationType,
        1 AS IsActive
    FROM inserted a
    INNER JOIN dbo.PWords u ON u.PartnerBranchID = CAST(a.BranchID AS VARCHAR(12))
    WHERE u.Role = 'Dealer' AND a.IsActive = 1
      AND NOT EXISTS (
          SELECT 1 FROM dbo.UserHierarchy 
          WHERE ParentID = a.SalesRepUserID AND ChildID = u.ID
      );
END
GO

-- Trigger C: Sync PWords mappings (e.g. when a user is assigned a branch) to UserHierarchy
IF OBJECT_ID('dbo.trg_SyncPWordsToUserHierarchy', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_SyncPWordsToUserHierarchy;
GO

CREATE TRIGGER dbo.trg_SyncPWordsToUserHierarchy
ON dbo.PWords
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF TRIGGER_NESTLEVEL() > 1 RETURN;

    -- We only care if PartnerBranchID was populated or changed
    IF UPDATE(PartnerBranchID) OR UPDATE(Role)
    BEGIN
        -- 1. For Dealer Users (Role = 'Dealer'):
        -- Map SalesRep (Parent) -> Dealer (Child) in UserHierarchy
        
        -- Delete old mappings
        DELETE uh
        FROM dbo.UserHierarchy uh
        INNER JOIN inserted u ON uh.ChildID = u.ID
        WHERE u.Role = 'Dealer';

        -- Insert new mapping
        INSERT INTO dbo.UserHierarchy (ParentID, ChildID, RelationType, IsActive)
        SELECT 
            a.SalesRepUserID AS ParentID,
            u.ID AS ChildID,
            'Rep-Dealer' AS RelationType,
            1 AS IsActive
        FROM inserted u
        INNER JOIN dbo.PartnerBranchAssignments a ON u.PartnerBranchID = CAST(a.BranchID AS VARCHAR(12))
        WHERE u.Role = 'Dealer' AND a.IsActive = 1
          AND NOT EXISTS (
              SELECT 1 FROM dbo.UserHierarchy 
              WHERE ParentID = a.SalesRepUserID AND ChildID = u.ID
          );

        -- 2. For Consultant Users (Role = 'Consultant'):
        -- Map Dealer User (Parent) -> Consultant (Child) in UserHierarchy
        
        -- Delete old mappings
        DELETE uh
        FROM dbo.UserHierarchy uh
        INNER JOIN inserted u ON uh.ChildID = u.ID
        WHERE u.Role = 'Consultant';

        -- Insert new mapping
        INSERT INTO dbo.UserHierarchy (ParentID, ChildID, RelationType, IsActive)
        SELECT 
            d.ID AS ParentID,
            u.ID AS ChildID,
            'Dealer-Consultant' AS RelationType,
            1 AS IsActive
        FROM inserted u
        INNER JOIN dbo.PWords d ON u.PartnerBranchID = d.PartnerBranchID
        WHERE u.Role = 'Consultant' AND d.Role = 'Dealer'
          AND NOT EXISTS (
              SELECT 1 FROM dbo.UserHierarchy 
              WHERE ParentID = d.ID AND ChildID = u.ID
          );
    END
END
GO
