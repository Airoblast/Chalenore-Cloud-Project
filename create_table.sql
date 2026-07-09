-- Create WebsiteLastUpdates table to store extracted website update dates
CREATE TABLE WebsiteLastUpdates (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Url NVARCHAR(1000) NOT NULL,
    LastUpdateDate DATETIME NOT NULL,
    CheckedDate DATETIME DEFAULT GETDATE(),
    RawResponse NVARCHAR(MAX) NULL
);
GO
