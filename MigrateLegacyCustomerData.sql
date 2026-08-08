/* =========================================================
   MigrateLegacyCustomerData.sql
   Consolidates legacy customer profiles from [dbo].[data] and
   [dbo].[ApplicationData] into [dbo].[Customers].
   ========================================================= */

-- 1. Ensure foreign key column CustomerID exists in ApplicationData
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[ApplicationData]') AND name = 'CustomerID')
BEGIN
    ALTER TABLE [dbo].[ApplicationData] ADD [CustomerID] INT NULL;
END
GO

-- 2. Ensure foreign key column CustomerID exists in data
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[data]') AND name = 'CustomerID')
BEGIN
    ALTER TABLE [dbo].[data] ADD [CustomerID] INT NULL;
END
GO

-- 3. Consolidated Temp Table for staging migration candidates
IF OBJECT_ID('tempdb..#StagedCustomers') IS NOT NULL DROP TABLE #StagedCustomers;

-- We apply COLLATE DATABASE_DEFAULT to all text fields to avoid collation conflicts between tempdb and SMSWizard DB.
CREATE TABLE #StagedCustomers (
    IDNumber            VARCHAR(13) COLLATE DATABASE_DEFAULT,
    FirstName           VARCHAR(100) COLLATE DATABASE_DEFAULT,
    Surname             VARCHAR(100) COLLATE DATABASE_DEFAULT,
    DateOfBirth         DATE,
    Gender              VARCHAR(20) COLLATE DATABASE_DEFAULT,
    NoOfDependants      INT,
    MaritalStatus       VARCHAR(50) COLLATE DATABASE_DEFAULT,
    PrimaryCell         VARCHAR(25) COLLATE DATABASE_DEFAULT,
    SecondaryCell       VARCHAR(25) COLLATE DATABASE_DEFAULT,
    Email               VARCHAR(255) COLLATE DATABASE_DEFAULT,
    PhysicalAddress     VARCHAR(255) COLLATE DATABASE_DEFAULT,
    Town                VARCHAR(100) COLLATE DATABASE_DEFAULT,
    Province            VARCHAR(100) COLLATE DATABASE_DEFAULT,
    Employer            VARCHAR(150) COLLATE DATABASE_DEFAULT,
    EmploymentType      VARCHAR(50) COLLATE DATABASE_DEFAULT,
    Occupation          VARCHAR(100) COLLATE DATABASE_DEFAULT,
    Salary              DECIMAL(18,2),
    EmploymentStartDate DATE,
    [Status]            VARCHAR(50) COLLATE DATABASE_DEFAULT,
    AssignedConsultant  VARCHAR(100) COLLATE DATABASE_DEFAULT,
    LastActiveDate      DATETIME
);

