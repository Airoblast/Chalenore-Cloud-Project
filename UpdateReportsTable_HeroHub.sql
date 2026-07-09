IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Reports]') AND name = 'isWizard')
BEGIN
    ALTER TABLE Reports ADD isWizard BIT NOT NULL DEFAULT 1;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Reports]') AND name = 'isHeroHub')
BEGIN
    ALTER TABLE Reports ADD isHeroHub BIT NOT NULL DEFAULT 0;
END
GO

-- Ensure existing reports are marked for Wizard by default
UPDATE Reports SET isWizard = 1 WHERE isWizard IS NULL;
UPDATE Reports SET isHeroHub = 0 WHERE isHeroHub IS NULL;
GO
