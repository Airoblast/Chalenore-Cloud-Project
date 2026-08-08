-- =============================================================================
-- Migration: Add SendNotifications column to PartnerOrganisations
-- =============================================================================

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[PartnerOrganisations]') AND type in (N'U'))
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[PartnerOrganisations]') AND name = 'SendNotifications')
    BEGIN
        ALTER TABLE [dbo].[PartnerOrganisations] 
        ADD [SendNotifications] BIT NOT NULL CONSTRAINT DF_PartnerOrganisations_SendNotifications DEFAULT 0;
        
        PRINT 'PartnerOrganisations: Added SendNotifications column with default 0.';
    END

    -- Enable SendNotifications for existing TutiBuzz organisation(s) to preserve existing behavior
    UPDATE [dbo].[PartnerOrganisations]
    SET SendNotifications = 1
    WHERE OrgName LIKE '%TutiBuzz%' OR OrgName LIKE '%Tutibuzz%' OR OrgName LIKE '%TUTIBUZZ%';

    PRINT 'PartnerOrganisations: Set SendNotifications = 1 for existing TutiBuzz organisations.';
END
GO
