-- MigrateSubRepsToPartnerNetwork.sql
-- Idempotent script to convert SubReps to Partner Organisations, Dealers to Partner Branches, and link Consultants.

SET NOCOUNT ON;

-- 1. Ensure default PartnerType exists
IF NOT EXISTS (SELECT 1 FROM dbo.PartnerTypes WHERE TypeName = 'Partner')
BEGIN
    INSERT INTO dbo.PartnerTypes (TypeName, IsActive)
    VALUES ('Partner', 1);
END

DECLARE @DefaultPartnerTypeID INT = (SELECT TOP 1 TypeID FROM dbo.PartnerTypes WHERE TypeName = 'Partner' ORDER BY TypeID ASC);
IF @DefaultPartnerTypeID IS NULL SET @DefaultPartnerTypeID = 1;

-- 2. Process SubReps -> Partner Organisations
DECLARE @SubRepID VARCHAR(50), @SubRepName NVARCHAR(100), @SubRepEmail NVARCHAR(100);

DECLARE subrep_cursor CURSOR FOR
SELECT ID, PName, Email
FROM dbo.PWords
WHERE (IsSubRep = 1 OR Role = 'SubRep');

OPEN subrep_cursor;
FETCH NEXT FROM subrep_cursor INTO @SubRepID, @SubRepName, @SubRepEmail;

WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @OrgID INT = NULL;

    BEGIN TRY
        -- Check if PWords already has a PartnerOrganisationID
        SELECT @OrgID = TRY_CAST(PartnerOrganisationID AS INT)
        FROM dbo.PWords
        WHERE ID = @SubRepID AND PartnerOrganisationID IS NOT NULL AND TRIM(PartnerOrganisationID) <> '';

        -- If not, check if PartnerOrganisations has a matching record by OrgName
        IF @OrgID IS NULL
        BEGIN
            SELECT TOP 1 @OrgID = OrganisationID
            FROM dbo.PartnerOrganisations
            WHERE OrgName = LEFT(@SubRepName, 100);
        END

        -- If still null, create a new PartnerOrganisation
        IF @OrgID IS NULL
        BEGIN
            INSERT INTO dbo.PartnerOrganisations (OrgName, TypeID, DateOnboarded, IsActive)
            VALUES (LEFT(@SubRepName, 100), @DefaultPartnerTypeID, GETDATE(), 1);

            SET @OrgID = SCOPE_IDENTITY();
            PRINT 'Created Partner Organisation ID ' + CAST(@OrgID AS VARCHAR(10)) + ' for SubRep ' + @SubRepName;
        END

        -- Update SubRep PWords record with PartnerOrganisationID
        UPDATE dbo.PWords
        SET PartnerOrganisationID = CAST(@OrgID AS VARCHAR(50))
        WHERE ID = @SubRepID;
    END TRY
    BEGIN CATCH
        PRINT 'Error processing SubRep ' + ISNULL(@SubRepID, '') + ': ' + ERROR_MESSAGE();
    END CATCH

    -- 3. Process Dealers belonging to this SubRep
    DECLARE @DealerID VARCHAR(50), @DealerName NVARCHAR(100);

    DECLARE dealer_cursor CURSOR FOR
    SELECT DISTINCT p.ID, p.PName
    FROM dbo.UserHierarchy uh
    INNER JOIN dbo.PWords p ON uh.ChildID = p.ID
    WHERE uh.ParentID = @SubRepID AND p.Role = 'Dealer';

    OPEN dealer_cursor;
    FETCH NEXT FROM dealer_cursor INTO @DealerID, @DealerName;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        DECLARE @BranchID INT = NULL;

        BEGIN TRY
            -- Check if Dealer PWords already has a PartnerBranchID
            SELECT @BranchID = TRY_CAST(PartnerBranchID AS INT)
            FROM dbo.PWords
            WHERE ID = @DealerID AND PartnerBranchID IS NOT NULL AND TRIM(PartnerBranchID) <> '';

            -- If not, check if PartnerBranches has a matching branch under this Organisation
            IF @BranchID IS NULL
            BEGIN
                SELECT TOP 1 @BranchID = BranchID
                FROM dbo.PartnerBranches
                WHERE OrganisationID = @OrgID AND BranchName = LEFT(@DealerName, 100);
            END

            -- If still null, create a new PartnerBranch
            IF @BranchID IS NULL
            BEGIN
                INSERT INTO dbo.PartnerBranches (OrganisationID, BranchName, IsActive, DateCreated)
                VALUES (@OrgID, LEFT(@DealerName, 100), 1, GETDATE());

                SET @BranchID = SCOPE_IDENTITY();
                PRINT '  Created Partner Branch ID ' + CAST(@BranchID AS VARCHAR(10)) + ' for Dealer ' + @DealerName;
            END

            -- Update Dealer PWords record
            UPDATE dbo.PWords
            SET PartnerOrganisationID = CAST(@OrgID AS VARCHAR(50)),
                PartnerBranchID = CAST(@BranchID AS VARCHAR(50))
            WHERE ID = @DealerID;

            -- Ensure PartnerBranchAssignments mapping exists
            IF NOT EXISTS (SELECT 1 FROM dbo.PartnerBranchAssignments WHERE BranchID = @BranchID AND SalesRepUserID = LEFT(@SubRepID, 50))
            BEGIN
                INSERT INTO dbo.PartnerBranchAssignments (BranchID, SalesRepUserID, SalesAreaID, EffectiveFrom, IsActive)
                VALUES (@BranchID, LEFT(@SubRepID, 50), 'AREA-01', GETDATE(), 1);
            END
        END TRY
        BEGIN CATCH
            PRINT '  Error processing Dealer ' + ISNULL(@DealerID, '') + ' (' + ISNULL(@DealerName, '') + '): ' + ERROR_MESSAGE();
        END CATCH

        -- 4. Process Consultants under this Dealer
        DECLARE @ConsID VARCHAR(50);

        DECLARE cons_cursor CURSOR FOR
        SELECT DISTINCT c.ID
        FROM dbo.UserHierarchy uhCons
        INNER JOIN dbo.PWords c ON uhCons.ChildID = c.ID
        WHERE uhCons.ParentID = @DealerID AND c.Role = 'Consultant';

        OPEN cons_cursor;
        FETCH NEXT FROM cons_cursor INTO @ConsID;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            BEGIN TRY
                -- Update Consultant PWords record if not already set
                UPDATE dbo.PWords
                SET PartnerOrganisationID = CAST(@OrgID AS VARCHAR(50)),
                    PartnerBranchID = CAST(@BranchID AS VARCHAR(50))
                WHERE ID = @ConsID AND (PartnerBranchID IS NULL OR TRIM(PartnerBranchID) = '');
            END TRY
            BEGIN CATCH
                PRINT '    Error processing Consultant ' + ISNULL(@ConsID, '') + ': ' + ERROR_MESSAGE();
            END CATCH

            FETCH NEXT FROM cons_cursor INTO @ConsID;
        END
        CLOSE cons_cursor;
        DEALLOCATE cons_cursor;

        FETCH NEXT FROM dealer_cursor INTO @DealerID, @DealerName;
    END
    CLOSE dealer_cursor;
    DEALLOCATE dealer_cursor;

    FETCH NEXT FROM subrep_cursor INTO @SubRepID, @SubRepName, @SubRepEmail;
END
CLOSE subrep_cursor;
DEALLOCATE subrep_cursor;

PRINT 'Migration completed successfully!';
