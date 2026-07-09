-- Migration script to register 'Rep Comments Per Month' report in the Reports table
-- This enables it to show up dynamically in the Blazor frontend for HeroHub and Wizard applications.

IF NOT EXISTS (SELECT 1 FROM Reports WHERE ReportName = 'Rep Comments Per Month')
BEGIN
    INSERT INTO Reports (ReportName, ReportQuery, Parameters, IsExcel, isHeroHub, isWizard)
    VALUES (
        'Rep Comments Per Month',
        'WITH UserBase AS (
    SELECT
        ID, PName, Email, Role, Platform, RepID, DealerID, ConsultentID, IsSubRep, ContactNo as CellNo,
        COALESCE(NULLIF(RepID, ''''), NULLIF(DealerID, ''''), NULLIF(ConsultentID, '''')) AS Dealer_Code,
        CASE
            WHEN (RepID IS NOT NULL AND RepID <> '''') THEN ''Rep''
            WHEN (DealerID IS NOT NULL AND DealerID <> '''') THEN ''Dealer''
            WHEN (ConsultentID IS NOT NULL AND ConsultentID <> '''') THEN ''Consultant''
            ELSE ''Admin''
        END AS AccountType,
        isActive
    FROM
        PWords
    WHERE
        (Platform = ''HeroHub'') AND isActive = 1
),
Hierarchy AS (
    SELECT 
        u.ID,
        -- Rep Resolution
        CASE 
            WHEN u.AccountType = ''Rep'' THEN u.PName
            WHEN u.AccountType = ''Dealer'' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = ''Rep'')
            WHEN u.AccountType = ''Consultant'' THEN (SELECT TOP 1 gp.PName FROM UserHierarchy h JOIN UserHierarchy gh ON h.ParentID = gh.ChildID JOIN PWords gp ON gh.ParentID = gp.ID WHERE h.ChildID = u.ID AND gp.Role = ''Rep'')
            ELSE ''Admin''
        END AS RepName,
        -- Dealer Resolution
        CASE 
            WHEN u.AccountType = ''Rep'' THEN NULL
            WHEN u.AccountType = ''Dealer'' THEN u.PName
            WHEN u.AccountType = ''Consultant'' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = ''Dealer'')
            ELSE NULL
        END AS DealerName
    FROM UserBase u
)
SELECT DISTINCT
    u.ID AS UserID,
    u.PName,
    u.Role,
    u.Email,
    u.CellNo,
    u.Dealer_Code AS DealerCode,
    (SELECT TOP 1 parent.PName 
     FROM UserHierarchy uh_parent 
     INNER JOIN PWords parent ON uh_parent.ParentID = parent.ID 
     WHERE uh_parent.ChildID = u.ID AND uh_parent.IsActive = 1) AS ParentName,
    h.RepName,
    h.DealerName,
    -- Displays the actual comment text for the month (Will be NULL if they have no comment)
    rc.CommentText AS MonthEndComment

FROM UserBase u
JOIN Hierarchy h ON u.ID = h.ID
-- LEFT JOIN ensures all users are pulled, even if no comment exists for the month
LEFT JOIN RepComments rc ON rc.AccountUserId = u.ID AND rc.MonthEndValue = @Par1
WHERE 
    u.Role IN (''Dealer'', ''Consultant'')
ORDER BY h.RepName, h.DealerName, u.PName;',
        '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        1,
        1,
        1
    );
    PRINT 'Inserted new report: Rep Comments Per Month';
END
ELSE
BEGIN
    UPDATE Reports
    SET ReportQuery = 'WITH UserBase AS (
    SELECT
        ID, PName, Email, Role, Platform, RepID, DealerID, ConsultentID, IsSubRep, ContactNo as CellNo,
        COALESCE(NULLIF(RepID, ''''), NULLIF(DealerID, ''''), NULLIF(ConsultentID, '''')) AS Dealer_Code,
        CASE
            WHEN (RepID IS NOT NULL AND RepID <> '''') THEN ''Rep''
            WHEN (DealerID IS NOT NULL AND DealerID <> '''') THEN ''Dealer''
            WHEN (ConsultentID IS NOT NULL AND ConsultentID <> '''') THEN ''Consultant''
            ELSE ''Admin''
        END AS AccountType,
        isActive
    FROM
        PWords
    WHERE
        (Platform = ''HeroHub'') AND isActive = 1
),
Hierarchy AS (
    SELECT 
        u.ID,
        -- Rep Resolution
        CASE 
            WHEN u.AccountType = ''Rep'' THEN u.PName
            WHEN u.AccountType = ''Dealer'' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = ''Rep'')
            WHEN u.AccountType = ''Consultant'' THEN (SELECT TOP 1 gp.PName FROM UserHierarchy h JOIN UserHierarchy gh ON h.ParentID = gh.ChildID JOIN PWords gp ON gh.ParentID = gp.ID WHERE h.ChildID = u.ID AND gp.Role = ''Rep'')
            ELSE ''Admin''
        END AS RepName,
        -- Dealer Resolution
        CASE 
            WHEN u.AccountType = ''Rep'' THEN NULL
            WHEN u.AccountType = ''Dealer'' THEN u.PName
            WHEN u.AccountType = ''Consultant'' THEN (SELECT TOP 1 p.PName FROM UserHierarchy h JOIN PWords p ON h.ParentID = p.ID WHERE h.ChildID = u.ID AND p.Role = ''Dealer'')
            ELSE NULL
        END AS DealerName
    FROM UserBase u
)
SELECT DISTINCT
    u.ID AS UserID,
    u.PName,
    u.Role,
    u.Email,
    u.CellNo,
    u.Dealer_Code AS DealerCode,
    (SELECT TOP 1 parent.PName 
     FROM UserHierarchy uh_parent 
     INNER JOIN PWords parent ON uh_parent.ParentID = parent.ID 
     WHERE uh_parent.ChildID = u.ID AND uh_parent.IsActive = 1) AS ParentName,
    h.RepName,
    h.DealerName,
    -- Displays the actual comment text for the month (Will be NULL if they have no comment)
    rc.CommentText AS MonthEndComment

FROM UserBase u
JOIN Hierarchy h ON u.ID = h.ID
-- LEFT JOIN ensures all users are pulled, even if no comment exists for the month
LEFT JOIN RepComments rc ON rc.AccountUserId = u.ID AND rc.MonthEndValue = @Par1
WHERE 
    u.Role IN (''Dealer'', ''Consultant'')
ORDER BY h.RepName, h.DealerName, u.PName;',
        Parameters = '[{"Name": "Par1", "Label": "Month End (MM-yyyy)", "Type": "String"}]',
        IsExcel = 1,
        isHeroHub = 1,
        isWizard = 1
    WHERE ReportName = 'Rep Comments Per Month';
    PRINT 'Updated existing report: Rep Comments Per Month';
END
GO
