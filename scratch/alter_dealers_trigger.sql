-- =============================================================================
-- AlterDealersTrigger.sql
-- Fixes the non-nullable 'Line' column constraint in the trg_SyncPartnerBranchToDealers
-- trigger when inserting into the legacy Dealers table.
-- =============================================================================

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
        INSERT (DealerCode, DealerName, Address, City, PostalCode, SalesRep, Dlr_Type_HFO, No_Deals_Y_N, Line)
        VALUES (source.DealerCode, source.DealerName, source.Address, source.City, source.PostalCode, source.SalesRep, 'D', 'Y', source.DealerCode); -- Fix: Supply unique DealerCode to non-nullable Line
END
GO
