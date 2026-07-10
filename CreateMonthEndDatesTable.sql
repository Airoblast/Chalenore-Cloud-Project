IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[MonthEndDates]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[MonthEndDates] (
        [ID] INT IDENTITY(1,1) NOT NULL,
        [MonthName] NVARCHAR(50) NOT NULL,
        [ShortCode] NVARCHAR(20) NOT NULL,
        [DateFrom] DATE NOT NULL,
        [EndDate] DATE NOT NULL,
        CONSTRAINT [PK_MonthEndDates] PRIMARY KEY CLUSTERED ([ID] ASC),
        CONSTRAINT [UQ_MonthEndDates_ShortCode] UNIQUE ([ShortCode])
    );
END

-- Seed the initial row if it's empty
IF NOT EXISTS (SELECT * FROM [dbo].[MonthEndDates] WHERE [ShortCode] = '07-2026')
BEGIN
    INSERT INTO [dbo].[MonthEndDates] ([MonthName], [ShortCode], [DateFrom], [EndDate])
    VALUES ('July', '07-2026', '2026-06-19', '2026-07-20');
END
