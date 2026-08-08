-- =============================================================================
-- VerifyTriggers.sql
-- Test script to insert dummy Partner Network structures and verify trigger
-- auto-synchronization to legacy tables.
-- =============================================================================

BEGIN TRANSACTION;

BEGIN TRY
    -- 1. Create a dummy Partner Organisation
    DECLARE @OrgID INT;
    INSERT INTO dbo.PartnerOrganisations (OrgName, TypeID)
    VALUES ('Trigger Test Org', 1);
    SET @OrgID = SCOPE_IDENTITY();
    PRINT 'Created Organisation ID: ' + CAST(@OrgID AS VARCHAR(10));

    -- 2. Create a dummy Branch under this Organisation
    DECLARE @BranchID INT;
    INSERT INTO dbo.PartnerBranches (OrganisationID, BranchName)
    VALUES (@OrgID, 'Test Branch East');
    SET @BranchID = SCOPE_IDENTITY();
    PRINT 'Created Branch ID: ' + CAST(@BranchID AS VARCHAR(10));

    -- 3. Create a dummy Sales Rep User
    INSERT INTO dbo.PWords (ID, PName, Email, Role, RepID, IsSubRep, isActive, PWord)
    VALUES ('U99', 'Test Representative', 'rep@test.com', 'Rep', 'R99', 0, 1, 'temp_pw');
    PRINT 'Created Rep User U99';

    -- 4. Create a dummy Dealer (Branch Admin)
    INSERT INTO dbo.PWords (ID, PName, Email, Role, DealerID, PartnerOrganisationID, PartnerBranchID, isActive, PWord)
    VALUES ('D99', 'Test Branch Owner', 'dealer@test.com', 'Dealer', 'D99', CAST(@OrgID AS VARCHAR(10)), CAST(@BranchID AS VARCHAR(10)), 1, 'temp_pw');
    PRINT 'Created Dealer User D99';

    -- 5. Create a dummy Consultant
    INSERT INTO dbo.PWords (ID, PName, Email, Role, ConsultentID, PartnerOrganisationID, PartnerBranchID, isActive, PWord)
    VALUES ('C99', 'Test Consultant', 'consultant@test.com', 'Consultant', 'C99', CAST(@OrgID AS VARCHAR(10)), CAST(@BranchID AS VARCHAR(10)), 1, 'temp_pw');
    PRINT 'Created Consultant User C99';

    -- 6. Assign the Representative to the Branch
    INSERT INTO dbo.PartnerBranchAssignments (BranchID, SalesRepUserID, SalesAreaID, EffectiveFrom, IsActive)
    VALUES (@BranchID, 'U99', 'TBE-AREA', GETDATE(), 1);
    PRINT 'Assigned Rep U99 to Branch TBE-999';

    -- 7. Query and display the resulting UserHierarchy mappings for verification
    PRINT '-------------------------------------------------------';
    PRINT 'VERIFYING USER HIERARCHY AUTO-MAPPINGS:';
    PRINT '-------------------------------------------------------';
    
    SELECT 
        ParentID,
        (SELECT PName FROM dbo.PWords WHERE ID = ParentID) AS ParentName,
        ChildID,
        (SELECT PName FROM dbo.PWords WHERE ID = ChildID) AS ChildName,
        RelationType,
        IsActive
    FROM dbo.UserHierarchy
    WHERE ParentID IN ('U99', 'D99') OR ChildID IN ('D99', 'C99');

    -- Roll back the transaction to leave the database clean!
    ROLLBACK TRANSACTION;
    PRINT 'Transaction rolled back successfully. Database remains clean.';

END TRY
BEGIN CATCH
    ROLLBACK TRANSACTION;
    PRINT 'Error encountered: ' + ERROR_MESSAGE();
END CATCH;
GO
