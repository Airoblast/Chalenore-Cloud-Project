-- =============================================================================
-- AlterPWordsTrigger.sql
-- Updates the trg_SyncPWordsToUserHierarchy trigger to handle the new
-- PartnerAdmin and BranchAdmin roles, ensuring backward compatibility
-- with legacy CTE permission checks.
-- =============================================================================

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

    -- Trigger runs if PartnerBranchID, PartnerOrganisationID, or Role is updated
    IF UPDATE(PartnerBranchID) OR UPDATE(PartnerOrganisationID) OR UPDATE(Role)
    BEGIN
        -- Clear old hierarchy links where the modified user(s) is the child
        DELETE uh
        FROM dbo.UserHierarchy uh
        INNER JOIN inserted u ON uh.ChildID = u.ID;

        -- Clear old hierarchy links where the modified user(s) is the parent (re-build them next)
        DELETE uh
        FROM dbo.UserHierarchy uh
        INNER JOIN inserted u ON uh.ParentID = u.ID;

        -- 1. Sales Rep -> Dealer/BranchAdmin Mapping
        -- Map SalesRep (Parent) -> Dealer/BranchAdmin (Child)
        INSERT INTO dbo.UserHierarchy (ParentID, ChildID, RelationType, IsActive)
        SELECT DISTINCT
            a.SalesRepUserID AS ParentID,
            u.ID AS ChildID,
            'Rep-BranchAdmin' AS RelationType,
            1 AS IsActive
        FROM dbo.PWords u
        INNER JOIN dbo.PartnerBranchAssignments a ON u.PartnerBranchID = CAST(a.BranchID AS VARCHAR(50))
        WHERE u.Role IN ('Dealer', 'BranchAdmin') AND a.IsActive = 1
          AND u.ID IN (SELECT ID FROM inserted) -- Only for updated user
          AND NOT EXISTS (
              SELECT 1 FROM dbo.UserHierarchy 
              WHERE ParentID = a.SalesRepUserID AND ChildID = u.ID
          );

        -- 2. Dealer/BranchAdmin -> Consultant Mapping
        -- Map Dealer/BranchAdmin (Parent) -> Consultant (Child)
        INSERT INTO dbo.UserHierarchy (ParentID, ChildID, RelationType, IsActive)
        SELECT DISTINCT
            d.ID AS ParentID,
            u.ID AS ChildID,
            'BranchAdmin-Consultant' AS RelationType,
            1 AS IsActive
        FROM dbo.PWords u
        INNER JOIN dbo.PWords d ON u.PartnerBranchID = d.PartnerBranchID
        WHERE u.Role = 'Consultant' AND d.Role IN ('Dealer', 'BranchAdmin')
          AND (u.ID IN (SELECT ID FROM inserted) OR d.ID IN (SELECT ID FROM inserted))
          AND NOT EXISTS (
              SELECT 1 FROM dbo.UserHierarchy 
              WHERE ParentID = d.ID AND ChildID = u.ID
          );

        -- 3. PartnerOrganisationAdmin -> All Org Users Mapping
        -- Map PartnerAdmin (Parent) -> any other user under the same organisation (Child)
        INSERT INTO dbo.UserHierarchy (ParentID, ChildID, RelationType, IsActive)
        SELECT DISTINCT
            orgAdmin.ID AS ParentID,
            u.ID AS ChildID,
            'OrgAdmin-Member' AS RelationType,
            1 AS IsActive
        FROM dbo.PWords orgAdmin
        INNER JOIN dbo.PWords u ON orgAdmin.PartnerOrganisationID = u.PartnerOrganisationID
        WHERE orgAdmin.Role = 'PartnerAdmin' AND u.Role != 'PartnerAdmin'
          AND (orgAdmin.ID IN (SELECT ID FROM inserted) OR u.ID IN (SELECT ID FROM inserted))
          AND NOT EXISTS (
              SELECT 1 FROM dbo.UserHierarchy 
              WHERE ParentID = orgAdmin.ID AND ChildID = u.ID
          );
    END
END
GO
