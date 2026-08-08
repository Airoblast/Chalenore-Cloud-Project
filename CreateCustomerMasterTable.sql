/* =========================================================
   CreateCustomerMasterTable.sql
   Creates the central Customer Master Record table (dbo.Customers)
   ========================================================= */

IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE object_id = OBJECT_ID(N'dbo.Customers') AND type = 'U')
BEGIN
    CREATE TABLE dbo.Customers
    (
        CustomerID             INT IDENTITY(1,1) NOT NULL
                               CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED,
        IDNumber               VARCHAR(13)       NOT NULL
                               CONSTRAINT UQ_Customers_IDNumber UNIQUE, -- South African ID Number
        FirstName              VARCHAR(100)      NOT NULL,
        Surname                VARCHAR(100)      NOT NULL,
        DateOfBirth            DATE              NULL,
        Gender                 VARCHAR(20)       NULL,
        NoOfDependants         INT               NOT NULL CONSTRAINT DF_Customers_NoOfDependants DEFAULT (0),
        MaritalStatus          VARCHAR(50)       NULL,
        
        PrimaryCell            VARCHAR(25)       NULL,
        SecondaryCell          VARCHAR(25)       NULL,
        Email                  VARCHAR(255)      NULL,
        
        PhysicalAddress        VARCHAR(255)      NULL,
        Town                   VARCHAR(100)      NULL,
        Province               VARCHAR(100)      NULL,
        
        Employer               VARCHAR(150)      NULL,
        EmploymentType         VARCHAR(50)       NULL,
        Occupation             VARCHAR(100)      NULL,
        Salary                 DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Customers_Salary DEFAULT (0.00),
        EmploymentStartDate    DATE              NULL,
        
        [Status]               VARCHAR(50)       NOT NULL CONSTRAINT DF_Customers_Status DEFAULT ('Active Lead'),
                               -- 'Current Borrower' | 'Previous Customer' | 'Active Lead' | 'Do Not Contact' | 'Fraud Flag' | 'Deceased'
        
        PreferredContactMethod VARCHAR(50)       NULL,
        PreferredContactTime   VARCHAR(50)       NULL,
        PreferredLanguage      VARCHAR(50)       NULL,
        
        AssignedConsultant     VARCHAR(100)      NULL,
        DateCreated            DATETIME          NOT NULL CONSTRAINT DF_Customers_DateCreated DEFAULT (GETDATE()),
        LastUpdated            DATETIME          NOT NULL CONSTRAINT DF_Customers_LastUpdated DEFAULT (GETDATE())
    );
END
GO

-- Index on IDNumber for fast unique fetches
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Customers_IDNumber' AND object_id = OBJECT_ID('dbo.Customers'))
    CREATE NONCLUSTERED INDEX IX_Customers_IDNumber
        ON dbo.Customers (IDNumber);
GO

-- Index on Cell phone number for searching/onboarding checks
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Customers_PrimaryCell' AND object_id = OBJECT_ID('dbo.Customers'))
    CREATE NONCLUSTERED INDEX IX_Customers_PrimaryCell
        ON dbo.Customers (PrimaryCell);
GO

-- Index on Surname and FirstName for fuzzy name searching
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Customers_Name' AND object_id = OBJECT_ID('dbo.Customers'))
    CREATE NONCLUSTERED INDEX IX_Customers_Name
        ON dbo.Customers (Surname, FirstName);
GO