-- Extract from ApplicationData (usually contains more modern/recent captures)
-- We cast text columns to VARCHAR(8000) before LTRIM/RTRIM to support legacy TEXT data types.
-- We use TRY_CAST for date conversions to handle invalid string date formats gracefully.
INSERT INTO #StagedCustomers
SELECT 
    LTRIM(RTRIM(CAST(Id_number AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS IDNumber,
    ISNULL(NULLIF(LTRIM(RTRIM(CAST(Firstname1 AS VARCHAR(8000)))), ''), 'Unknown') COLLATE DATABASE_DEFAULT AS FirstName,
    ISNULL(NULLIF(LTRIM(RTRIM(CAST(Surname AS VARCHAR(8000)))), ''), 'Unknown') COLLATE DATABASE_DEFAULT AS Surname,
    TRY_CAST(Date_of_birth AS DATE) AS DateOfBirth,
    CASE WHEN LTRIM(RTRIM(CAST(Sex AS VARCHAR(8000)))) = 'M' THEN 'Male' 
         WHEN LTRIM(RTRIM(CAST(Sex AS VARCHAR(8000)))) = 'F' THEN 'Female' 
         ELSE CAST(Sex AS VARCHAR(8000)) 
    END COLLATE DATABASE_DEFAULT AS Gender,
    0 AS NoOfDependants, -- Default
    NULL AS MaritalStatus,
    LTRIM(RTRIM(CAST(Phone_cell AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS PrimaryCell,
    NULL AS SecondaryCell,
    NULL AS Email,
    LTRIM(RTRIM(CAST(Address1 AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS PhysicalAddress,
    LTRIM(RTRIM(CAST(Suburb AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS Town,
    LTRIM(RTRIM(CAST(City AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS Province,
    NULL AS Employer, 
    NULL AS EmploymentType,
    NULL AS Occupation,
    ISNULL(Nettsalary, 0) AS Salary,
    NULL AS EmploymentStartDate,
    'Previous Customer' AS [Status],
    CAST(CreatedByUserID AS VARCHAR(100)) COLLATE DATABASE_DEFAULT AS AssignedConsultant,
    ISNULL(TRY_CAST(DateApplyed AS DATETIME), GETDATE()) AS LastActiveDate
FROM dbo.ApplicationData
WHERE Id_number IS NOT NULL 
  AND LEN(LTRIM(RTRIM(CAST(Id_number AS VARCHAR(8000))))) = 13 
  AND LTRIM(RTRIM(CAST(Id_number AS VARCHAR(8000)))) NOT LIKE '%[^0-9]%';

-- Extract from legacy data (accounts)
INSERT INTO #StagedCustomers
SELECT 
    LTRIM(RTRIM(CAST(ID_No AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS IDNumber,
    ISNULL(NULLIF(LTRIM(RTRIM(CAST([Full First Name] AS VARCHAR(8000)))), ''), ISNULL(NULLIF(LTRIM(RTRIM(CAST(Name AS VARCHAR(8000)))), ''), 'Unknown')) COLLATE DATABASE_DEFAULT AS FirstName,
    ISNULL(NULLIF(LTRIM(RTRIM(CAST(Surname AS VARCHAR(8000)))), ''), 'Unknown') COLLATE DATABASE_DEFAULT AS Surname,
    TRY_CAST(BDay AS DATE) AS DateOfBirth,
    NULL AS Gender,
    0 AS NoOfDependants,
    NULL AS MaritalStatus,
    LTRIM(RTRIM(CAST(Cell AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS PrimaryCell,
    LTRIM(RTRIM(CAST(Tel_Home AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS SecondaryCell,
    LTRIM(RTRIM(CAST(Email AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS Email,
    LTRIM(RTRIM(CAST(Street_Address AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS PhysicalAddress,
    NULL AS Town,
    NULL AS Province,
    LTRIM(RTRIM(CAST(Employer AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT AS Employer,
    NULL AS EmploymentType,
    NULL AS Occupation,
    0 AS Salary,
    NULL AS EmploymentStartDate,
    CASE WHEN GoodBad = 'G' THEN 'Current Borrower' 
         WHEN GoodBad = 'B' THEN 'Fraud Flag' 
         ELSE 'Previous Customer' 
    END AS [Status],
    CAST(SAccCode AS VARCHAR(100)) COLLATE DATABASE_DEFAULT AS AssignedConsultant,
    ISNULL(TRY_CAST(Date_Of_Score AS DATETIME), '2000-01-01') AS LastActiveDate
FROM dbo.data
WHERE ID_No IS NOT NULL 
  AND LEN(LTRIM(RTRIM(CAST(ID_No AS VARCHAR(8000))))) = 13 
  AND LTRIM(RTRIM(CAST(ID_No AS VARCHAR(8000)))) NOT LIKE '%[^0-9]%';

-- 4. Consolidate and insert into dbo.Customers (using ROW_NUMBER to find the most recent/complete record)
WITH RankedStaged AS (
    SELECT *,
           ROW_NUMBER() OVER (PARTITION BY IDNumber ORDER BY LastActiveDate DESC, Salary DESC) AS rn
    FROM #StagedCustomers
)
INSERT INTO dbo.Customers (
    IDNumber, FirstName, Surname, DateOfBirth, Gender, NoOfDependants, MaritalStatus,
    PrimaryCell, SecondaryCell, Email, PhysicalAddress, Town, Province,
    Employer, EmploymentType, Occupation, Salary, EmploymentStartDate, [Status],
    AssignedConsultant, DateCreated, LastUpdated
)
SELECT 
    IDNumber,
    FirstName,
    Surname,
    DateOfBirth,
    Gender,
    NoOfDependants,
    MaritalStatus,
    PrimaryCell,
    SecondaryCell,
    Email,
    PhysicalAddress,
    Town,
    Province,
    Employer,
    EmploymentType,
    Occupation,
    Salary,
    EmploymentStartDate,
    [Status],
    AssignedConsultant,
    GETDATE(),
    GETDATE()
FROM RankedStaged
WHERE rn = 1
  AND IDNumber COLLATE DATABASE_DEFAULT NOT IN (SELECT IDNumber COLLATE DATABASE_DEFAULT FROM dbo.Customers);

-- 5. Backfill relationships in ApplicationData
-- We force both sides of the equal sign to use COLLATE DATABASE_DEFAULT to guarantee collation compatibility.
UPDATE a
SET a.CustomerID = c.CustomerID
FROM dbo.ApplicationData a
JOIN dbo.Customers c ON c.IDNumber COLLATE DATABASE_DEFAULT = LTRIM(RTRIM(CAST(a.Id_number AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT
WHERE a.CustomerID IS NULL;

-- 6. Backfill relationships in data table
UPDATE d
SET d.CustomerID = c.CustomerID
FROM dbo.data d
JOIN dbo.Customers c ON c.IDNumber COLLATE DATABASE_DEFAULT = LTRIM(RTRIM(CAST(d.ID_No AS VARCHAR(8000)))) COLLATE DATABASE_DEFAULT
WHERE d.CustomerID IS NULL;

-- Clean up
DROP TABLE #StagedCustomers;
GO

PRINT 'Data migration successfully completed.';
GO
