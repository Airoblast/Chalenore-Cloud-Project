using Dapper;
using DocumentFormat.OpenXml.ExtendedProperties;
using DocumentFormat.OpenXml.Math;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces;
using HeroHubRest.Interfaces.Experian;
using HeroHubRest.Interfaces.InstallmentBehavior;
using HeroHubRest.Interfaces.Rules;
using HeroHubRest.Interfaces.Users;
using HeroHubRest.Services.Experian;
using Microsoft.AspNetCore.Mvc;
using System.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Console;
using Newtonsoft.Json;
using RestSharp;
using SharedModels.DTO;
using SharedModels.DTO.Amplifin;
using SharedModels.DTO.Dealers;
using SharedModels.DTO.Experian;
using SharedModels.DTO.InstallmentBehavior;
using SharedModels.DTO.Rules;
using SharedModels.Model;
using SharedModels.Modles;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Threading.Tasks;
using static HeroHubRest.Services.ApplicationsService;
using static SkiaSharp.HarfBuzz.SKShaper;
using static System.Net.Mime.MediaTypeNames;
using Signature = SharedModels.Modles.Signature;

namespace HeroHubRest.Services
{
    public class ApplicationsService : IApplicationsInterface
    {
        private readonly IConfiguration _configuration;
        private readonly IServiceProvider _serviceProvider; // Inject Provider to break the cycle
        private ICreditCalculationInterface _creditCalculationInterface;

        private readonly clsDatabase _db;
        private readonly clsDatabase _clsDatabase;


        public ApplicationsService(IConfiguration configuration, IServiceProvider serviceProvider, clsDatabase db, ICreditCalculationInterface creditCalculationInterface)
        {
            _configuration = configuration;
            _serviceProvider = serviceProvider;
            _db = db;
            _clsDatabase = db;
            _creditCalculationInterface = creditCalculationInterface;
        }
        public async Task<List<string>> getSuburbs()
        {

            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
Select Suburb from postalcodes Order by Suburb
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }
            List<string> suburbs = new List<string>();
            foreach (DataRow row in dt.Rows)
            {
                suburbs.Add(row[0].ToString());
            }

            return suburbs;
        }

        public async Task<List<dto_SuburbCity>> getSuburbsFull()
        {

            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
Select Suburb, City, PostalCode from postalcodes Order by Suburb
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }
            List<dto_SuburbCity> suburbs = new List<dto_SuburbCity>();
            foreach (DataRow row in dt.Rows)
            {
                dto_SuburbCity _data = new dto_SuburbCity();
                _data.Suburb = row[0].ToString();
                _data.PostalCode = row[2].ToString();
                _data.City = row[1].ToString();
                suburbs.Add(_data);
            }

            return suburbs;
        }
        public async Task<List<string>> getCitys(string Suburb)
        {

            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
Select City from postalcodes Where (Suburb = '" + Suburb + @"') Order by Suburb
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }
            List<string> suburbs = new List<string>();
            foreach (DataRow row in dt.Rows)
            {
                suburbs.Add(row[0].ToString());
            }

            return suburbs;
        }
        public async Task<List<string>> getPostalCode(string Suburb)
        {

            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
Select PostalCode from postalcodes Where (Suburb = '" + Suburb + @"') Order by Suburb
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }
            List<string> suburbs = new List<string>();
            foreach (DataRow row in dt.Rows)
            {
                suburbs.Add(row[0].ToString());
            }

            return suburbs;
        }


        // In HeroHubRest.Services/ApplicationsService.cs

        public async Task<dto_ApplicationsHomeScreenStats> getHomeScreen(string UserID)
        {
            // 1. Calculate the Financial Month Range (20th to 19th)
            DateTime now = DateTime.Now;
            DateTime finStart;
            DateTime finEnd;

            if (now.Day >= 22)
            {
                // Cycle: 20th of this month to 19th of next month
                finStart = new DateTime(now.Year, now.Month, 22);
                finEnd = finStart.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);
            }
            else
            {
                // Cycle: 20th of last month to 19th of this month
                finStart = new DateTime(now.Year, now.Month, 22).AddMonths(-1);
                finEnd = new DateTime(now.Year, now.Month, 21).AddHours(23).AddMinutes(59).AddSeconds(59);
            }

            // 2. Define the 30-day cutoff for historical cleanup
            DateTime cutoff30Days = now.AddDays(-30);

            // 3. SQL Query using the Recursive Hierarchy Bridge
            string ssql = @"WITH NormalizedPWords AS (
    -- Resolve the Dealer_code to ID bridge once
    SELECT 
        ID, 
        Role,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode
    FROM dbo.PWords
),

RecursiveUserHierarchy AS (
    -- Find all descendants of the logged-in user
    SELECT ID AS UserID, Role, 1 AS Level
    FROM NormalizedPWords
    WHERE ID = @UserID -- Changed from hardcoded 'U0000247' to match the working query format

    UNION ALL

    SELECT uh.ChildID, child.Role, ruh.Level + 1
    FROM dbo.UserHierarchy uh
    INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
    INNER JOIN NormalizedPWords child ON uh.ChildID = child.ID
)

SELECT 
    COUNT(ad.ApplicationID) as TotalApplications, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN ISNULL(ad.FinalLoanAmount, 0) ELSE 0 END) as loan_amount, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN 1 ELSE 0 END) as Approved, 
    SUM(CASE WHEN ad.Appr_Decl IS NULL THEN 1 ELSE 0 END) as Inprogress, 
    SUM(CASE WHEN ad.Appr_Decl = 'C' THEN 1 ELSE 0 END) as Cancelled, 
    SUM(CASE WHEN ad.Appr_Decl = 'D' THEN 1 ELSE 0 END) as Declined
FROM [dbo].[ApplicationData] ad

-- Efficiently link to the Owner/Representative
LEFT JOIN NormalizedPWords startingUser 
    ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode

-- Admin/Support check
CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer

WHERE 
    ad.Firstname1 <> 'Test' 
    AND ad.MonthEnd IS NULL
    AND (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0)
    AND (
        viewer.Role IN ('Admin', 'Support')
        OR EXISTS (
            SELECT 1 FROM RecursiveUserHierarchy ruh 
            WHERE ruh.UserID = startingUser.ID
        )
    );";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var result = await connection.QueryFirstOrDefaultAsync<dynamic>(ssql, new
                {
                    UserID = UserID,
                    FinStart = finStart,
                    FinEnd = finEnd,
                    Cutoff30 = cutoff30Days
                });

                if (result == null) return new dto_ApplicationsHomeScreenStats();

                return new dto_ApplicationsHomeScreenStats
                {
                    Approved = (int)result.Approved,
                    Cancled = (int)result.Cancelled,
                    Declined = (int)result.Declined,
                    InProgress = (int)result.Inprogress,
                    TotalApplications = (int)result.TotalApplications,
                    TotalValue = (decimal)result.loan_amount
                };
            }
        }

        public async Task<dto_ApplicationsHomeScreenStats> getHomeScreenPreviousMonth(string UserID, string? monthEnd = null)
        {
            // 1. Calculate the Financial Month Range (20th to 19th)
            DateTime now = DateTime.Now;
            DateTime finStart;
            DateTime finEnd;
            string prevMonth = monthEnd;

            if (string.IsNullOrEmpty(prevMonth))
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    prevMonth = await connection.QueryFirstOrDefaultAsync<string>(
                        "SELECT MAX(MonthEnd) FROM [dbo].[ApplicationData] WHERE MonthEnd IS NOT NULL"
                    );
                }

                if (string.IsNullOrEmpty(prevMonth))
                {
                    if (now.Day >= 22)
                    {
                        prevMonth = now.ToString("MM-yyyy");
                    }
                    else
                    {
                        DateTime previous = now.AddMonths(-1);
                        prevMonth = previous.ToString("MM-yyyy");
                    }
                }
            }

            if (now.Day >= 22)
            {
                // Cycle: 20th of this month to 19th of next month
                finStart = new DateTime(now.Year, now.Month, 22).AddMonths(-1);
                finEnd = finStart.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);

            }
            else
            {
                DateTime previous = now.AddMonths(-1);
                finStart = new DateTime(now.Year, now.Month, 22).AddMonths(-1);
                finEnd = new DateTime(now.Year, now.Month, 21).AddHours(23).AddMinutes(59).AddSeconds(59);
            }


            // 2. Define the 30-day cutoff for historical cleanup
            DateTime cutoff30Days = now.AddDays(-30);

            // 3. SQL Query using the Recursive Hierarchy Bridge
            string ssql = @"WITH NormalizedPWords AS (
    -- Resolve the Dealer_code to ID bridge once
    SELECT 
        ID, 
        Role,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode
    FROM dbo.PWords
),

RecursiveUserHierarchy AS (
    -- Find all descendants of the logged-in user
    SELECT ID AS UserID, Role, 1 AS Level
    FROM NormalizedPWords
    WHERE ID = @UserID

    UNION ALL

    SELECT uh.ChildID, child.Role, ruh.Level + 1
    FROM dbo.UserHierarchy uh
    INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
    INNER JOIN NormalizedPWords child ON uh.ChildID = child.ID
)

-- Use a Common Table Expression instead of a Temp Table if the dataset is medium-sized
-- This is often faster as it stays in memory
SELECT 
    COUNT(ad.ApplicationID) as TotalApplications, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN ISNULL(ad.FinalLoanAmount, 0) ELSE 0 END) as loan_amount, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN 1 ELSE 0 END) as Approved, 
    SUM(CASE WHEN ad.Appr_Decl IS NULL THEN 1 ELSE 0 END) as Inprogress, 
    SUM(CASE WHEN ad.Appr_Decl = 'C' THEN 1 ELSE 0 END) as Cancelled, 
    SUM(CASE WHEN ad.Appr_Decl = 'D' THEN 1 ELSE 0 END) as Declined
FROM [dbo].[ApplicationData] ad

-- Efficiently link to the Owner/Representative
LEFT JOIN NormalizedPWords startingUser 
    ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode

-- Admin/Support check
CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer

WHERE 
    ad.Firstname1 <> 'Test' 
    AND (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0)
    AND (
        viewer.Role IN ('Admin', 'Support')
        OR startingUser.ID IN (SELECT UserID FROM RecursiveUserHierarchy) 
    )
    AND ad.MonthEnd = @PrevMonth;";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var result = await connection.QueryFirstOrDefaultAsync<dynamic>(ssql, new
                {
                    UserID = UserID,
                    PrevMonth = prevMonth, // Added this
                    FinStart = finStart,
                    FinEnd = finEnd
                });

                if (result == null) return new dto_ApplicationsHomeScreenStats();

                return new dto_ApplicationsHomeScreenStats
                {
                    Approved = (int)result.Approved,
                    Cancled = (int)result.Cancelled,
                    Declined = (int)result.Declined,
                    InProgress = (int)result.Inprogress,
                    TotalApplications = (int)result.TotalApplications,
                    TotalValue = (decimal)result.loan_amount
                };
            }
        }

        public async Task<dto_ApplicationsHomeScreenStats> getHomeScreenNoMonthEnd(string UserID)
        {
            // 1. Calculate the Financial Month Range (20th to 19th)
            DateTime now = DateTime.Now;
            DateTime finStart;
            DateTime finEnd;

            if (now.Day >= 22)
            {
                // Cycle: 20th of this month to 19th of next month
                finStart = new DateTime(now.Year, now.Month, 22);
                finEnd = finStart.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);
            }
            else
            {
                // Cycle: 20th of last month to 19th of this month
                finStart = new DateTime(now.Year, now.Month, 22).AddMonths(-1);
                finEnd = new DateTime(now.Year, now.Month, 21).AddHours(23).AddMinutes(59).AddSeconds(59);
            }

            // 2. Define the 30-day cutoff for historical cleanup
            DateTime cutoff30Days = now.AddDays(-30);

            // 3. SQL Query using the Recursive Hierarchy Bridge
            string ssql = @"
    WITH RecursiveUserHierarchy AS (
        -- Base case: The logged-in user
        SELECT 
            ID AS UserID, 
            Role,
            1 AS Level
        FROM dbo.PWords
        WHERE ID = @UserID

        UNION ALL

        -- Recursive case: Find all children (descendants)
        SELECT 
            uh.ChildID AS UserID, 
            child.Role,
            ruh.Level + 1 AS Level
        FROM dbo.UserHierarchy uh
        INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
        INNER JOIN dbo.PWords child ON uh.ChildID = child.ID
    )
    SELECT 
        ad.ApplicationID,
        -- Monetary value only for Approved deals
        CASE WHEN ad.Appr_Decl = 'A' THEN ISNULL(ad.FinalLoanAmount, 0) ELSE 0 END as [LoanValue], 
        
        -- Status Flags
        CASE WHEN ad.Appr_Decl IS NULL THEN 1 ELSE 0 END AS 'Inprogress', 
        CASE WHEN ad.Appr_Decl = 'A' THEN 1 ELSE 0 END AS 'Approved', 
        CASE WHEN ad.Appr_Decl = 'C' THEN 1 ELSE 0 END AS 'Cancelled', 
        CASE WHEN ad.Appr_Decl = 'D' THEN 1 ELSE 0 END AS 'Declined'
    INTO #FilteredStats
    FROM [dbo].[ApplicationData] ad

    -- Mirroring the bridge logic from GetInProgressApplicationsAsync
    LEFT JOIN [dbo].[PWords] startingUser 
        ON CAST(ad.Dealer_code AS VARCHAR(50)) IN (
            CAST(startingUser.ConsultentID AS VARCHAR(50)), 
            CAST(startingUser.DealerID AS VARCHAR(50)), 
            CAST(startingUser.RepID AS VARCHAR(50))
        )

    -- Role check for Admin/Support bypass
    CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer

    WHERE 
        ad.Firstname1 <> 'Test' AND 
        (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0) AND
        (
            -- Mirror Hierarchy Security
            viewer.Role IN ('Admin', 'Support')
            OR startingUser.ID IN (SELECT UserID FROM RecursiveUserHierarchy) 
        )
        AND (
            -- Mirror Visibility Rules
            ad.Appr_Decl IS NULL -- Always show In-Progress
            OR (ad.Appr_Decl = 'A' AND ad.ApprovedDatetime >= @FinStart AND ad.ApprovedDatetime <= @FinEnd) -- Approved Financial Month
            OR (ad.Appr_Decl IN ('D', 'C') AND ad.DateApplyed >= @Cutoff30) -- Declined/Cancelled last 30 days
        )

    -- Aggregate totals for the Dashboard
    SELECT 
        COUNT(ApplicationID) as TotalApplications, 
        ISNULL(SUM([LoanValue]), 0) as loan_amount, 
        ISNULL(SUM(Approved), 0) as Approved, 
        ISNULL(SUM(Inprogress), 0) as Inprogress, 
        ISNULL(SUM(Cancelled), 0) as Cancelled, 
        ISNULL(SUM(Declined), 0) as Declined
    FROM #FilteredStats

    DROP TABLE #FilteredStats";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var result = await connection.QueryFirstOrDefaultAsync<dynamic>(ssql, new
                {
                    UserID = UserID,
                    FinStart = finStart,
                    FinEnd = finEnd,
                    Cutoff30 = cutoff30Days
                });

                if (result == null) return new dto_ApplicationsHomeScreenStats();

                return new dto_ApplicationsHomeScreenStats
                {
                    Approved = (int)result.Approved,
                    Cancled = (int)result.Cancelled,
                    Declined = (int)result.Declined,
                    InProgress = (int)result.Inprogress,
                    TotalApplications = (int)result.TotalApplications,
                    TotalValue = (decimal)result.loan_amount
                };
            }
        }

        public Task<dto_ApplicationsHomeScreenStats> getHomeScreen1(string UserID)
        {
            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @" SELECT 
    ad.ApplicationID,
    d.SalesRep,
    ad.Dealer_code,
    ad.Firstname1 + ' ' + ad.Surname AS ClientName,
    ad.DateApplyed,
    ad.DealTotalValue as dtv,
    ad.Appr_Decl,
    ad.AgreedInstallment,
    ad.FinalInstallment,
    CASE WHEN ad.Appr_Decl = 'A' THEN ad.FinalLoanAmount ELSE 0 END AS [DealTotalValue], 
    CASE WHEN ad.Appr_Decl IS NULL THEN 1 ELSE 0 END AS 'Inprogress', 
    ad.Reason, 
    CASE WHEN ad.Appr_Decl = 'A' THEN 1 ELSE 0 END AS 'Approved', 
    CASE WHEN ad.Appr_Decl = 'C' THEN 1 ELSE 0 END AS 'Cancled', 
    CASE WHEN ad.Appr_Decl = 'D' THEN 1 ELSE 0 END AS 'Declined',
    CASE WHEN ad.CustomerSig IS NULL THEN NULL ELSE 'True' END AS CustomerSig,
    CAST(ISNULL(fe.Error, 0) AS BIT) AS UploadedDocsError,
    fe.ErrorMessage AS UploadedDocsErrorNote,
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,
    CASE WHEN ad.EmployerName IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ar.Status AS AffordabilityStatus,
    (SELECT COUNT(DISTINCT DocumentType) 
     FROM ApplicationFiles af 
     WHERE af.ApplicationID = ad.ApplicationID 
     AND af.IsDeleted = 0 
     AND af.DocumentType IN ('Bank Statements', 'ID Document', 'Pay Slips / Letter from employer')
    ) AS RequiredDocsCount,
    ad.ApprovedDatetime
into #Data
FROM [dbo].[ApplicationData] ad
LEFT JOIN [dbo].[ApplicationUpdates] au ON ad.ApplicationID = au.ApplicationID
LEFT JOIN [dbo].[AffordabilityReport] ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
LEFT JOIN [dbo].Dealers d ON ad.Dealer_code = d.DealerCode
OUTER APPLY (
    SELECT TOP 1 Error, ErrorMessage 
    FROM ApplicationFiles 
    WHERE ApplicationID = ad.ApplicationID AND IsDeleted = 0 AND Error = 1 
    ORDER BY ID DESC
) fe
CROSS JOIN (SELECT TOP 1 * FROM [dbo].[PWords] WHERE ID = @UserID) viewer

WHERE 
    -- GROUP 1: SECURITY (Who can see what)
    (
        (viewer.DealerID IS NOT NULL AND viewer.DealerID = ad.Dealer_code)
        OR (viewer.RepID IS NOT NULL AND viewer.RepID = d.SalesRep)
        OR (viewer.ConsultentID IS NOT NULL AND viewer.ConsultentID = ad.Dealer_code)
        OR (viewer.Role = 'Admin')
    )
    AND -- This AND ensures that the following date logic is ALWAYS applied
    (
        -- GROUP 2: STATUS & DATE LOGIC (What records are current)
        
        -- A: Show everything currently in progress (NULL or not A/D/C)
        (ad.Appr_Decl IS NULL OR ad.Appr_Decl NOT IN ('A', 'D', 'C'))
        
        OR 
        
        -- B: Approved logic (Only from the 20th of the previous cycle)
        (
            ad.Appr_Decl = 'A' 
            AND CAST(ISNULL(ad.ApprovedDatetime, ad.DateApplyed) AS DATE) >= 
                CASE 
                    WHEN DAY(GETDATE()) >= 20 
                    THEN DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 20)
                    ELSE DATEFROMPARTS(YEAR(DATEADD(MONTH, -1, GETDATE())), MONTH(DATEADD(MONTH, -1, GETDATE())), 20)
                END
        )

        OR

        -- C: Declined/Cancelled (Last 30 days)
        (
            ad.Appr_Decl IN ('D', 'C') 
            AND ad.DateApplyed >= DATEADD(DAY, -30, GETDATE())
        )
    )
ORDER BY ad.DateApplyed DESC


  select Count(ApplicationID) as TotalApplications, SUM([DealTotalValue]) as loan_amount, SUM(Approved) as Approved, SUM(Inprogress) as Inprogress, SUM(Cancled) as Cancled, SUM(Declined) as Declined
from #Data

    drop table #Data
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@UserID", SqlDbType.VarChar).Value = UserID;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }
            List<dto_ApplicationsHomeScreenStats> Stats = new List<dto_ApplicationsHomeScreenStats>();
            foreach (DataRow row in dt.Rows)
            {
                dto_ApplicationsHomeScreenStats _stat = new dto_ApplicationsHomeScreenStats();

                _stat.Approved = Convert.ToInt32(row["Approved"].ToString());
                _stat.Cancled = Convert.ToInt32(row["Cancled"].ToString());
                _stat.Declined = Convert.ToInt32(row["Declined"].ToString());
                _stat.InProgress = Convert.ToInt32(row["Inprogress"].ToString());
                _stat.TotalApplications = Convert.ToInt32(row["TotalApplications"].ToString());
                _stat.TotalValue = Convert.ToDecimal(row["loan_amount"].ToString());
                return Task.FromResult(_stat);
                Stats.Add(_stat);
            }

            return null;
        }

        public async Task<IEnumerable<ApplicationStatusDto>> GetApplicationStatusAsyncOld(string userId)
        {
            //clsDatabase _db = new clsDatabase();
            var sql = @"
            SELECT DISTINCT 
                  loanApplications_internal.firstname1 + ' ' + loanApplications_internal.surname as ClientName,
                  ApplicationDetails.ApplicationID, 
				  CASE WHEN ApplicationUpdates.DateCaptured IS NULL THEN 0 ELSE 1 END AS DateCaptured, 
				  CASE WHEN ApplicationDetails.Appr_Decl = 'A' THEN ApplicationDetails.[DealTotalValue] ELSE loanApplications_internal.loan_amount END AS DealTotalValue, 
                  CASE WHEN ApplicationDetails.Appr_Decl = '' THEN 'Inprogress' 
				  WHEN ApplicationDetails.Appr_Decl = 'A' THEN 'Approved' 
				  WHEN ApplicationDetails.Appr_Decl = 'C' THEN 'Cancelled' 
				  WHEN ApplicationDetails.Appr_Decl = 'D' THEN 'Declined' 
				  ELSE 'Awaiting Update' END AS Status, 
                  ApplicationDetails.Reason, ApplicationUpdates.Notes, 
				  CASE WHEN ApplicationDetails.Appr_Decl = '' AND ApplicationUpdates.[FullyCaptured] IS NULL THEN 'Awaiting Full details' 
				  WHEN ApplicationDetails.Appr_Decl = '' AND ApplicationUpdates.[Documents] IS NULL THEN 'Awaiting Documents' 
				  WHEN ApplicationDetails.Appr_Decl = '' AND ApplicationUpdates.[Affordability] IS NULL THEN 'Processing Affordability' 
				  WHEN ApplicationDetails.Appr_Decl = '' AND ApplicationUpdates.[EmpConf] IS NULL THEN 'Confirming Employment' 
				  WHEN ApplicationDetails.Appr_Decl = '' AND ApplicationUpdates.[Verified] IS NULL THEN 'Verifying' 
				  WHEN ApplicationDetails.Appr_Decl = '' AND ApplicationUpdates.[Authorized] IS NULL THEN 'Authorizing' ELSE '' END AS ApplicationProgress, 
                  loanApplications_internal.entry_date as DateApplyed
FROM        ApplicationDetails INNER JOIN
                  PWords INNER JOIN
                  StoreConsaltance ON PWords.ConsultentID = StoreConsaltance.ConsultantID ON ApplicationDetails.Dealer_ConsultantCode = CAST(StoreConsaltance.DealerID AS Varchar) INNER JOIN
                  loanApplications_internal ON ApplicationDetails.ApplicationID = loanApplications_internal.Ref_No LEFT OUTER JOIN
                  ApplicationUpdates ON ApplicationDetails.ApplicationID = ApplicationUpdates.ApplicationID
WHERE     (PWords.ID = @UserID)
    AND loanApplications_internal.entry_date >= DATEADD(month, -1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 25))
    AND loanApplications_internal.entry_date <= GETDATE();";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var parameters = new { UserID = userId };
                var result = await connection.QueryAsync<ApplicationStatusDto>(sql, parameters);
                return result;
            }
        }

        // In HeroHubRest.Services/ApplicationsService.cs

        public async Task<IEnumerable<ApplicationStatusDto>> GetApplicationStatusAsync(string userId)
        {
            //clsDatabase _db = new clsDatabase();

            // The column name is confirmed as DateApplyed from the provided image.
            const string ApplicationDateColumn = "DateApplyed";

            var sql = $@"WITH RecursiveUserHierarchy AS (
    -- Base case: The logged-in user
    SELECT 
        ID AS UserID, 
        Role,
        1 AS Level
    FROM dbo.PWords
    WHERE ID = @UserID

    UNION ALL

    -- Recursive case: Find all children
    SELECT 
        uh.ChildID AS UserID, 
        child.Role,
        ruh.Level + 1 AS Level
    FROM dbo.UserHierarchy uh
    INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
    INNER JOIN dbo.PWords child ON uh.ChildID = child.ID
),
LatestLog AS (
    -- Find the single most recent log entry for each application
    SELECT
        ApplicationID,
        StepName,
        Status,
        Notes,
        ROW_NUMBER() OVER (PARTITION BY ApplicationID ORDER BY StartDate DESC, LogID DESC) as rn
    FROM dbo.ApplicationProgressLog
)
SELECT 
    ad.Firstname1 + ' ' + ad.Surname AS CLientName,
    ad.ApplicationID, 
    1 AS DateCaptured, 
    ad.DealTotalValue, 
    CASE WHEN ad.Appr_Decl = 'A' THEN 'Approved'
         WHEN ad.Appr_Decl = 'C' THEN 'Cancelled'
         WHEN ad.Appr_Decl = 'D' THEN 'Declined'
         ELSE ISNULL(ll.Status, 'Inprogress') 
    END AS Status,
    ad.Reason, 
    ll.Notes, 
    ISNULL(ll.StepName, 'Awaiting Full Details') AS ApplicationProgress, 
    ad.DateApplyed 
      
FROM dbo.ApplicationData ad

-- 1. Join Latest Log (Existing logic)
LEFT OUTER JOIN LatestLog ll 
    ON ad.ApplicationID = ll.ApplicationID AND ll.rn = 1

-- Check if the viewer is an Admin (to bypass hierarchy if so)
CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer

WHERE 
    (
        viewer.Role IN ('Admin', 'Support')
        OR 
        EXISTS (
            SELECT 1 FROM RecursiveUserHierarchy ruh
            INNER JOIN dbo.PWords startingUser ON CAST(COALESCE(NULLIF(startingUser.RepID, ''), NULLIF(startingUser.DealerID, ''), NULLIF(startingUser.ConsultentID, '')) AS VARCHAR(50)) = CAST(ad.Dealer_code AS VARCHAR(50))
            WHERE ruh.UserID = startingUser.ID
        )
    )

    -- Existing Date Filter (Uncomment if needed)
    -- AND ad.DateApplyed >= DATEADD(month, -1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 25))
    ";


            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var parameters = new { UserID = userId };
                // Dapper automatically maps the results to ApplicationStatusDto
                var result = await connection.QueryAsync<ApplicationStatusDto>(sql, parameters);
                return result;
            }
        }
        public async Task<AdditionalInfoFormDto> GetApplicationDetailsAsync(int applicationId)
        {
            string sql = @"SELECT 
        ApplicationID, isStaffLoan, Surname, Title, Occupation, Permanent_contract, Firstname1, Secondname, Thirdname, Nettsalary, Id_number, 
        Months_employed, Date_of_birth, Owner_tenant, Address1, Address2, Suburb, City, Province, Postcode, 
        Country, Loan_amount, WhatsAppNo, Phone_cell, CustomerEmail, Sex, Marital_status, Spouse_employed, includeSpouse, 
        Marketing_question, Dealer_code, PrevAddress1, PrevAddress2, DebtReviewYes, DebtReviewNo, 
        EmployerName, Site_Company, Phone_work_area_code, Phone_work_number, EmployerAddress1, EmployerAddress2, EmployerAddress3,EmployerPostCode,
        EmployerClockNo, EmployerOcupation, EmployerNetSalery, EmployerHowLongYears, EmployerHowLongMonths, EmployerDepartment, 
        EmployerPayDate, EmployerNameOfSupervisor, EmployerHREmail, SEmployerName1, SEmployerAddress11, 
        SEmployerAddress21, SEmployerClockNo1, SEmployerOcupation1, SEmployerNetSalery1, SEmployerHowLong1, 
        SEmployerDepartment1, SEmployerPayDate1, SEmployerNameOfSupervisor1, SEmployerHREmail1, AdditionalIncome, 
        RelitiveName1, RelitiveRelationship1, RelitiveAddress11, RelitiveAddress12, RelitiveEmployer1, RelitiveHome1, 
        RelitiveWork1, RelitiveName2, RelitiveRelationship2, RelitiveAddress21, RelitiveAddress22, RelitiveEmployer2, 
        RelitiveHome2, RelitiveWork2, Description1, Description2, Description3, Total1, Total2, Total3, 
        BankName, Branch, AccountNo, AccountType, MethodeOfPayment, DebitOrderDate, 
        CustomerSig, SpouseSig, ConsSig, DebitOrderAgree, TandCAgree, PreAgreement, MarketingYes, 
        CustomerSigDate, SpouseSigDate, ConsSigDate, SignedEmailSend, SalesPerson, PopiYes, 
        EntryID, Status, Appr_Decl, Reason, Dealer_ConsultantCode, DealTotalValue,
        PreApproveSurplus, IntrestRate, AgreedInstallment, AgreedTerm, 
        CASE WHEN AgreedLoanAmount IS NULL THEN 0 ELSE AgreedLoanAmount END as AgreedLoanAmount, 
        EmploymentConfirmed, ClientConfirmed, KnownAs, PostalAddress, RentAmount, HowLong, NumberofDependents, 
        SpouseName, SpouseCell, SpouseWorkNo, SpouseIDNo, SpouseEmail, AdditionalIncomeReason, 
        FinalInstallment, FinalTerm, FinalLoanAmount, DoM, FDD, MandateFequincy, MAXLoanAmount,
        DateApplyed, peppip as Peppip, AmplifinEmplyer, AuthNo, EmploymentNotes,
        DateEngaged, ContractStartDate, ContractEndDate, ContractType, DataCapturedDate,
         IsShortTimePending, IsRetrenchmentPending, IsDismissalPending, PayFrequency, PayDayOfWeek, IsQuestionsAsked, ReferrerGuid, AuthForm, CreatedByUserID, PrefAccountID, Extract_Date, ClientconfirmedDateTime, DualMandate
        FROM [dbo].[ApplicationData] WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                var dto = await connection.QueryFirstOrDefaultAsync<AdditionalInfoFormDto>(sql, new { ApplicationID = applicationId });
                return dto;
            }
        }

        public async Task<AdditionalInfoFormDtoWizard> GetApplicationDetailsWizardAsync(int applicationId)
        {
            string sql = @"SELECT        ApplicationData.ApplicationID, ApplicationData.isStaffLoan, ApplicationData.Surname, ApplicationData.Title, ApplicationData.Occupation, ApplicationData.Permanent_contract, ApplicationData.Firstname1, ApplicationData.Secondname, ApplicationData.Thirdname, ApplicationData.Nettsalary, ApplicationData.Id_number, 
                         ApplicationData.Months_employed, ApplicationData.Date_of_birth, ApplicationData.Owner_tenant, ApplicationData.Address1, ApplicationData.Address2, ApplicationData.Suburb, ApplicationData.City, ApplicationData.Province, 
                         ApplicationData.Postcode, ApplicationData.Country, ApplicationData.Loan_amount, ApplicationData.WhatsAppNo, ApplicationData.Phone_cell, ApplicationData.CustomerEmail, ApplicationData.Sex, ApplicationData.Marital_status, 
                         ApplicationData.Spouse_employed, ApplicationData.includeSpouse, ApplicationData.Marketing_question, ApplicationData.Dealer_code, ApplicationData.PrevAddress1, ApplicationData.PrevAddress2, ApplicationData.DebtReviewYes, 
                         ApplicationData.DebtReviewNo, ApplicationData.EmployerName, ApplicationData.Site_Company, ApplicationData.Phone_work_area_code, ApplicationData.Phone_work_number, ApplicationData.EmployerAddress1, ApplicationData.EmployerAddress2, 
                         ApplicationData.EmployerAddress3, ApplicationData.EmployerPostcode, ApplicationData.EmployerClockNo, ApplicationData.EmployerOcupation, ApplicationData.EmployerNetSalery, ApplicationData.EmployerHowLongYears, 
                         ApplicationData.EmployerHowLongMonths, ApplicationData.EmployerDepartment, ApplicationData.EmployerPayDate, ApplicationData.EmployerNameOfSupervisor, ApplicationData.EmployerHREmail, 
                         ApplicationData.SEmployerName1, ApplicationData.SEmployerAddress11, ApplicationData.SEmployerAddress21, ApplicationData.SEmployerClockNo1, ApplicationData.SEmployerOcupation1, 
                         ApplicationData.SEmployerNetSalery1, ApplicationData.SEmployerHowLong1, ApplicationData.SEmployerDepartment1, ApplicationData.SEmployerPayDate1, ApplicationData.SEmployerNameOfSupervisor1, 
                         ApplicationData.SEmployerHREmail1, ApplicationData.AdditionalIncome, ApplicationData.RelitiveName1, ApplicationData.RelitiveRelationship1, ApplicationData.RelitiveAddress11, ApplicationData.RelitiveAddress12, 
                         ApplicationData.RelitiveEmployer1, ApplicationData.RelitiveHome1, ApplicationData.RelitiveWork1, ApplicationData.RelitiveName2, ApplicationData.RelitiveRelationship2, ApplicationData.RelitiveAddress21, 
                         ApplicationData.RelitiveAddress22, ApplicationData.RelitiveEmployer2, ApplicationData.RelitiveHome2, ApplicationData.RelitiveWork2, ApplicationData.Description1, ApplicationData.Description2, ApplicationData.Description3, 
                         ApplicationData.Total1, ApplicationData.Total2, ApplicationData.Total3, ApplicationData.BankName, ApplicationData.Branch, ApplicationData.AccountNo, ApplicationData.AccountType, ApplicationData.MethodeOfPayment, 
                         ApplicationData.DebitOrderDate, ApplicationData.CustomerSig, ApplicationData.SpouseSig, ApplicationData.ConsSig, ApplicationData.DebitOrderAgree, ApplicationData.TandCAgree, ApplicationData.PreAgreement, 
                         ApplicationData.MarketingYes, ApplicationData.CustomerSigDate, ApplicationData.SpouseSigDate, ApplicationData.ConsSigDate, ApplicationData.SignedEmailSend, ApplicationData.SalesPerson, ApplicationData.PopiYes, 
                         ApplicationData.EntryID, ApplicationData.Status, ApplicationData.Appr_Decl, ApplicationData.Reason, ApplicationData.Dealer_ConsultantCode, ApplicationData.DealTotalValue, ApplicationData.PreApproveSurplus, 
                         ApplicationData.IntrestRate, ApplicationData.AgreedInstallment, ApplicationData.AgreedTerm, CASE WHEN AgreedLoanAmount IS NULL THEN 0 ELSE AgreedLoanAmount END AS AgreedLoanAmount, 
                         ApplicationData.EmploymentConfirmed, ApplicationData.ClientConfirmed, ApplicationData.KnownAs, ApplicationData.PostalAddress, ApplicationData.RentAmount, ApplicationData.HowLong, ApplicationData.NumberofDependents, 
                         ApplicationData.SpouseName, ApplicationData.SpouseCell, ApplicationData.SpouseWorkNo, ApplicationData.SpouseIDNo, ApplicationData.SpouseEmail, ApplicationData.AdditionalIncomeReason, 
                         ApplicationData.FinalInstallment, ApplicationData.FinalTerm, ApplicationData.FinalLoanAmount, ApplicationData.DoM, ApplicationData.FDD, ApplicationData.MandateFequincy, ApplicationData.MAXLoanAmount, 
                         ApplicationData.DateApplyed, ApplicationData.peppip AS Peppip, ApplicationData.AmplifinEmplyer, ApplicationData.Authno, ApplicationData.EmploymentNotes, ApplicationData.DateEngaged, ApplicationData.ContractStartDate, 
                         ApplicationData.ContractEndDate, ApplicationData.ContractType, ApplicationData.IsShortTimePending, ApplicationData.IsRetrenchmentPending, ApplicationData.IsDismissalPending, ApplicationData.PayFrequency, ApplicationData.PayDayOfWeek, 
                         ApplicationData.IsQuestionsAsked, ApplicationData.ReferrerGuid, ApplicationData.AuthForm, ApplicationData.ClientconfirmedUserID, ApplicationData.EmplymentconfirmedDateTime, ApplicationData.ClientconfirmedDateTime, 
                         ApplicationData.CreatedByUserID, AffordabilityReport.VettingDateTime, Amplifin_Mandates.DateCreated, EmplymentUser.PName AS EmplymentConfirmationUserID, PWords_1.PName AS ClientconfirmedUserID, 
                         PWords.PName AS CreatedUserID, PWords_2.PName AS VettedByUserId, PrefAccountID, DataCapturedDate, ApplicationData.Extract_Date
FROM            PWords AS PWords_2 RIGHT OUTER JOIN
                         AffordabilityReport ON PWords_2.ID = AffordabilityReport.VettedByUserId RIGHT OUTER JOIN
                         PWords RIGHT OUTER JOIN
                         Amplifin_Mandates ON PWords.ID = Amplifin_Mandates.CreatedUserID RIGHT OUTER JOIN
                         ApplicationData LEFT OUTER JOIN
                         PWords AS PWords_1 ON ApplicationData.ClientconfirmedUserID = PWords_1.ID LEFT OUTER JOIN
                         PWords AS EmplymentUser ON ApplicationData.EmplymentConfirmationUserID = EmplymentUser.ID ON Amplifin_Mandates.ApplicationID = ApplicationData.ApplicationID ON 
                         AffordabilityReport.ApplicationId = ApplicationData.ApplicationID AND AffordabilityReport.Active = 1
WHERE        (ApplicationData.ApplicationID = @ApplicationID)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                var dto = await connection.QueryFirstOrDefaultAsync<AdditionalInfoFormDtoWizard>(sql, new { ApplicationID = applicationId });
                return dto;
            }
        }
        public async Task<AdditionalInfoFormDto> GetApplicationDetailsAsyncOld(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            // Updated SQL to select ALL columns from the new [dbo].[ApplicationData] table
            string sql = @"SELECT 
        ApplicationID, Surname, Occupation, Permanent_contract, Firstname1, Nettsalary, Id_number, 
        Months_employed, Date_of_birth, Owner_tenant, Address1, Address2, Suburb, City, Province, Postcode, 
        Country, Loan_amount, WhatsAppNo, Phone_cell, CustomerEmail, Sex, Marital_status, Spouse_employed, includeSpouse, 
        Marketing_question, Dealer_code, PrevAddress1, PrevAddress2, DebtReviewYes, DebtReviewNo, 
        EmployerName, Phone_work_area_code, Phone_work_number, EmployerAddress1, EmployerAddress2, 
        EmployerClockNo, EmployerOcupation, EmployerNetSalery, EmployerHowLongYears, EmployerHowLongMonths, EmployerDepartment, 
        EmployerPayDate, EmployerNameOfSupervisor, EmployerHREmail, SEmployerName1, SEmployerAddress11, 
        SEmployerAddress21, SEmployerClockNo1, SEmployerOcupation1, SEmployerNetSalery1, SEmployerHowLong1, 
        SEmployerDepartment1, SEmployerPayDate1, SEmployerNameOfSupervisor1, SEmployerHREmail1, AdditionalIncome, 
        RelitiveName1, RelitiveRelationship1, RelitiveAddress11, RelitiveAddress12, RelitiveEmployer1, RelitiveHome1, 
        RelitiveWork1, RelitiveName2, RelitiveRelationship2, RelitiveAddress21, RelitiveAddress22, RelitiveEmployer2, 
        RelitiveHome2, RelitiveWork2, Description1, Description2, Description3, Total1, Total2, Total3, 
        BankName, Branch, AccountNo, AccountType, MethodeOfPayment, DebitOrderDate, 
        CustomerSig, SpouseSig, ConsSig, DebitOrderAgree, TandCAgree, PreAgreement, MarketingYes, 
        CustomerSigDate, SpouseSigDate, ConsSigDate, SignedEmailSend, SalesPerson, PopiYes, 
        EntryID, Status, Appr_Decl, Reason, Dealer_ConsultantCode, DealTotalValue ,
        PreApproveSurplus, IntrestRate, AgreedInstallment, AgreedTerm, case when AgreedLoanAmount is null then 0 else AgreedLoanAmount end as AgreedLoanAmount, EmploymentConfirmed, ClientConfirmed,
        KnownAs, PostalAddress, RentAmount, HowLong, NumberofDependents, SpouseName, SpouseCell, SpouseWorkNo, SpouseIDNo, SpouseEmail, AdditionalIncomeReason, FinalInstallment, FinalTerm, FinalLoanAmount, DoM, FDD, MandateFequincy, MAXLoanAmount,
        DateApplyed, peppip, AmplifinEmplyer, AuthNo,EmploymentNotes
, DateEngaged, ContractStartDate, ContractEndDate, 
IsShortTimePending, IsRetrenchmentPending, IsDismissalPending, PayFrequency, PayDayOfWeek
        FROM [dbo].[ApplicationData] WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var dto = new AdditionalInfoFormDto
                            {
                                // Primary Key / Basic Info
                                ApplicationID = reader.IsDBNull(reader.GetOrdinal("ApplicationID")) ? 0 : (int)reader.GetDecimal(reader.GetOrdinal("ApplicationID")),
                                Authno = reader.IsDBNull(reader.GetOrdinal("Authno")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Authno")),
                                Surname = reader.IsDBNull(reader.GetOrdinal("Surname")) ? null : reader.GetString(reader.GetOrdinal("Surname")),
                                Firstname1 = reader.IsDBNull(reader.GetOrdinal("Firstname1")) ? null : reader.GetString(reader.GetOrdinal("Firstname1")),
                                Id_number = reader.IsDBNull(reader.GetOrdinal("Id_number")) ? null : reader.GetString(reader.GetOrdinal("Id_number")),
                                Phone_cell = reader.IsDBNull(reader.GetOrdinal("Phone_cell")) ? null : reader.GetString(reader.GetOrdinal("Phone_cell")),
                                Dealer_code = reader.IsDBNull(reader.GetOrdinal("Dealer_code")) ? null : reader.GetString(reader.GetOrdinal("Dealer_code")),
                                DealTotalValue = reader.IsDBNull(reader.GetOrdinal("DealTotalValue")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DealTotalValue")),

                                // General Details
                                Occupation = reader.IsDBNull(reader.GetOrdinal("Occupation")) ? null : reader.GetString(reader.GetOrdinal("Occupation")),
                                Permanent_contract = reader.IsDBNull(reader.GetOrdinal("Permanent_contract")) ? null : reader.GetString(reader.GetOrdinal("Permanent_contract")),
                                Nettsalary = reader.IsDBNull(reader.GetOrdinal("Nettsalary")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("Nettsalary")),
                                Months_employed = reader.IsDBNull(reader.GetOrdinal("Months_employed")) ? null : reader.GetString(reader.GetOrdinal("Months_employed")),
                                Date_of_birth = reader.IsDBNull(reader.GetOrdinal("Date_of_birth")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("Date_of_birth")), // Assuming string based on table
                                DateApplyed = reader.IsDBNull(reader.GetOrdinal("DateApplyed")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DateApplyed")), // Assuming string based on table
                                Owner_tenant = reader.IsDBNull(reader.GetOrdinal("Owner_tenant")) ? null : reader.GetString(reader.GetOrdinal("Owner_tenant")),
                                Address1 = reader.IsDBNull(reader.GetOrdinal("Address1")) ? null : reader.GetString(reader.GetOrdinal("Address1")),
                                Address2 = reader.IsDBNull(reader.GetOrdinal("Address2")) ? null : reader.GetString(reader.GetOrdinal("Address2")),
                                Suburb = reader.IsDBNull(reader.GetOrdinal("Suburb")) ? null : reader.GetString(reader.GetOrdinal("Suburb")),
                                City = reader.IsDBNull(reader.GetOrdinal("City")) ? null : reader.GetString(reader.GetOrdinal("City")),
                                Province = reader.IsDBNull(reader.GetOrdinal("Province")) ? null : reader.GetString(reader.GetOrdinal("Province")),
                                Postcode = reader.IsDBNull(reader.GetOrdinal("Postcode")) ? null : reader.GetString(reader.GetOrdinal("Postcode")),
                                Country = reader.IsDBNull(reader.GetOrdinal("Country")) ? null : reader.GetString(reader.GetOrdinal("Country")),
                                Loan_amount = reader.IsDBNull(reader.GetOrdinal("Loan_amount")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("Loan_amount")),
                                WhatsAppNo = reader.IsDBNull(reader.GetOrdinal("WhatsAppNo")) ? null : reader.GetString(reader.GetOrdinal("WhatsAppNo")),
                                CustomerEmail = reader.IsDBNull(reader.GetOrdinal("CustomerEmail")) ? null : reader.GetString(reader.GetOrdinal("CustomerEmail")),
                                Sex = reader.IsDBNull(reader.GetOrdinal("Sex")) ? null : reader.GetString(reader.GetOrdinal("Sex")),
                                Spouse_employed = reader.IsDBNull(reader.GetOrdinal("Spouse_employed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("Spouse_employed")),
                                includeSpouse = reader.IsDBNull(reader.GetOrdinal("includeSpouse")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("includeSpouse")),
                                Marketing_question = reader.IsDBNull(reader.GetOrdinal("Marketing_question")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("Marketing_question")),

                                // Previous Address & Debt Review
                                PrevAddress1 = reader.IsDBNull(reader.GetOrdinal("PrevAddress1")) ? null : reader.GetString(reader.GetOrdinal("PrevAddress1")),
                                PrevAddress2 = reader.IsDBNull(reader.GetOrdinal("PrevAddress2")) ? null : reader.GetString(reader.GetOrdinal("PrevAddress2")),
                                DebtReviewYes = reader.IsDBNull(reader.GetOrdinal("DebtReviewYes")) ? null : reader.GetString(reader.GetOrdinal("DebtReviewYes")),
                                DebtReviewNo = reader.IsDBNull(reader.GetOrdinal("DebtReviewNo")) ? null : reader.GetString(reader.GetOrdinal("DebtReviewNo")),

                                // Employer 1 Fields (Primary)
                                EmployerName = reader.IsDBNull(reader.GetOrdinal("EmployerName")) ? null : reader.GetString(reader.GetOrdinal("EmployerName")),
                                AmplifinEmplyer = reader.IsDBNull(reader.GetOrdinal("AmplifinEmplyer")) ? null : reader.GetString(reader.GetOrdinal("AmplifinEmplyer")),
                                Phone_work_area_code = reader.IsDBNull(reader.GetOrdinal("Phone_work_area_code")) ? null : reader.GetString(reader.GetOrdinal("Phone_work_area_code")),
                                Phone_work_number = reader.IsDBNull(reader.GetOrdinal("Phone_work_number")) ? null : reader.GetString(reader.GetOrdinal("Phone_work_number")),
                                EmployerAddress1 = reader.IsDBNull(reader.GetOrdinal("EmployerAddress1")) ? null : reader.GetString(reader.GetOrdinal("EmployerAddress1")),
                                EmployerAddress2 = reader.IsDBNull(reader.GetOrdinal("EmployerAddress2")) ? null : reader.GetString(reader.GetOrdinal("EmployerAddress2")),
                                EmployerClockNo = reader.IsDBNull(reader.GetOrdinal("EmployerClockNo")) ? null : reader.GetString(reader.GetOrdinal("EmployerClockNo")),
                                EmployerOcupation = reader.IsDBNull(reader.GetOrdinal("EmployerOcupation")) ? null : reader.GetString(reader.GetOrdinal("EmployerOcupation")),
                                EmployerNetSalery = reader.IsDBNull(reader.GetOrdinal("EmployerNetSalery")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("EmployerNetSalery")),
                                EmployerHowLongYears = reader.IsDBNull(reader.GetOrdinal("EmployerHowLongYears")) ? null : reader.GetString(reader.GetOrdinal("EmployerHowLongYears")),
                                EmployerHowLongMonths = reader.IsDBNull(reader.GetOrdinal("EmployerHowLongMonths")) ? null : reader.GetString(reader.GetOrdinal("EmployerHowLongMonths")),
                                EmployerDepartment = reader.IsDBNull(reader.GetOrdinal("EmployerDepartment")) ? null : reader.GetString(reader.GetOrdinal("EmployerDepartment")),
                                EmployerPayDate = reader.IsDBNull(reader.GetOrdinal("EmployerPayDate")) ? null : reader.GetString(reader.GetOrdinal("EmployerPayDate")),
                                EmployerNameOfSupervisor = reader.IsDBNull(reader.GetOrdinal("EmployerNameOfSupervisor")) ? null : reader.GetString(reader.GetOrdinal("EmployerNameOfSupervisor")),
                                EmployerHREmail = reader.IsDBNull(reader.GetOrdinal("EmployerHREmail")) ? null : reader.GetString(reader.GetOrdinal("EmployerHREmail")),

                                // Employer 2 Fields (Spouse/Secondary)
                                SEmployerName1 = reader.IsDBNull(reader.GetOrdinal("SEmployerName1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerName1")),
                                SEmployerAddress11 = reader.IsDBNull(reader.GetOrdinal("SEmployerAddress11")) ? null : reader.GetString(reader.GetOrdinal("SEmployerAddress11")),
                                SEmployerAddress21 = reader.IsDBNull(reader.GetOrdinal("SEmployerAddress21")) ? null : reader.GetString(reader.GetOrdinal("SEmployerAddress21")),
                                SEmployerClockNo1 = reader.IsDBNull(reader.GetOrdinal("SEmployerClockNo1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerClockNo1")),
                                SEmployerOcupation1 = reader.IsDBNull(reader.GetOrdinal("SEmployerOcupation1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerOcupation1")),
                                SEmployerNetSalery1 = reader.IsDBNull(reader.GetOrdinal("SEmployerNetSalery1")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("SEmployerNetSalery1")),
                                SEmployerHowLong1 = reader.IsDBNull(reader.GetOrdinal("SEmployerHowLong1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerHowLong1")),
                                SEmployerDepartment1 = reader.IsDBNull(reader.GetOrdinal("SEmployerDepartment1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerDepartment1")),
                                SEmployerPayDate1 = reader.IsDBNull(reader.GetOrdinal("SEmployerPayDate1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerPayDate1")),
                                SEmployerNameOfSupervisor1 = reader.IsDBNull(reader.GetOrdinal("SEmployerNameOfSupervisor1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerNameOfSupervisor1")),
                                SEmployerHREmail1 = reader.IsDBNull(reader.GetOrdinal("SEmployerHREmail1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerHREmail1")),
                                AdditionalIncome = reader.IsDBNull(reader.GetOrdinal("AdditionalIncome")) ? null : reader.GetString(reader.GetOrdinal("AdditionalIncome")),

                                // Relative 1 Fields
                                RelitiveName1 = reader.IsDBNull(reader.GetOrdinal("RelitiveName1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveName1")),
                                RelitiveRelationship1 = reader.IsDBNull(reader.GetOrdinal("RelitiveRelationship1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveRelationship1")),
                                RelitiveAddress11 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress11")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress11")),
                                RelitiveAddress12 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress12")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress12")),
                                RelitiveEmployer1 = reader.IsDBNull(reader.GetOrdinal("RelitiveEmployer1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveEmployer1")),
                                RelitiveHome1 = reader.IsDBNull(reader.GetOrdinal("RelitiveHome1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveHome1")),
                                RelitiveWork1 = reader.IsDBNull(reader.GetOrdinal("RelitiveWork1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveWork1")),

                                // Relative 2 Fields
                                RelitiveName2 = reader.IsDBNull(reader.GetOrdinal("RelitiveName2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveName2")),
                                RelitiveRelationship2 = reader.IsDBNull(reader.GetOrdinal("RelitiveRelationship2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveRelationship2")),
                                RelitiveAddress21 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress21")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress21")),
                                RelitiveAddress22 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress22")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress22")),
                                RelitiveEmployer2 = reader.IsDBNull(reader.GetOrdinal("RelitiveEmployer2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveEmployer2")),
                                RelitiveHome2 = reader.IsDBNull(reader.GetOrdinal("RelitiveHome2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveHome2")),
                                RelitiveWork2 = reader.IsDBNull(reader.GetOrdinal("RelitiveWork2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveWork2")),

                                // Loan Details
                                Description1 = reader.IsDBNull(reader.GetOrdinal("Description1")) ? null : reader.GetString(reader.GetOrdinal("Description1")),
                                Description2 = reader.IsDBNull(reader.GetOrdinal("Description2")) ? null : reader.GetString(reader.GetOrdinal("Description2")),
                                Description3 = reader.IsDBNull(reader.GetOrdinal("Description3")) ? null : reader.GetString(reader.GetOrdinal("Description3")),
                                Total1 = reader.IsDBNull(reader.GetOrdinal("Total1")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total1")),
                                Total2 = reader.IsDBNull(reader.GetOrdinal("Total2")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total2")),
                                Total3 = reader.IsDBNull(reader.GetOrdinal("Total3")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total3")),

                                // Bank Details
                                BankName = reader.IsDBNull(reader.GetOrdinal("BankName")) ? null : reader.GetString(reader.GetOrdinal("BankName")),
                                Branch = reader.IsDBNull(reader.GetOrdinal("Branch")) ? null : reader.GetString(reader.GetOrdinal("Branch")),
                                AccountNo = reader.IsDBNull(reader.GetOrdinal("AccountNo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AccountNo")),
                                AccountType = reader.IsDBNull(reader.GetOrdinal("AccountType")) ? null : reader.GetString(reader.GetOrdinal("AccountType")),
                                MethodeOfPayment = reader.IsDBNull(reader.GetOrdinal("MethodeOfPayment")) ? null : reader.GetString(reader.GetOrdinal("MethodeOfPayment")),
                                DebitOrderDate = reader.IsDBNull(reader.GetOrdinal("DebitOrderDate")) ? null : reader.GetString(reader.GetOrdinal("DebitOrderDate")),

                                // Agreement and Signatures (New fields)
                                CustomerSig = reader.IsDBNull(reader.GetOrdinal("CustomerSig")) ? null : reader.GetString(reader.GetOrdinal("CustomerSig")),
                                SpouseSig = reader.IsDBNull(reader.GetOrdinal("SpouseSig")) ? null : reader.GetString(reader.GetOrdinal("SpouseSig")),
                                ConsSig = reader.IsDBNull(reader.GetOrdinal("ConsSig")) ? null : reader.GetString(reader.GetOrdinal("ConsSig")),
                                DebitOrderAgree = reader.IsDBNull(reader.GetOrdinal("DebitOrderAgree")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("DebitOrderAgree")),
                                TandCAgree = reader.IsDBNull(reader.GetOrdinal("TandCAgree")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("TandCAgree")),
                                PreAgreement = reader.IsDBNull(reader.GetOrdinal("PreAgreement")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("PreAgreement")),
                                MarketingYes = reader.IsDBNull(reader.GetOrdinal("MarketingYes")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("MarketingYes")),
                                CustomerSigDate = reader.IsDBNull(reader.GetOrdinal("CustomerSigDate")) ? null : reader.GetString(reader.GetOrdinal("CustomerSigDate")),
                                SpouseSigDate = reader.IsDBNull(reader.GetOrdinal("SpouseSigDate")) ? null : reader.GetString(reader.GetOrdinal("SpouseSigDate")),
                                ConsSigDate = reader.IsDBNull(reader.GetOrdinal("ConsSigDate")) ? null : reader.GetString(reader.GetOrdinal("ConsSigDate")),
                                SignedEmailSend = reader.IsDBNull(reader.GetOrdinal("SignedEmailSend")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("SignedEmailSend")),
                                SalesPerson = reader.IsDBNull(reader.GetOrdinal("SalesPerson")) ? null : reader.GetString(reader.GetOrdinal("SalesPerson")),
                                PopiYes = reader.IsDBNull(reader.GetOrdinal("PopiYes")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("PopiYes")),
                                Peppip = reader.IsDBNull(reader.GetOrdinal("peppip")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("peppip")),

                                // System Fields
                                EntryID = reader.IsDBNull(reader.GetOrdinal("EntryID")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("EntryID")),
                                Status = reader.IsDBNull(reader.GetOrdinal("Status")) ? null : reader.GetString(reader.GetOrdinal("Status")),
                                Appr_Decl = reader.IsDBNull(reader.GetOrdinal("Appr_Decl")) ? null : reader.GetString(reader.GetOrdinal("Appr_Decl")),
                                Reason = reader.IsDBNull(reader.GetOrdinal("Reason")) ? null : reader.GetString(reader.GetOrdinal("Reason")),
                                Dealer_ConsultantCode = reader.IsDBNull(reader.GetOrdinal("Dealer_ConsultantCode")) ? null : reader.GetString(reader.GetOrdinal("Dealer_ConsultantCode")),
                                PreApproveSurplus = reader.IsDBNull(reader.GetOrdinal("PreApproveSurplus")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PreApproveSurplus")),
                                IntrestRate = reader.IsDBNull(reader.GetOrdinal("IntrestRate")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("IntrestRate")),
                                AgreedInstallment = reader.IsDBNull(reader.GetOrdinal("AgreedInstallment")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedInstallment")),
                                AgreedTerm = reader.IsDBNull(reader.GetOrdinal("AgreedTerm")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedTerm")),
                                AgreedLoanAmount = reader.IsDBNull(reader.GetOrdinal("AgreedLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedLoanAmount")),
                                EmploymentConfirmed = reader.IsDBNull(reader.GetOrdinal("EmploymentConfirmed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("EmploymentConfirmed")),
                                ClientConfirmed = reader.IsDBNull(reader.GetOrdinal("ClientConfirmed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("ClientConfirmed")),
                                KnownAs = reader.IsDBNull(reader.GetOrdinal("KnownAs")) ? null : reader.GetString(reader.GetOrdinal("KnownAs")),
                                PostalAddress = reader.IsDBNull(reader.GetOrdinal("PostalAddress")) ? null : reader.GetString(reader.GetOrdinal("PostalAddress")),
                                RentAmount = reader.IsDBNull(reader.GetOrdinal("RentAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("RentAmount")),
                                HowLong = reader.IsDBNull(reader.GetOrdinal("HowLong")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("HowLong")),
                                NumberofDependents = reader.IsDBNull(reader.GetOrdinal("NumberofDependents")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("NumberofDependents")),
                                SpouseName = reader.IsDBNull(reader.GetOrdinal("SpouseName")) ? null : reader.GetString(reader.GetOrdinal("SpouseName")),
                                SpouseCell = reader.IsDBNull(reader.GetOrdinal("SpouseCell")) ? null : reader.GetString(reader.GetOrdinal("SpouseCell")),
                                SpouseWorkNo = reader.IsDBNull(reader.GetOrdinal("SpouseWorkNo")) ? null : reader.GetString(reader.GetOrdinal("SpouseWorkNo")),
                                SpouseIDNo = reader.IsDBNull(reader.GetOrdinal("SpouseIDNo")) ? null : reader.GetString(reader.GetOrdinal("SpouseIDNo")),
                                SpouseEmail = reader.IsDBNull(reader.GetOrdinal("SpouseEmail")) ? null : reader.GetString(reader.GetOrdinal("SpouseEmail")),
                                AdditionalIncomeReason = reader.IsDBNull(reader.GetOrdinal("AdditionalIncomeReason")) ? null : reader.GetString(reader.GetOrdinal("AdditionalIncomeReason")),
                                FinalInstallment = reader.IsDBNull(reader.GetOrdinal("FinalInstallment")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalInstallment")),
                                FinalTerm = reader.IsDBNull(reader.GetOrdinal("FinalTerm")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalTerm")),
                                FinalLoanAmount = reader.IsDBNull(reader.GetOrdinal("FinalLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalLoanAmount")),
                                DoM = reader.IsDBNull(reader.GetOrdinal("DoM")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("DoM")),
                                FDD = reader.IsDBNull(reader.GetOrdinal("FDD")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FDD")),
                                MandateFequincy = reader.IsDBNull(reader.GetOrdinal("MandateFequincy")) ? null : reader.GetString(reader.GetOrdinal("MandateFequincy")),
                                MAXLoanAmount = reader.IsDBNull(reader.GetOrdinal("MAXLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("MAXLoanAmount")),
                                EmploymentNotes = reader.IsDBNull(reader.GetOrdinal("EmploymentNotes")) ? null : reader.GetString(reader.GetOrdinal("EmploymentNotes")),

                                DateEngaged = reader.IsDBNull(reader.GetOrdinal("DateEngaged")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DateEngaged")),
                                ContractStartDate = reader.IsDBNull(reader.GetOrdinal("ContractStartDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ContractStartDate")),
                                ContractEndDate = reader.IsDBNull(reader.GetOrdinal("ContractEndDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ContractEndDate")),
                                IsShortTimePending = !reader.IsDBNull(reader.GetOrdinal("IsShortTimePending")) && reader.GetBoolean(reader.GetOrdinal("IsShortTimePending")),
                                IsRetrenchmentPending = !reader.IsDBNull(reader.GetOrdinal("IsRetrenchmentPending")) && reader.GetBoolean(reader.GetOrdinal("IsRetrenchmentPending")),
                                IsDismissalPending = !reader.IsDBNull(reader.GetOrdinal("IsDismissalPending")) && reader.GetBoolean(reader.GetOrdinal("IsDismissalPending")),
                                PayFrequency = reader.IsDBNull(reader.GetOrdinal("PayFrequency")) ? null : reader.GetString(reader.GetOrdinal("PayFrequency")),
                                PayDayOfWeek = reader.IsDBNull(reader.GetOrdinal("PayDayOfWeek")) ? null : reader.GetString(reader.GetOrdinal("PayDayOfWeek"))
                            };
                            return dto;
                        }
                    }
                }
            }
            return null;
        }

        //        public async Task<AdditionalInfoFormDto> GetApplicationDetailsAsync(int applicationId)
        //        {
        //            // Added new fields to the SELECT statement
        //            string sql = @"SELECT 
        //ApplicationID, Surname, Occupation, Permanent_contract, Firstname1, Nettsalary, Id_number, 
        //Months_employed, Date_of_birth, Owner_tenant, Address1, Address2, Suburb, City, Province, Postcode, 
        //Country, Loan_amount, WhatsAppNo, Phone_cell, CustomerEmail, Sex, Marital_status, Spouse_employed, 
        //Marketing_question, Dealer_code, PrevAddress1, PrevAddress2, DebtReviewYes, DebtReviewNo, 
        //EmployerName, Phone_work_area_code, Phone_work_number, EmployerAddress1, EmployerAddress2, 
        //EmployerClockNo, EmployerOcupation, EmployerNetSalery, EmployerHowLongYears, EmployerHowLongMonths, EmployerDepartment, 
        //EmployerPayDate, EmployerNameOfSupervisor, EmployerHREmail, SEmployerName1, SEmployerAddress11, 
        //SEmployerAddress21, SEmployerClockNo1, SEmployerOcupation1, SEmployerNetSalery1, SEmployerHowLong1, 
        //SEmployerDepartment1, SEmployerPayDate1, SEmployerNameOfSupervisor1, SEmployerHREmail1, AdditionalIncome, 
        //RelitiveName1, RelitiveRelationship1, RelitiveAddress11, RelitiveAddress12, RelitiveEmployer1, RelitiveHome1, 
        //RelitiveWork1, RelitiveName2, RelitiveRelationship2, RelitiveAddress21, RelitiveAddress22, RelitiveEmployer2, 
        //RelitiveHome2, RelitiveWork2, Description1, Description2, Description3, Total1, Total2, Total3, 
        //BankName, Branch, AccountNo, AccountType, MethodeOfPayment, DebitOrderDate, 
        //CustomerSig, SpouseSig, ConsSig, DebitOrderAgree, TandCAgree, PreAgreement, MarketingYes, 
        //CustomerSigDate, SpouseSigDate, ConsSigDate, SignedEmailSend, SalesPerson, PopiYes, 
        //EntryID, Status, Appr_Decl, Reason, Dealer_ConsultantCode, DealTotalValue ,
        //PreApproveSurplus, IntrestRate, AgreedInstallment, AgreedTerm, case when AgreedLoanAmount is null then 0 else AgreedLoanAmount end as AgreedLoanAmount, EmploymentConfirmed, ClientConfirmed,
        //KnownAs, PostalAddress, RentAmount, HowLong, NumberofDependents, SpouseName, SpouseCell, SpouseWorkNo, SpouseIDNo, SpouseEmail, AdditionalIncomeReason, FinalInstallment, FinalTerm, FinalLoanAmount, DoM, FDD, MandateFequincy, MAXLoanAmount,
        //DateApplyed, peppip, AmplifinEmplyer, AuthNo, EmploymentNotes,

        //-- NEW FIELDS
        //DateEngaged, ContractStartDate, ContractEndDate, EmploymentType, 
        //IsShortTimePending, IsRetrenchmentPending, IsDismissalPending, PayFrequency, PayDayOfWeek

        //FROM [dbo].[ApplicationData] WHERE ApplicationID = @ApplicationID";

        //            using (var connection = new SqlConnection(_db.ConnectionString()))
        //            {
        //                using (var command = new SqlCommand(sql, connection))
        //                {
        //                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
        //                    await connection.OpenAsync();

        //                    using (var reader = await command.ExecuteReaderAsync())
        //                    {
        //                        if (await reader.ReadAsync())
        //                        {
        //                            var dto = new AdditionalInfoFormDto
        //                            {
        //                                // --- EXISTING MAPPINGS (Unchanged) ---
        //                                ApplicationID = reader.IsDBNull(reader.GetOrdinal("ApplicationID")) ? 0 : (int)reader.GetDecimal(reader.GetOrdinal("ApplicationID")),
        //                                Authno = reader.IsDBNull(reader.GetOrdinal("Authno")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Authno")),
        //                                Surname = reader.IsDBNull(reader.GetOrdinal("Surname")) ? null : reader.GetString(reader.GetOrdinal("Surname")),
        //                                Firstname1 = reader.IsDBNull(reader.GetOrdinal("Firstname1")) ? null : reader.GetString(reader.GetOrdinal("Firstname1")),
        //                                Id_number = reader.IsDBNull(reader.GetOrdinal("Id_number")) ? null : reader.GetString(reader.GetOrdinal("Id_number")),
        //                                Phone_cell = reader.IsDBNull(reader.GetOrdinal("Phone_cell")) ? null : reader.GetString(reader.GetOrdinal("Phone_cell")),
        //                                Dealer_code = reader.IsDBNull(reader.GetOrdinal("Dealer_code")) ? null : reader.GetString(reader.GetOrdinal("Dealer_code")),
        //                                DealTotalValue = reader.IsDBNull(reader.GetOrdinal("DealTotalValue")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DealTotalValue")),
        //                                Occupation = reader.IsDBNull(reader.GetOrdinal("Occupation")) ? null : reader.GetString(reader.GetOrdinal("Occupation")),
        //                                Permanent_contract = reader.IsDBNull(reader.GetOrdinal("Permanent_contract")) ? null : reader.GetString(reader.GetOrdinal("Permanent_contract")),
        //                                Nettsalary = reader.IsDBNull(reader.GetOrdinal("Nettsalary")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("Nettsalary")),
        //                                Months_employed = reader.IsDBNull(reader.GetOrdinal("Months_employed")) ? null : reader.GetString(reader.GetOrdinal("Months_employed")),
        //                                Date_of_birth = reader.IsDBNull(reader.GetOrdinal("Date_of_birth")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("Date_of_birth")),
        //                                DateApplyed = reader.IsDBNull(reader.GetOrdinal("DateApplyed")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DateApplyed")),
        //                                Owner_tenant = reader.IsDBNull(reader.GetOrdinal("Owner_tenant")) ? null : reader.GetString(reader.GetOrdinal("Owner_tenant")),
        //                                Address1 = reader.IsDBNull(reader.GetOrdinal("Address1")) ? null : reader.GetString(reader.GetOrdinal("Address1")),
        //                                Address2 = reader.IsDBNull(reader.GetOrdinal("Address2")) ? null : reader.GetString(reader.GetOrdinal("Address2")),
        //                                Suburb = reader.IsDBNull(reader.GetOrdinal("Suburb")) ? null : reader.GetString(reader.GetOrdinal("Suburb")),
        //                                City = reader.IsDBNull(reader.GetOrdinal("City")) ? null : reader.GetString(reader.GetOrdinal("City")),
        //                                Province = reader.IsDBNull(reader.GetOrdinal("Province")) ? null : reader.GetString(reader.GetOrdinal("Province")),
        //                                Postcode = reader.IsDBNull(reader.GetOrdinal("Postcode")) ? null : reader.GetString(reader.GetOrdinal("Postcode")),
        //                                Country = reader.IsDBNull(reader.GetOrdinal("Country")) ? null : reader.GetString(reader.GetOrdinal("Country")),
        //                                Loan_amount = reader.IsDBNull(reader.GetOrdinal("Loan_amount")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("Loan_amount")),
        //                                WhatsAppNo = reader.IsDBNull(reader.GetOrdinal("WhatsAppNo")) ? null : reader.GetString(reader.GetOrdinal("WhatsAppNo")),
        //                                CustomerEmail = reader.IsDBNull(reader.GetOrdinal("CustomerEmail")) ? null : reader.GetString(reader.GetOrdinal("CustomerEmail")),
        //                                Sex = reader.IsDBNull(reader.GetOrdinal("Sex")) ? null : reader.GetString(reader.GetOrdinal("Sex")),
        //                                Marital_status = reader.IsDBNull(reader.GetOrdinal("Marital_status")) ? null : reader.GetString(reader.GetOrdinal("Marital_status")),
        //                                Spouse_employed = reader.IsDBNull(reader.GetOrdinal("Spouse_employed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("Spouse_employed")),
        //                                Marketing_question = reader.IsDBNull(reader.GetOrdinal("Marketing_question")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("Marketing_question")),
        //                                PrevAddress1 = reader.IsDBNull(reader.GetOrdinal("PrevAddress1")) ? null : reader.GetString(reader.GetOrdinal("PrevAddress1")),
        //                                PrevAddress2 = reader.IsDBNull(reader.GetOrdinal("PrevAddress2")) ? null : reader.GetString(reader.GetOrdinal("PrevAddress2")),
        //                                DebtReviewYes = reader.IsDBNull(reader.GetOrdinal("DebtReviewYes")) ? null : reader.GetString(reader.GetOrdinal("DebtReviewYes")),
        //                                DebtReviewNo = reader.IsDBNull(reader.GetOrdinal("DebtReviewNo")) ? null : reader.GetString(reader.GetOrdinal("DebtReviewNo")),
        //                                EmployerName = reader.IsDBNull(reader.GetOrdinal("EmployerName")) ? null : reader.GetString(reader.GetOrdinal("EmployerName")),
        //                                AmplifinEmplyer = reader.IsDBNull(reader.GetOrdinal("AmplifinEmplyer")) ? null : reader.GetString(reader.GetOrdinal("AmplifinEmplyer")),
        //                                Phone_work_area_code = reader.IsDBNull(reader.GetOrdinal("Phone_work_area_code")) ? null : reader.GetString(reader.GetOrdinal("Phone_work_area_code")),
        //                                Phone_work_number = reader.IsDBNull(reader.GetOrdinal("Phone_work_number")) ? null : reader.GetString(reader.GetOrdinal("Phone_work_number")),
        //                                EmployerAddress1 = reader.IsDBNull(reader.GetOrdinal("EmployerAddress1")) ? null : reader.GetString(reader.GetOrdinal("EmployerAddress1")),
        //                                EmployerAddress2 = reader.IsDBNull(reader.GetOrdinal("EmployerAddress2")) ? null : reader.GetString(reader.GetOrdinal("EmployerAddress2")),
        //                                EmployerClockNo = reader.IsDBNull(reader.GetOrdinal("EmployerClockNo")) ? null : reader.GetString(reader.GetOrdinal("EmployerClockNo")),
        //                                EmployerOcupation = reader.IsDBNull(reader.GetOrdinal("EmployerOcupation")) ? null : reader.GetString(reader.GetOrdinal("EmployerOcupation")),
        //                                EmployerNetSalery = reader.IsDBNull(reader.GetOrdinal("EmployerNetSalery")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("EmployerNetSalery")),
        //                                EmployerHowLongYears = reader.IsDBNull(reader.GetOrdinal("EmployerHowLongYears")) ? null : reader.GetString(reader.GetOrdinal("EmployerHowLongYears")),
        //                                EmployerHowLongMonths = reader.IsDBNull(reader.GetOrdinal("EmployerHowLongMonths")) ? null : reader.GetString(reader.GetOrdinal("EmployerHowLongMonths")),
        //                                EmployerDepartment = reader.IsDBNull(reader.GetOrdinal("EmployerDepartment")) ? null : reader.GetString(reader.GetOrdinal("EmployerDepartment")),
        //                                EmployerPayDate = reader.IsDBNull(reader.GetOrdinal("EmployerPayDate")) ? null : reader.GetString(reader.GetOrdinal("EmployerPayDate")),
        //                                EmployerNameOfSupervisor = reader.IsDBNull(reader.GetOrdinal("EmployerNameOfSupervisor")) ? null : reader.GetString(reader.GetOrdinal("EmployerNameOfSupervisor")),
        //                                EmployerHREmail = reader.IsDBNull(reader.GetOrdinal("EmployerHREmail")) ? null : reader.GetString(reader.GetOrdinal("EmployerHREmail")),
        //                                SEmployerName1 = reader.IsDBNull(reader.GetOrdinal("SEmployerName1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerName1")),
        //                                SEmployerAddress11 = reader.IsDBNull(reader.GetOrdinal("SEmployerAddress11")) ? null : reader.GetString(reader.GetOrdinal("SEmployerAddress11")),
        //                                SEmployerAddress21 = reader.IsDBNull(reader.GetOrdinal("SEmployerAddress21")) ? null : reader.GetString(reader.GetOrdinal("SEmployerAddress21")),
        //                                SEmployerClockNo1 = reader.IsDBNull(reader.GetOrdinal("SEmployerClockNo1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerClockNo1")),
        //                                SEmployerOcupation1 = reader.IsDBNull(reader.GetOrdinal("SEmployerOcupation1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerOcupation1")),
        //                                SEmployerNetSalery1 = reader.IsDBNull(reader.GetOrdinal("SEmployerNetSalery1")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("SEmployerNetSalery1")),
        //                                SEmployerHowLong1 = reader.IsDBNull(reader.GetOrdinal("SEmployerHowLong1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerHowLong1")),
        //                                SEmployerDepartment1 = reader.IsDBNull(reader.GetOrdinal("SEmployerDepartment1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerDepartment1")),
        //                                SEmployerPayDate1 = reader.IsDBNull(reader.GetOrdinal("SEmployerPayDate1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerPayDate1")),
        //                                SEmployerNameOfSupervisor1 = reader.IsDBNull(reader.GetOrdinal("SEmployerNameOfSupervisor1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerNameOfSupervisor1")),
        //                                SEmployerHREmail1 = reader.IsDBNull(reader.GetOrdinal("SEmployerHREmail1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerHREmail1")),
        //                                AdditionalIncome = reader.IsDBNull(reader.GetOrdinal("AdditionalIncome")) ? null : reader.GetString(reader.GetOrdinal("AdditionalIncome")),
        //                                RelitiveName1 = reader.IsDBNull(reader.GetOrdinal("RelitiveName1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveName1")),
        //                                RelitiveRelationship1 = reader.IsDBNull(reader.GetOrdinal("RelitiveRelationship1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveRelationship1")),
        //                                RelitiveAddress11 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress11")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress11")),
        //                                RelitiveAddress12 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress12")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress12")),
        //                                RelitiveEmployer1 = reader.IsDBNull(reader.GetOrdinal("RelitiveEmployer1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveEmployer1")),
        //                                RelitiveHome1 = reader.IsDBNull(reader.GetOrdinal("RelitiveHome1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveHome1")),
        //                                RelitiveWork1 = reader.IsDBNull(reader.GetOrdinal("RelitiveWork1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveWork1")),
        //                                RelitiveName2 = reader.IsDBNull(reader.GetOrdinal("RelitiveName2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveName2")),
        //                                RelitiveRelationship2 = reader.IsDBNull(reader.GetOrdinal("RelitiveRelationship2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveRelationship2")),
        //                                RelitiveAddress21 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress21")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress21")),
        //                                RelitiveAddress22 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress22")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress22")),
        //                                RelitiveEmployer2 = reader.IsDBNull(reader.GetOrdinal("RelitiveEmployer2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveEmployer2")),
        //                                RelitiveHome2 = reader.IsDBNull(reader.GetOrdinal("RelitiveHome2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveHome2")),
        //                                RelitiveWork2 = reader.IsDBNull(reader.GetOrdinal("RelitiveWork2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveWork2")),
        //                                Description1 = reader.IsDBNull(reader.GetOrdinal("Description1")) ? null : reader.GetString(reader.GetOrdinal("Description1")),
        //                                Description2 = reader.IsDBNull(reader.GetOrdinal("Description2")) ? null : reader.GetString(reader.GetOrdinal("Description2")),
        //                                Description3 = reader.IsDBNull(reader.GetOrdinal("Description3")) ? null : reader.GetString(reader.GetOrdinal("Description3")),
        //                                Total1 = reader.IsDBNull(reader.GetOrdinal("Total1")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total1")),
        //                                Total2 = reader.IsDBNull(reader.GetOrdinal("Total2")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total2")),
        //                                Total3 = reader.IsDBNull(reader.GetOrdinal("Total3")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total3")),
        //                                BankName = reader.IsDBNull(reader.GetOrdinal("BankName")) ? null : reader.GetString(reader.GetOrdinal("BankName")),
        //                                Branch = reader.IsDBNull(reader.GetOrdinal("Branch")) ? null : reader.GetString(reader.GetOrdinal("Branch")),
        //                                AccountNo = reader.IsDBNull(reader.GetOrdinal("AccountNo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AccountNo")),
        //                                AccountType = reader.IsDBNull(reader.GetOrdinal("AccountType")) ? null : reader.GetString(reader.GetOrdinal("AccountType")),
        //                                MethodeOfPayment = reader.IsDBNull(reader.GetOrdinal("MethodeOfPayment")) ? null : reader.GetString(reader.GetOrdinal("MethodeOfPayment")),
        //                                DebitOrderDate = reader.IsDBNull(reader.GetOrdinal("DebitOrderDate")) ? null : reader.GetString(reader.GetOrdinal("DebitOrderDate")),
        //                                CustomerSig = reader.IsDBNull(reader.GetOrdinal("CustomerSig")) ? null : reader.GetString(reader.GetOrdinal("CustomerSig")),
        //                                SpouseSig = reader.IsDBNull(reader.GetOrdinal("SpouseSig")) ? null : reader.GetString(reader.GetOrdinal("SpouseSig")),
        //                                ConsSig = reader.IsDBNull(reader.GetOrdinal("ConsSig")) ? null : reader.GetString(reader.GetOrdinal("ConsSig")),
        //                                DebitOrderAgree = reader.IsDBNull(reader.GetOrdinal("DebitOrderAgree")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("DebitOrderAgree")),
        //                                TandCAgree = reader.IsDBNull(reader.GetOrdinal("TandCAgree")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("TandCAgree")),
        //                                PreAgreement = reader.IsDBNull(reader.GetOrdinal("PreAgreement")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("PreAgreement")),
        //                                MarketingYes = reader.IsDBNull(reader.GetOrdinal("MarketingYes")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("MarketingYes")),
        //                                CustomerSigDate = reader.IsDBNull(reader.GetOrdinal("CustomerSigDate")) ? null : reader.GetString(reader.GetOrdinal("CustomerSigDate")),
        //                                SpouseSigDate = reader.IsDBNull(reader.GetOrdinal("SpouseSigDate")) ? null : reader.GetString(reader.GetOrdinal("SpouseSigDate")),
        //                                ConsSigDate = reader.IsDBNull(reader.GetOrdinal("ConsSigDate")) ? null : reader.GetString(reader.GetOrdinal("ConsSigDate")),
        //                                SignedEmailSend = reader.IsDBNull(reader.GetOrdinal("SignedEmailSend")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("SignedEmailSend")),
        //                                SalesPerson = reader.IsDBNull(reader.GetOrdinal("SalesPerson")) ? null : reader.GetString(reader.GetOrdinal("SalesPerson")),
        //                                PopiYes = reader.IsDBNull(reader.GetOrdinal("PopiYes")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("PopiYes")),
        //                                Peppip = reader.IsDBNull(reader.GetOrdinal("peppip")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("peppip")),
        //                                EntryID = reader.IsDBNull(reader.GetOrdinal("EntryID")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("EntryID")),
        //                                Status = reader.IsDBNull(reader.GetOrdinal("Status")) ? null : reader.GetString(reader.GetOrdinal("Status")),
        //                                Appr_Decl = reader.IsDBNull(reader.GetOrdinal("Appr_Decl")) ? null : reader.GetString(reader.GetOrdinal("Appr_Decl")),
        //                                Reason = reader.IsDBNull(reader.GetOrdinal("Reason")) ? null : reader.GetString(reader.GetOrdinal("Reason")),
        //                                Dealer_ConsultantCode = reader.IsDBNull(reader.GetOrdinal("Dealer_ConsultantCode")) ? null : reader.GetString(reader.GetOrdinal("Dealer_ConsultantCode")),
        //                                PreApproveSurplus = reader.IsDBNull(reader.GetOrdinal("PreApproveSurplus")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PreApproveSurplus")),
        //                                IntrestRate = reader.IsDBNull(reader.GetOrdinal("IntrestRate")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("IntrestRate")),
        //                                AgreedInstallment = reader.IsDBNull(reader.GetOrdinal("AgreedInstallment")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedInstallment")),
        //                                AgreedTerm = reader.IsDBNull(reader.GetOrdinal("AgreedTerm")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedTerm")),
        //                                AgreedLoanAmount = reader.IsDBNull(reader.GetOrdinal("AgreedLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedLoanAmount")),
        //                                EmploymentConfirmed = reader.IsDBNull(reader.GetOrdinal("EmploymentConfirmed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("EmploymentConfirmed")),
        //                                ClientConfirmed = reader.IsDBNull(reader.GetOrdinal("ClientConfirmed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("ClientConfirmed")),
        //                                KnownAs = reader.IsDBNull(reader.GetOrdinal("KnownAs")) ? null : reader.GetString(reader.GetOrdinal("KnownAs")),
        //                                PostalAddress = reader.IsDBNull(reader.GetOrdinal("PostalAddress")) ? null : reader.GetString(reader.GetOrdinal("PostalAddress")),
        //                                RentAmount = reader.IsDBNull(reader.GetOrdinal("RentAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("RentAmount")),
        //                                HowLong = reader.IsDBNull(reader.GetOrdinal("HowLong")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("HowLong")),
        //                                NumberofDependents = reader.IsDBNull(reader.GetOrdinal("NumberofDependents")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("NumberofDependents")),
        //                                SpouseName = reader.IsDBNull(reader.GetOrdinal("SpouseName")) ? null : reader.GetString(reader.GetOrdinal("SpouseName")),
        //                                SpouseCell = reader.IsDBNull(reader.GetOrdinal("SpouseCell")) ? null : reader.GetString(reader.GetOrdinal("SpouseCell")),
        //                                SpouseWorkNo = reader.IsDBNull(reader.GetOrdinal("SpouseWorkNo")) ? null : reader.GetString(reader.GetOrdinal("SpouseWorkNo")),
        //                                SpouseIDNo = reader.IsDBNull(reader.GetOrdinal("SpouseIDNo")) ? null : reader.GetString(reader.GetOrdinal("SpouseIDNo")),
        //                                SpouseEmail = reader.IsDBNull(reader.GetOrdinal("SpouseEmail")) ? null : reader.GetString(reader.GetOrdinal("SpouseEmail")),
        //                                AdditionalIncomeReason = reader.IsDBNull(reader.GetOrdinal("AdditionalIncomeReason")) ? null : reader.GetString(reader.GetOrdinal("AdditionalIncomeReason")),
        //                                FinalInstallment = reader.IsDBNull(reader.GetOrdinal("FinalInstallment")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalInstallment")),
        //                                FinalTerm = reader.IsDBNull(reader.GetOrdinal("FinalTerm")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalTerm")),
        //                                FinalLoanAmount = reader.IsDBNull(reader.GetOrdinal("FinalLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalLoanAmount")),
        //                                DoM = reader.IsDBNull(reader.GetOrdinal("DoM")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("DoM")),
        //                                FDD = reader.IsDBNull(reader.GetOrdinal("FDD")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FDD")),
        //                                MandateFequincy = reader.IsDBNull(reader.GetOrdinal("MandateFequincy")) ? null : reader.GetString(reader.GetOrdinal("MandateFequincy")),
        //                                MAXLoanAmount = reader.IsDBNull(reader.GetOrdinal("MAXLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("MAXLoanAmount")),
        //                                EmploymentNotes = reader.IsDBNull(reader.GetOrdinal("EmploymentNotes")) ? null : reader.GetString(reader.GetOrdinal("EmploymentNotes")),

        //                                // --- NEW FIELD MAPPINGS ---
        //                                DateEngaged = reader.IsDBNull(reader.GetOrdinal("DateEngaged")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DateEngaged")),
        //                                ContractStartDate = reader.IsDBNull(reader.GetOrdinal("ContractStartDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ContractStartDate")),
        //                                ContractEndDate = reader.IsDBNull(reader.GetOrdinal("ContractEndDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ContractEndDate")),
        //                                EmploymentType = reader.IsDBNull(reader.GetOrdinal("EmploymentType")) ? null : reader.GetString(reader.GetOrdinal("EmploymentType")),
        //                                IsShortTimePending = !reader.IsDBNull(reader.GetOrdinal("IsShortTimePending")) && reader.GetBoolean(reader.GetOrdinal("IsShortTimePending")),
        //                                IsRetrenchmentPending = !reader.IsDBNull(reader.GetOrdinal("IsRetrenchmentPending")) && reader.GetBoolean(reader.GetOrdinal("IsRetrenchmentPending")),
        //                                IsDismissalPending = !reader.IsDBNull(reader.GetOrdinal("IsDismissalPending")) && reader.GetBoolean(reader.GetOrdinal("IsDismissalPending")),
        //                                PayFrequency = reader.IsDBNull(reader.GetOrdinal("PayFrequency")) ? null : reader.GetString(reader.GetOrdinal("PayFrequency")),
        //                                PayDayOfWeek = reader.IsDBNull(reader.GetOrdinal("PayDayOfWeek")) ? null : reader.GetString(reader.GetOrdinal("PayDayOfWeek"))
        //                            };
        //                            return dto;
        //                        }
        //                    }
        //                }
        //            }
        //            return null;
        //        }

        public async Task<List<AdditionalInfoFormDto>> GetPreviusApplicationDetailsAsync(string Id_number)
        {
            // 1. Initialize the list to hold the results
            var applications = new List<AdditionalInfoFormDto>();

            //clsDatabase _db = new clsDatabase();

            // SQL remains the same
            string sql = @"SELECT 
        ApplicationID, Surname, Occupation, Permanent_contract, Firstname1, Nettsalary, Id_number, 
        Months_employed, Date_of_birth, Owner_tenant, Address1, Address2, Suburb, City, Province, Postcode, 
        Country, Loan_amount, WhatsAppNo, Phone_cell, CustomerEmail, Sex, Marital_status, Spouse_employed, 
        Marketing_question, Dealer_code, PrevAddress1, PrevAddress2, DebtReviewYes, DebtReviewNo, 
        EmployerName, Phone_work_area_code, Phone_work_number, EmployerAddress1, EmployerAddress2, 
        EmployerClockNo, EmployerOcupation, EmployerNetSalery, EmployerHowLongYears, EmployerHowLongMonths, EmployerDepartment, 
        EmployerPayDate, EmployerNameOfSupervisor, EmployerHREmail, SEmployerName1, SEmployerAddress11, 
        SEmployerAddress21, SEmployerClockNo1, SEmployerOcupation1, SEmployerNetSalery1, SEmployerHowLong1, 
        SEmployerDepartment1, SEmployerPayDate1, SEmployerNameOfSupervisor1, SEmployerHREmail1, AdditionalIncome, 
        RelitiveName1, RelitiveRelationship1, RelitiveAddress11, RelitiveAddress12, RelitiveEmployer1, RelitiveHome1, 
        RelitiveWork1, RelitiveName2, RelitiveRelationship2, RelitiveAddress21, RelitiveAddress22, RelitiveEmployer2, 
        RelitiveHome2, RelitiveWork2, Description1, Description2, Description3, Total1, Total2, Total3, 
        BankName, Branch, AccountNo, AccountType, MethodeOfPayment, DebitOrderDate, 
        CustomerSig, SpouseSig, ConsSig, DebitOrderAgree, TandCAgree, PreAgreement, MarketingYes, 
        CustomerSigDate, SpouseSigDate, ConsSigDate, SignedEmailSend, SalesPerson, PopiYes, 
        EntryID, Status, Appr_Decl, Reason, Dealer_ConsultantCode, DealTotalValue,
        PreApproveSurplus, IntrestRate, AgreedInstallment, AgreedTerm, 
        case when AgreedLoanAmount is null then 0 else AgreedLoanAmount end as AgreedLoanAmount, 
        EmploymentConfirmed, ClientConfirmed, KnownAs, PostalAddress, RentAmount, HowLong, NumberofDependents, 
        SpouseName, SpouseCell, SpouseWorkNo, SpouseIDNo, SpouseEmail, AdditionalIncomeReason, FinalInstallment, 
        FinalTerm, FinalLoanAmount, DoM, FDD, MandateFequincy, MAXLoanAmount, DateApplyed
        FROM [dbo].[ApplicationData] WHERE Id_number = @Id_number";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@Id_number", Id_number);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        // 2. Change 'if' to 'while' to loop through all rows found
                        while (await reader.ReadAsync())
                        {
                            var dto = new AdditionalInfoFormDto
                            {
                                // Primary Key / Basic Info
                                ApplicationID = reader.IsDBNull(reader.GetOrdinal("ApplicationID")) ? 0 : (int)reader.GetDecimal(reader.GetOrdinal("ApplicationID")),
                                Surname = reader.IsDBNull(reader.GetOrdinal("Surname")) ? null : reader.GetString(reader.GetOrdinal("Surname")),
                                Firstname1 = reader.IsDBNull(reader.GetOrdinal("Firstname1")) ? null : reader.GetString(reader.GetOrdinal("Firstname1")),
                                Id_number = reader.IsDBNull(reader.GetOrdinal("Id_number")) ? null : reader.GetString(reader.GetOrdinal("Id_number")),
                                Phone_cell = reader.IsDBNull(reader.GetOrdinal("Phone_cell")) ? null : reader.GetString(reader.GetOrdinal("Phone_cell")),
                                Dealer_code = reader.IsDBNull(reader.GetOrdinal("Dealer_code")) ? null : reader.GetString(reader.GetOrdinal("Dealer_code")),
                                DealTotalValue = reader.IsDBNull(reader.GetOrdinal("DealTotalValue")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DealTotalValue")),

                                // General Details
                                Occupation = reader.IsDBNull(reader.GetOrdinal("Occupation")) ? null : reader.GetString(reader.GetOrdinal("Occupation")),
                                Permanent_contract = reader.IsDBNull(reader.GetOrdinal("Permanent_contract")) ? null : reader.GetString(reader.GetOrdinal("Permanent_contract")),
                                Nettsalary = reader.IsDBNull(reader.GetOrdinal("Nettsalary")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("Nettsalary")),
                                Months_employed = reader.IsDBNull(reader.GetOrdinal("Months_employed")) ? null : reader.GetString(reader.GetOrdinal("Months_employed")),
                                Date_of_birth = reader.IsDBNull(reader.GetOrdinal("Date_of_birth")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("Date_of_birth")),
                                Owner_tenant = reader.IsDBNull(reader.GetOrdinal("Owner_tenant")) ? null : reader.GetString(reader.GetOrdinal("Owner_tenant")),
                                Address1 = reader.IsDBNull(reader.GetOrdinal("Address1")) ? null : reader.GetString(reader.GetOrdinal("Address1")),
                                Address2 = reader.IsDBNull(reader.GetOrdinal("Address2")) ? null : reader.GetString(reader.GetOrdinal("Address2")),
                                Suburb = reader.IsDBNull(reader.GetOrdinal("Suburb")) ? null : reader.GetString(reader.GetOrdinal("Suburb")),
                                City = reader.IsDBNull(reader.GetOrdinal("City")) ? null : reader.GetString(reader.GetOrdinal("City")),
                                Province = reader.IsDBNull(reader.GetOrdinal("Province")) ? null : reader.GetString(reader.GetOrdinal("Province")),
                                Postcode = reader.IsDBNull(reader.GetOrdinal("Postcode")) ? null : reader.GetString(reader.GetOrdinal("Postcode")),
                                Country = reader.IsDBNull(reader.GetOrdinal("Country")) ? null : reader.GetString(reader.GetOrdinal("Country")),
                                Loan_amount = reader.IsDBNull(reader.GetOrdinal("Loan_amount")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("Loan_amount")),
                                WhatsAppNo = reader.IsDBNull(reader.GetOrdinal("WhatsAppNo")) ? null : reader.GetString(reader.GetOrdinal("WhatsAppNo")),
                                CustomerEmail = reader.IsDBNull(reader.GetOrdinal("CustomerEmail")) ? null : reader.GetString(reader.GetOrdinal("CustomerEmail")),
                                Sex = reader.IsDBNull(reader.GetOrdinal("Sex")) ? null : reader.GetString(reader.GetOrdinal("Sex")),
                                Marital_status = reader.IsDBNull(reader.GetOrdinal("Marital_status")) ? null : reader.GetString(reader.GetOrdinal("Marital_status")),
                                Spouse_employed = reader.IsDBNull(reader.GetOrdinal("Spouse_employed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("Spouse_employed")),
                                Marketing_question = reader.IsDBNull(reader.GetOrdinal("Marketing_question")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("Marketing_question")),

                                // Previous Address & Debt Review
                                PrevAddress1 = reader.IsDBNull(reader.GetOrdinal("PrevAddress1")) ? null : reader.GetString(reader.GetOrdinal("PrevAddress1")),
                                PrevAddress2 = reader.IsDBNull(reader.GetOrdinal("PrevAddress2")) ? null : reader.GetString(reader.GetOrdinal("PrevAddress2")),
                                DebtReviewYes = reader.IsDBNull(reader.GetOrdinal("DebtReviewYes")) ? null : reader.GetString(reader.GetOrdinal("DebtReviewYes")),
                                DebtReviewNo = reader.IsDBNull(reader.GetOrdinal("DebtReviewNo")) ? null : reader.GetString(reader.GetOrdinal("DebtReviewNo")),

                                // Employer 1 Fields
                                EmployerName = reader.IsDBNull(reader.GetOrdinal("EmployerName")) ? null : reader.GetString(reader.GetOrdinal("EmployerName")),
                                Phone_work_area_code = reader.IsDBNull(reader.GetOrdinal("Phone_work_area_code")) ? null : reader.GetString(reader.GetOrdinal("Phone_work_area_code")),
                                Phone_work_number = reader.IsDBNull(reader.GetOrdinal("Phone_work_number")) ? null : reader.GetString(reader.GetOrdinal("Phone_work_number")),
                                EmployerAddress1 = reader.IsDBNull(reader.GetOrdinal("EmployerAddress1")) ? null : reader.GetString(reader.GetOrdinal("EmployerAddress1")),
                                EmployerAddress2 = reader.IsDBNull(reader.GetOrdinal("EmployerAddress2")) ? null : reader.GetString(reader.GetOrdinal("EmployerAddress2")),
                                EmployerClockNo = reader.IsDBNull(reader.GetOrdinal("EmployerClockNo")) ? null : reader.GetString(reader.GetOrdinal("EmployerClockNo")),
                                EmployerOcupation = reader.IsDBNull(reader.GetOrdinal("EmployerOcupation")) ? null : reader.GetString(reader.GetOrdinal("EmployerOcupation")),
                                EmployerNetSalery = reader.IsDBNull(reader.GetOrdinal("EmployerNetSalery")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("EmployerNetSalery")),
                                EmployerHowLongYears = reader.IsDBNull(reader.GetOrdinal("EmployerHowLongYears")) ? null : reader.GetString(reader.GetOrdinal("EmployerHowLongYears")),
                                EmployerHowLongMonths = reader.IsDBNull(reader.GetOrdinal("EmployerHowLongMonths")) ? null : reader.GetString(reader.GetOrdinal("EmployerHowLongMonths")),
                                EmployerDepartment = reader.IsDBNull(reader.GetOrdinal("EmployerDepartment")) ? null : reader.GetString(reader.GetOrdinal("EmployerDepartment")),
                                EmployerPayDate = reader.IsDBNull(reader.GetOrdinal("EmployerPayDate")) ? null : reader.GetString(reader.GetOrdinal("EmployerPayDate")),
                                EmployerNameOfSupervisor = reader.IsDBNull(reader.GetOrdinal("EmployerNameOfSupervisor")) ? null : reader.GetString(reader.GetOrdinal("EmployerNameOfSupervisor")),
                                EmployerHREmail = reader.IsDBNull(reader.GetOrdinal("EmployerHREmail")) ? null : reader.GetString(reader.GetOrdinal("EmployerHREmail")),

                                // Employer 2 Fields
                                SEmployerName1 = reader.IsDBNull(reader.GetOrdinal("SEmployerName1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerName1")),
                                SEmployerAddress11 = reader.IsDBNull(reader.GetOrdinal("SEmployerAddress11")) ? null : reader.GetString(reader.GetOrdinal("SEmployerAddress11")),
                                SEmployerAddress21 = reader.IsDBNull(reader.GetOrdinal("SEmployerAddress21")) ? null : reader.GetString(reader.GetOrdinal("SEmployerAddress21")),
                                SEmployerClockNo1 = reader.IsDBNull(reader.GetOrdinal("SEmployerClockNo1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerClockNo1")),
                                SEmployerOcupation1 = reader.IsDBNull(reader.GetOrdinal("SEmployerOcupation1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerOcupation1")),
                                SEmployerNetSalery1 = reader.IsDBNull(reader.GetOrdinal("SEmployerNetSalery1")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("SEmployerNetSalery1")),
                                SEmployerHowLong1 = reader.IsDBNull(reader.GetOrdinal("SEmployerHowLong1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerHowLong1")),
                                SEmployerDepartment1 = reader.IsDBNull(reader.GetOrdinal("SEmployerDepartment1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerDepartment1")),
                                SEmployerPayDate1 = reader.IsDBNull(reader.GetOrdinal("SEmployerPayDate1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerPayDate1")),
                                SEmployerNameOfSupervisor1 = reader.IsDBNull(reader.GetOrdinal("SEmployerNameOfSupervisor1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerNameOfSupervisor1")),
                                SEmployerHREmail1 = reader.IsDBNull(reader.GetOrdinal("SEmployerHREmail1")) ? null : reader.GetString(reader.GetOrdinal("SEmployerHREmail1")),
                                AdditionalIncome = reader.IsDBNull(reader.GetOrdinal("AdditionalIncome")) ? null : reader.GetString(reader.GetOrdinal("AdditionalIncome")),

                                // Relative 1 Fields
                                RelitiveName1 = reader.IsDBNull(reader.GetOrdinal("RelitiveName1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveName1")),
                                RelitiveRelationship1 = reader.IsDBNull(reader.GetOrdinal("RelitiveRelationship1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveRelationship1")),
                                RelitiveAddress11 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress11")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress11")),
                                RelitiveAddress12 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress12")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress12")),
                                RelitiveEmployer1 = reader.IsDBNull(reader.GetOrdinal("RelitiveEmployer1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveEmployer1")),
                                RelitiveHome1 = reader.IsDBNull(reader.GetOrdinal("RelitiveHome1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveHome1")),
                                RelitiveWork1 = reader.IsDBNull(reader.GetOrdinal("RelitiveWork1")) ? null : reader.GetString(reader.GetOrdinal("RelitiveWork1")),

                                // Relative 2 Fields
                                RelitiveName2 = reader.IsDBNull(reader.GetOrdinal("RelitiveName2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveName2")),
                                RelitiveRelationship2 = reader.IsDBNull(reader.GetOrdinal("RelitiveRelationship2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveRelationship2")),
                                RelitiveAddress21 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress21")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress21")),
                                RelitiveAddress22 = reader.IsDBNull(reader.GetOrdinal("RelitiveAddress22")) ? null : reader.GetString(reader.GetOrdinal("RelitiveAddress22")),
                                RelitiveEmployer2 = reader.IsDBNull(reader.GetOrdinal("RelitiveEmployer2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveEmployer2")),
                                RelitiveHome2 = reader.IsDBNull(reader.GetOrdinal("RelitiveHome2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveHome2")),
                                RelitiveWork2 = reader.IsDBNull(reader.GetOrdinal("RelitiveWork2")) ? null : reader.GetString(reader.GetOrdinal("RelitiveWork2")),

                                // Loan Details
                                Description1 = reader.IsDBNull(reader.GetOrdinal("Description1")) ? null : reader.GetString(reader.GetOrdinal("Description1")),
                                Description2 = reader.IsDBNull(reader.GetOrdinal("Description2")) ? null : reader.GetString(reader.GetOrdinal("Description2")),
                                Description3 = reader.IsDBNull(reader.GetOrdinal("Description3")) ? null : reader.GetString(reader.GetOrdinal("Description3")),
                                Total1 = reader.IsDBNull(reader.GetOrdinal("Total1")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total1")),
                                Total2 = reader.IsDBNull(reader.GetOrdinal("Total2")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total2")),
                                Total3 = reader.IsDBNull(reader.GetOrdinal("Total3")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("Total3")),

                                // Bank Details
                                BankName = reader.IsDBNull(reader.GetOrdinal("BankName")) ? null : reader.GetString(reader.GetOrdinal("BankName")),
                                Branch = reader.IsDBNull(reader.GetOrdinal("Branch")) ? null : reader.GetString(reader.GetOrdinal("Branch")),
                                AccountNo = reader.IsDBNull(reader.GetOrdinal("AccountNo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AccountNo")),
                                AccountType = reader.IsDBNull(reader.GetOrdinal("AccountType")) ? null : reader.GetString(reader.GetOrdinal("AccountType")),
                                MethodeOfPayment = reader.IsDBNull(reader.GetOrdinal("MethodeOfPayment")) ? null : reader.GetString(reader.GetOrdinal("MethodeOfPayment")),
                                DebitOrderDate = reader.IsDBNull(reader.GetOrdinal("DebitOrderDate")) ? null : reader.GetString(reader.GetOrdinal("DebitOrderDate")),

                                // Agreement and Signatures
                                CustomerSig = reader.IsDBNull(reader.GetOrdinal("CustomerSig")) ? null : reader.GetString(reader.GetOrdinal("CustomerSig")),
                                SpouseSig = reader.IsDBNull(reader.GetOrdinal("SpouseSig")) ? null : reader.GetString(reader.GetOrdinal("SpouseSig")),
                                ConsSig = reader.IsDBNull(reader.GetOrdinal("ConsSig")) ? null : reader.GetString(reader.GetOrdinal("ConsSig")),
                                DebitOrderAgree = reader.IsDBNull(reader.GetOrdinal("DebitOrderAgree")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("DebitOrderAgree")),
                                TandCAgree = reader.IsDBNull(reader.GetOrdinal("TandCAgree")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("TandCAgree")),
                                PreAgreement = reader.IsDBNull(reader.GetOrdinal("PreAgreement")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("PreAgreement")),
                                MarketingYes = reader.IsDBNull(reader.GetOrdinal("MarketingYes")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("MarketingYes")),
                                CustomerSigDate = reader.IsDBNull(reader.GetOrdinal("CustomerSigDate")) ? null : reader.GetString(reader.GetOrdinal("CustomerSigDate")),
                                SpouseSigDate = reader.IsDBNull(reader.GetOrdinal("SpouseSigDate")) ? null : reader.GetString(reader.GetOrdinal("SpouseSigDate")),
                                ConsSigDate = reader.IsDBNull(reader.GetOrdinal("ConsSigDate")) ? null : reader.GetString(reader.GetOrdinal("ConsSigDate")),
                                SignedEmailSend = reader.IsDBNull(reader.GetOrdinal("SignedEmailSend")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("SignedEmailSend")),
                                SalesPerson = reader.IsDBNull(reader.GetOrdinal("SalesPerson")) ? null : reader.GetString(reader.GetOrdinal("SalesPerson")),
                                PopiYes = reader.IsDBNull(reader.GetOrdinal("PopiYes")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("PopiYes")),

                                // System Fields
                                EntryID = reader.IsDBNull(reader.GetOrdinal("EntryID")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("EntryID")),
                                Status = reader.IsDBNull(reader.GetOrdinal("Status")) ? null : reader.GetString(reader.GetOrdinal("Status")),
                                Appr_Decl = reader.IsDBNull(reader.GetOrdinal("Appr_Decl")) ? null : reader.GetString(reader.GetOrdinal("Appr_Decl")),
                                Reason = reader.IsDBNull(reader.GetOrdinal("Reason")) ? null : reader.GetString(reader.GetOrdinal("Reason")),
                                Dealer_ConsultantCode = reader.IsDBNull(reader.GetOrdinal("Dealer_ConsultantCode")) ? null : reader.GetString(reader.GetOrdinal("Dealer_ConsultantCode")),
                                PreApproveSurplus = reader.IsDBNull(reader.GetOrdinal("PreApproveSurplus")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PreApproveSurplus")),
                                IntrestRate = reader.IsDBNull(reader.GetOrdinal("IntrestRate")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("IntrestRate")),
                                AgreedInstallment = reader.IsDBNull(reader.GetOrdinal("AgreedInstallment")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedInstallment")),
                                AgreedTerm = reader.IsDBNull(reader.GetOrdinal("AgreedTerm")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedTerm")),
                                AgreedLoanAmount = reader.IsDBNull(reader.GetOrdinal("AgreedLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("AgreedLoanAmount")),
                                EmploymentConfirmed = reader.IsDBNull(reader.GetOrdinal("EmploymentConfirmed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("EmploymentConfirmed")),
                                ClientConfirmed = reader.IsDBNull(reader.GetOrdinal("ClientConfirmed")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("ClientConfirmed")),
                                KnownAs = reader.IsDBNull(reader.GetOrdinal("KnownAs")) ? null : reader.GetString(reader.GetOrdinal("KnownAs")),
                                PostalAddress = reader.IsDBNull(reader.GetOrdinal("PostalAddress")) ? null : reader.GetString(reader.GetOrdinal("PostalAddress")),
                                RentAmount = reader.IsDBNull(reader.GetOrdinal("RentAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("RentAmount")),
                                HowLong = reader.IsDBNull(reader.GetOrdinal("HowLong")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("HowLong")),
                                NumberofDependents = reader.IsDBNull(reader.GetOrdinal("NumberofDependents")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("NumberofDependents")),
                                SpouseName = reader.IsDBNull(reader.GetOrdinal("SpouseName")) ? null : reader.GetString(reader.GetOrdinal("SpouseName")),
                                SpouseCell = reader.IsDBNull(reader.GetOrdinal("SpouseCell")) ? null : reader.GetString(reader.GetOrdinal("SpouseCell")),
                                SpouseWorkNo = reader.IsDBNull(reader.GetOrdinal("SpouseWorkNo")) ? null : reader.GetString(reader.GetOrdinal("SpouseWorkNo")),
                                SpouseIDNo = reader.IsDBNull(reader.GetOrdinal("SpouseIDNo")) ? null : reader.GetString(reader.GetOrdinal("SpouseIDNo")),
                                SpouseEmail = reader.IsDBNull(reader.GetOrdinal("SpouseEmail")) ? null : reader.GetString(reader.GetOrdinal("SpouseEmail")),
                                AdditionalIncomeReason = reader.IsDBNull(reader.GetOrdinal("AdditionalIncomeReason")) ? null : reader.GetString(reader.GetOrdinal("AdditionalIncomeReason")),
                                FinalInstallment = reader.IsDBNull(reader.GetOrdinal("FinalInstallment")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalInstallment")),
                                FinalTerm = reader.IsDBNull(reader.GetOrdinal("FinalTerm")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalTerm")),
                                FinalLoanAmount = reader.IsDBNull(reader.GetOrdinal("FinalLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("FinalLoanAmount")),
                                DoM = reader.IsDBNull(reader.GetOrdinal("DoM")) ? (int?)null : (int)reader.GetDecimal(reader.GetOrdinal("DoM")),
                                FDD = reader.IsDBNull(reader.GetOrdinal("FDD")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FDD")),
                                MandateFequincy = reader.IsDBNull(reader.GetOrdinal("MandateFequincy")) ? null : reader.GetString(reader.GetOrdinal("MandateFequincy")),
                                MAXLoanAmount = reader.IsDBNull(reader.GetOrdinal("MAXLoanAmount")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("MAXLoanAmount")),
                                DateApplyed = reader.IsDBNull(reader.GetOrdinal("DateApplyed")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DateApplyed"))
                            };

                            // 3. Add to the list
                            applications.Add(dto);
                        }
                    }
                }
            }

            // 4. Return the list (it will be empty if no records found, which is standard)
            return applications;
        }
        public async Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationFilesAsync(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<IEnumerable<UploadedFileDto>>();
            try
            {
                const string sql = @"
               SELECT        ID AS FileId, DocumentType, FileName, DateUploaded, Error, URL, ErrorMessage, IsDeleted, AiMessage
FROM            ApplicationFiles
                WHERE (ApplicationID = @ApplicationID) and (IsDeleted = 0)";

                // The Dapper parameter works seamlessly with a string
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var parameters = new { ApplicationID = applicationId };
                    var result = await connection.QueryAsync<UploadedFileDto>(sql, parameters);
                    if (!result.Any())
                    {
                        response.Success = false;
                        response.Message = "No files found for the specified application.";
                    }
                    else
                    {
                        response.Data = result;
                    }
                    return response;
                }


            }
            catch (Exception ex)
            {

                response.Success = false;
                response.Message = "An unexpected database error occurred.";

                return response;
            }
        }

        public async Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationFilesClientAsync(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<IEnumerable<UploadedFileDto>>();
            try
            {
                const string sql = @"
               SELECT        ID AS FileId, DocumentType, FileName, DateUploaded, Error, URL, ErrorMessage, IsDeleted, AiMessage
FROM            ApplicationFiles
                WHERE (ApplicationID = @ApplicationID) and (IsDeleted = 0) AND (DocumentType = 'CFApplicationForm' OR
                         DocumentType = 'CFDebitformSigned' OR
                         DocumentType = 'AgreementSigned')";

                // The Dapper parameter works seamlessly with a string
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var parameters = new { ApplicationID = applicationId };
                    var result = await connection.QueryAsync<UploadedFileDto>(sql, parameters);
                    if (!result.Any())
                    {
                        response.Success = false;
                        response.Message = "No files found for the specified application.";
                    }
                    else
                    {
                        response.Data = result;
                    }
                    return response;
                }


            }
            catch (Exception ex)
            {

                response.Success = false;
                response.Message = "An unexpected database error occurred.";

                return response;
            }
        }

        public async Task<ServiceResponse<bool>> UpdateApplicationDetailsAsyncOld(AdditionalInfoFormDto applicationDetails)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"UPDATE [dbo].[ApplicationDetails] SET 
                                PrevAddress1 = @PrevAddress1,
                                PrevAddress2 = @PrevAddress2,
                                DebtReviewNo = @DebtReviewNo,
                                EmployerName = @EmployerName,
                                EmployerAddress1 = @EmployerAddress1,
                                EmployerAddress2 = @EmployerAddress2,
                                EmployerAddress2 = @EmployerAddress3,
                                EmployerAddress2 = @EmployerPostCode,
                                EmployerClockNo = @EmployerClockNo,
                                EmployerOcupation = @EmployerOcupation,
                                EmployerNetSalery = @EmployerNetSalery,
                                EmployerHowLong = @EmployerHowLong,
                                EmployerDepartment = @EmployerDepartment,
                                EmployerPayDate = @EmployerPayDate,
                                EmployerNameOfSupervisor = @EmployerNameOfSupervisor,
                                EmployerHREmail = @EmployerHREmail,
                                SEmployerName1 = @SEmployerName1,
                                SEmployerAddress11 = @SEmployerAddress11,
                                SEmployerAddress21 = @SEmployerAddress21,
                                SEmployerClockNo1 = @SEmployerClockNo1,
                                SEmployerOcupation1 = @SEmployerOcupation1,
                                SEmployerNetSalery1 = @SEmployerNetSalery1,
                                SEmployerHowLong1 = @SEmployerHowLong1,
                                SEmployerDepartment1 = @SEmployerDepartment1,
                                SEmployerPayDate1 = @SEmployerPayDate1,
                                SEmployerNameOfSupervisor1 = @SEmployerNameOfSupervisor1,
                                SEmployerHREmail1 = @SEmployerHREmail1,
                                AdditionalIncome = @AdditionalIncome,
                                RelitiveName1 = @RelitiveName1,
                                RelitiveRelationship1 = @RelitiveRelationship1,
                                RelitiveAddress11 = @RelitiveAddress11,
                                RelitiveAddress12 = @RelitiveAddress12,
                                RelitiveEmployer1 = @RelitiveEmployer1,
                                RelitiveHome1 = @RelitiveHome1,
                                RelitiveWork1 = @RelitiveWork1,
                                RelitiveName2 = @RelitiveName2,
                                RelitiveRelationship2 = @RelitiveRelationship2,
                                RelitiveAddress21 = @RelitiveAddress21,
                                RelitiveAddress22 = @RelitiveAddress22,
                                RelitiveEmployer2 = @RelitiveEmployer2,
                                RelitiveHome2 = @RelitiveHome2,
                                RelitiveWork2 = @RelitiveWork2,
                                Description1 = @Description1,
                                Description2 = @Description2,
                                Description3 = @Description3,
                                Total1 = @Total1,
                                Total2 = @Total2,
                                Total3 = @Total3,
                                BankName = @BankName,
                                Branch = @Branch,
                                AccountNo = @AccountNo,
                                AccountType = @AccountType,
                                MethodeOfPayment = @MethodeOfPayment,
                                DebitOrderDate = @DebitOrderDate,
                                EmploymentNotes = @EmploymentNotes
                                WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);
                    command.Parameters.AddWithValue("@PrevAddress1", (object)applicationDetails.PrevAddress1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PrevAddress2", (object)applicationDetails.PrevAddress2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@DebtReviewNo", (object)applicationDetails.DebtReviewNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerName", (object)applicationDetails.EmployerName ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerAddress1", (object)applicationDetails.EmployerAddress1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerAddress2", (object)applicationDetails.EmployerAddress2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerAddress3", (object)applicationDetails.EmployerAddress3 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerPostcode", (object)applicationDetails.EmployerPostCode ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerClockNo", (object)applicationDetails.EmployerClockNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerOcupation", (object)applicationDetails.EmployerOcupation ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerNetSalery", (object)applicationDetails.EmployerNetSalery ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerHowLongYears", (object)applicationDetails.EmployerHowLongYears ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerHowLongMonths", (object)applicationDetails.EmployerHowLongMonths ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerDepartment", (object)applicationDetails.EmployerDepartment ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerPayDate", (object)applicationDetails.EmployerPayDate ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerNameOfSupervisor", (object)applicationDetails.EmployerNameOfSupervisor ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerHREmail", (object)applicationDetails.EmployerHREmail ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerName1", (object)applicationDetails.SEmployerName1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerAddress11", (object)applicationDetails.SEmployerAddress11 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerAddress21", (object)applicationDetails.SEmployerAddress21 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerClockNo1", (object)applicationDetails.SEmployerClockNo1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerOcupation1", (object)applicationDetails.SEmployerOcupation1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerNetSalery1", (object)applicationDetails.SEmployerNetSalery1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerHowLong1", (object)applicationDetails.SEmployerHowLong1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerDepartment1", (object)applicationDetails.SEmployerDepartment1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerPayDate1", (object)applicationDetails.SEmployerPayDate1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerNameOfSupervisor1", (object)applicationDetails.SEmployerNameOfSupervisor1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerHREmail1", (object)applicationDetails.SEmployerHREmail1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AdditionalIncome", (object)applicationDetails.AdditionalIncome ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveName1", (object)applicationDetails.RelitiveName1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveRelationship1", (object)applicationDetails.RelitiveRelationship1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveAddress11", (object)applicationDetails.RelitiveAddress11 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveAddress12", (object)applicationDetails.RelitiveAddress12 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveEmployer1", (object)applicationDetails.RelitiveEmployer1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveHome1", (object)applicationDetails.RelitiveHome1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveWork1", (object)applicationDetails.RelitiveWork1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveName2", (object)applicationDetails.RelitiveName2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveRelationship2", (object)applicationDetails.RelitiveRelationship2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveAddress21", (object)applicationDetails.RelitiveAddress21 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveAddress22", (object)applicationDetails.RelitiveAddress22 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveEmployer2", (object)applicationDetails.RelitiveEmployer2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveHome2", (object)applicationDetails.RelitiveHome2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveWork2", (object)applicationDetails.RelitiveWork2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Description1", (object)applicationDetails.Description1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Description2", (object)applicationDetails.Description2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Description3", (object)applicationDetails.Description3 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Total1", (object)applicationDetails.Total1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Total2", (object)applicationDetails.Total2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Total3", (object)applicationDetails.Total3 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@BankName", (object)applicationDetails.BankName ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Branch", (object)applicationDetails.Branch ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AccountNo", (object)applicationDetails.AccountNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AccountType", (object)applicationDetails.AccountType ?? DBNull.Value);
                    command.Parameters.AddWithValue("@MethodeOfPayment", (object)applicationDetails.MethodeOfPayment ?? DBNull.Value);
                    command.Parameters.AddWithValue("@DebitOrderDate", (object)applicationDetails.DebitOrderDate ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmploymentNotes", (object)applicationDetails.EmploymentNotes ?? DBNull.Value);

                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application details updated successfully." : "No records were updated.";
                        ServiceResponse<bool> _updateFullyCaptured = await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());
                        //if (!_updateFullyCaptured.Success)
                        //{
                        //    return _updateFullyCaptured;
                        //}
                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }

        private string ToSentenceCase(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return input;

            // Convert everything to lowercase first
            string lower = input.ToLower().Trim();

            // Capitalize the very first letter
            return char.ToUpper(lower[0]) + lower.Substring(1);
        }

        private void SanitizeDtoStrings(AdditionalInfoFormDto dto)
        {
            if (dto == null) return;

            // Get all string properties of the DTO
            var stringProperties = typeof(AdditionalInfoFormDto)
                .GetProperties()
                .Where(p => p.PropertyType == typeof(string) && p.CanWrite);

            foreach (var prop in stringProperties)
            {
                string? currentValue = (string?)prop.GetValue(dto);

                if (!string.IsNullOrWhiteSpace(currentValue))
                {
                    string trimmed = currentValue.Trim();

                    // Format: Capitalize first letter, lowercase the rest
                    string formattedValue = char.ToUpper(trimmed[0]) + trimmed.Substring(1).ToLower();

                    prop.SetValue(dto, formattedValue);
                }
            }
        }
        //public async Task<ServiceResponse<bool>> UpdateApplicationDetailsAsync(AdditionalInfoFormDto applicationDetails)
        //{
        //    // 1. Apply Sentence Case to all strings in the DTO automatically
        //    SanitizeDtoStrings(applicationDetails);

        //    //clsDatabase _db = new clsDatabase();

        //    // 2. SQL remains the same, targeting [dbo].[ApplicationData]
        //    string sql = @"UPDATE [dbo].[ApplicationData] SET 
        //                Surname = @Surname, Firstname1 = @Firstname1, Id_number = @Id_number, 
        //                KnownAs = @KnownAs, NumberofDependents = @NumberofDependents, 
        //                Date_of_birth = @Date_of_birth, Sex = @Sex, Marital_status = @Marital_status, 
        //                CustomerEmail = @CustomerEmail, WhatsAppNo = @WhatsAppNo, Phone_cell = @Phone_cell, 
        //                Owner_tenant = @Owner_tenant, Address1 = @Address1, Address2 = @Address2, 
        //                Suburb = @Suburb, City = @City, Province = @Province, Postcode = @Postcode, 
        //                Country = @Country, PostalAddress = @PostalAddress, RentAmount = @RentAmount, 
        //                HowLong = @HowLong, Loan_amount = @Loan_amount, PrevAddress1 = @PrevAddress1, 
        //                PrevAddress2 = @PrevAddress2, EmployerName = @EmployerName, 
        //                EmployerAddress1 = @EmployerAddress1, EmployerAddress2 = @EmployerAddress2, 
        //                EmployerClockNo = @EmployerClockNo, EmployerOcupation = @EmployerOcupation, 
        //                EmployerNetSalery = @EmployerNetSalery, EmployerHowLongYears = @EmployerHowLongYears, 
        //                EmployerHowLongMonths = @EmployerHowLongMonths, EmployerDepartment = @EmployerDepartment, 
        //                EmployerPayDate = @EmployerPayDate, EmployerNameOfSupervisor = @EmployerNameOfSupervisor, 
        //                EmployerHREmail = @EmployerHREmail, Phone_work_area_code = @Phone_work_area_code, 
        //                Phone_work_number = @Phone_work_number, SpouseName = @SpouseName, 
        //                SpouseCell = @SpouseCell, SpouseWorkNo = @SpouseWorkNo, SpouseIDNo = @SpouseIDNo, 
        //                SpouseEmail = @SpouseEmail, SEmployerName1 = @SEmployerName1, 
        //                SEmployerAddress11 = @SEmployerAddress11, SEmployerAddress21 = @SEmployerAddress21, 
        //                SEmployerClockNo1 = @SEmployerClockNo1, SEmployerOcupation1 = @SEmployerOcupation1, 
        //                SEmployerNetSalery1 = @SEmployerNetSalery1, SEmployerHowLong1 = @SEmployerHowLong1, 
        //                SEmployerDepartment1 = @SEmployerDepartment1, SEmployerPayDate1 = @SEmployerPayDate1, 
        //                SEmployerNameOfSupervisor1 = @SEmployerNameOfSupervisor1, SEmployerHREmail1 = @SEmployerHREmail1, 
        //                AdditionalIncome = @AdditionalIncome, AdditionalIncomeReason = @AdditionalIncomeReason, 
        //                RelitiveName1 = @RelitiveName1, RelitiveRelationship1 = @RelitiveRelationship1, 
        //                RelitiveAddress11 = @RelitiveAddress11, RelitiveAddress12 = @RelitiveAddress12, 
        //                RelitiveEmployer1 = @RelitiveEmployer1, RelitiveHome1 = @RelitiveHome1, 
        //                RelitiveWork1 = @RelitiveWork1, RelitiveName2 = @RelitiveName2, 
        //                RelitiveRelationship2 = @RelitiveRelationship2, RelitiveAddress21 = @RelitiveAddress21, 
        //                RelitiveAddress22 = @RelitiveAddress22, RelitiveEmployer2 = @RelitiveEmployer2, 
        //                RelitiveHome2 = @RelitiveHome2, RelitiveWork2 = @RelitiveWork2, 
        //                Description1 = @Description1, Description2 = @Description2, Description3 = @Description3, 
        //                Total1 = @Total1, Total2 = @Total2, Total3 = @Total3, BankName = @BankName, 
        //                Branch = @Branch, AccountNo = @AccountNo, AccountType = @AccountType, 
        //                MethodeOfPayment = @MethodeOfPayment, DebitOrderDate = @DebitOrderDate, 
        //                PopiYes = @PopiYes, DebitOrderAgree = @DebitOrderAgree, TandCAgree = @TandCAgree, 
        //                PreAgreement = @PreAgreement, MarketingYes = @MarketingYes, 
        //                DoM = @DoM, FDD = @FDD, MandateFequincy = @MandateFequincy, peppip = @peppip, AmplifinEmplyer = @AmplifinEmplyer, AuthNo = @AuthNo,
        //                        EmploymentNotes = @EmploymentNotes
        //                WHERE ApplicationID = @ApplicationID";

        //    using (var connection = new SqlConnection(_db.ConnectionString()))
        //    {
        //        using (var command = new SqlCommand(sql, connection))
        //        {
        //            // 3. Map parameters (The DTO properties are now already Sentence Cased)
        //            command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);
        //            command.Parameters.AddWithValue("@Authno", (object)applicationDetails.Authno ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Surname", (object)applicationDetails.Surname ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Firstname1", (object)applicationDetails.Firstname1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Id_number", (object)applicationDetails.Id_number ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@KnownAs", (object)applicationDetails.KnownAs ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@NumberofDependents", (object)applicationDetails.NumberofDependents ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Date_of_birth", (object)applicationDetails.Date_of_birth ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Sex", (object)applicationDetails.Sex ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Marital_status", (object)applicationDetails.Marital_status ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@CustomerEmail", (object)applicationDetails.CustomerEmail ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@WhatsAppNo", (object)applicationDetails.WhatsAppNo ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Phone_cell", (object)applicationDetails.Phone_cell ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Owner_tenant", (object)applicationDetails.Owner_tenant ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Address1", (object)applicationDetails.Address1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Address2", (object)applicationDetails.Address2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Suburb", (object)applicationDetails.Suburb ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@City", (object)applicationDetails.City ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Province", (object)applicationDetails.Province ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Postcode", (object)applicationDetails.Postcode ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Country", (object)applicationDetails.Country ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@PostalAddress", (object)applicationDetails.PostalAddress ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RentAmount", (object)applicationDetails.RentAmount ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@HowLong", (object)applicationDetails.HowLong ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Loan_amount", (object)applicationDetails.Loan_amount ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@PrevAddress1", (object)applicationDetails.PrevAddress1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@PrevAddress2", (object)applicationDetails.PrevAddress2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerName", (object)applicationDetails.EmployerName ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerAddress1", (object)applicationDetails.EmployerAddress1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerAddress2", (object)applicationDetails.EmployerAddress2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerClockNo", (object)applicationDetails.EmployerClockNo ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerOcupation", (object)applicationDetails.EmployerOcupation ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerNetSalery", (object)applicationDetails.EmployerNetSalery ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerHowLongYears", (object)applicationDetails.EmployerHowLongYears ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerHowLongMonths", (object)applicationDetails.EmployerHowLongMonths ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerDepartment", (object)applicationDetails.EmployerDepartment ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerPayDate", (object)applicationDetails.EmployerPayDate ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerNameOfSupervisor", (object)applicationDetails.EmployerNameOfSupervisor ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmployerHREmail", (object)applicationDetails.EmployerHREmail ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Phone_work_area_code", (object)applicationDetails.Phone_work_area_code ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Phone_work_number", (object)applicationDetails.Phone_work_number ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SpouseName", (object)applicationDetails.SpouseName ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SpouseCell", (object)applicationDetails.SpouseCell ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SpouseWorkNo", (object)applicationDetails.SpouseWorkNo ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SpouseIDNo", (object)applicationDetails.SpouseIDNo ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SpouseEmail", (object)applicationDetails.SpouseEmail ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerName1", (object)applicationDetails.SEmployerName1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerAddress11", (object)applicationDetails.SEmployerAddress11 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerAddress21", (object)applicationDetails.SEmployerAddress21 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerClockNo1", (object)applicationDetails.SEmployerClockNo1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerOcupation1", (object)applicationDetails.SEmployerOcupation1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerNetSalery1", (object)applicationDetails.SEmployerNetSalery1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerHowLong1", (object)applicationDetails.SEmployerHowLong1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerDepartment1", (object)applicationDetails.SEmployerDepartment1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerPayDate1", (object)applicationDetails.SEmployerPayDate1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerNameOfSupervisor1", (object)applicationDetails.SEmployerNameOfSupervisor1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@SEmployerHREmail1", (object)applicationDetails.SEmployerHREmail1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@AdditionalIncome", (object)applicationDetails.AdditionalIncome ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@AdditionalIncomeReason", (object)applicationDetails.AdditionalIncomeReason ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveName1", (object)applicationDetails.RelitiveName1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveRelationship1", (object)applicationDetails.RelitiveRelationship1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveAddress11", (object)applicationDetails.RelitiveAddress11 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveAddress12", (object)applicationDetails.RelitiveAddress12 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveEmployer1", (object)applicationDetails.RelitiveEmployer1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveHome1", (object)applicationDetails.RelitiveHome1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveWork1", (object)applicationDetails.RelitiveWork1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveName2", (object)applicationDetails.RelitiveName2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveRelationship2", (object)applicationDetails.RelitiveRelationship2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveAddress21", (object)applicationDetails.RelitiveAddress21 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveAddress22", (object)applicationDetails.RelitiveAddress22 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveEmployer2", (object)applicationDetails.RelitiveEmployer2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveHome2", (object)applicationDetails.RelitiveHome2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@RelitiveWork2", (object)applicationDetails.RelitiveWork2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Description1", (object)applicationDetails.Description1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Description2", (object)applicationDetails.Description2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Description3", (object)applicationDetails.Description3 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Total1", (object)applicationDetails.Total1 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Total2", (object)applicationDetails.Total2 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Total3", (object)applicationDetails.Total3 ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@BankName", (object)applicationDetails.BankName ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@Branch", (object)applicationDetails.Branch ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@AccountNo", (object)applicationDetails.AccountNo ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@AccountType", (object)applicationDetails.AccountType ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@MethodeOfPayment", (object)applicationDetails.MethodeOfPayment ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@DebitOrderDate", (object)applicationDetails.DebitOrderDate ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@PopiYes", (object)applicationDetails.PopiYes ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@DebitOrderAgree", (object)applicationDetails.DebitOrderAgree ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@TandCAgree", (object)applicationDetails.TandCAgree ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@PreAgreement", (object)applicationDetails.PreAgreement ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@MarketingYes", (object)applicationDetails.MarketingYes ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@DoM", (object)applicationDetails.DoM ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@FDD", (object)applicationDetails.FDD ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@peppip", (object)applicationDetails.Peppip ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@MandateFequincy", (object)applicationDetails.MandateFequincy ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@AmplifinEmplyer", (object)applicationDetails.AmplifinEmplyer ?? DBNull.Value);
        //            command.Parameters.AddWithValue("@EmploymentNotes", (object)applicationDetails.EmploymentNotes ?? DBNull.Value);


        //            await connection.OpenAsync();
        //            try
        //            {
        //                int rowsAffected = await command.ExecuteNonQueryAsync();
        //                await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());

        //                return new ServiceResponse<bool>
        //                {
        //                    Data = rowsAffected > 0,
        //                    Success = rowsAffected > 0,
        //                    Message = rowsAffected > 0 ? "Application updated successfully." : "No records updated."
        //                };
        //            }
        //            catch (Exception ex)
        //            {
        //                return new ServiceResponse<bool> { Success = false, Message = ex.Message };
        //            }
        //        }
        //    }
        //}


        public async Task<ServiceResponse<bool>> UpdateApplicationDetailsAsync(AdditionalInfoFormDto applicationDetails, string userId)
        {
            // 1. Apply Sentence Case to all strings in the DTO
            SanitizeDtoStrings(applicationDetails);

            applicationDetails.Modifyed_by = userId;

            // 2. Calculate Years/Months from DateEngaged for legacy field support
            if (applicationDetails.DateEngaged.HasValue)
            {
                var engaged = applicationDetails.DateEngaged.Value;
                var now = DateTime.Now;
                int totalMonths = ((now.Year - engaged.Year) * 12) + now.Month - engaged.Month;
                if (now.Day < engaged.Day) totalMonths--;

                if (totalMonths < 0) totalMonths = 0;
                applicationDetails.EmployerHowLongYears = (totalMonths / 12).ToString();
                applicationDetails.EmployerHowLongMonths = (totalMonths % 12).ToString();
            }

            // 3. SQL Update targeting all new fields
            string sql = @"UPDATE [dbo].[ApplicationData] SET 
        Surname = @Surname, Title = @Title, Firstname1 = @Firstname1, Secondname = @Secondname, Thirdname = @Thirdname, Id_number = @Id_number, 
        KnownAs = @KnownAs, NumberofDependents = @NumberofDependents, 
        Date_of_birth = @Date_of_birth, Sex = @Sex, Marital_status = @Marital_status, 
        CustomerEmail = @CustomerEmail, WhatsAppNo = @WhatsAppNo, Phone_cell = @Phone_cell, 
        Owner_tenant = @Owner_tenant, Address1 = @Address1, Address2 = @Address2, 
        Suburb = @Suburb, City = @City, Province = @Province, Postcode = @Postcode, 
        Country = @Country, PostalAddress = @PostalAddress, RentAmount = @RentAmount, 
        HowLong = @HowLong, Loan_amount = @Loan_amount, PrevAddress1 = @PrevAddress1, 
        PrevAddress2 = @PrevAddress2, EmployerName = @EmployerName, Site_Company = @Site_Company, 
        EmployerAddress1 = @EmployerAddress1, EmployerAddress2 = @EmployerAddress2, EmployerAddress3 = @EmployerAddress3, EmployerPostCode = @EmployerPostCode,
        EmployerClockNo = @EmployerClockNo, EmployerOcupation = @EmployerOcupation, 
        EmployerNetSalery = @EmployerNetSalery, EmployerHowLongYears = @EmployerHowLongYears, 
        EmployerHowLongMonths = @EmployerHowLongMonths, EmployerDepartment = @EmployerDepartment, 
        EmployerPayDate = @EmployerPayDate, EmployerNameOfSupervisor = @EmployerNameOfSupervisor, 
        EmployerHREmail = @EmployerHREmail, Phone_work_area_code = @Phone_work_area_code, 
        Phone_work_number = @Phone_work_number, SpouseName = @SpouseName, 
        SpouseCell = @SpouseCell, SpouseWorkNo = @SpouseWorkNo, SpouseIDNo = @SpouseIDNo, 
        SpouseEmail = @SpouseEmail, SEmployerName1 = @SEmployerName1, 
        SEmployerAddress11 = @SEmployerAddress11, SEmployerAddress21 = @SEmployerAddress21, 
        SEmployerClockNo1 = @SEmployerClockNo1, SEmployerOcupation1 = @SEmployerOcupation1, 
        SEmployerNetSalery1 = @SEmployerNetSalery1, SEmployerHowLong1 = @SEmployerHowLong1, 
        SEmployerDepartment1 = @SEmployerDepartment1, SEmployerPayDate1 = @SEmployerPayDate1, 
        SEmployerNameOfSupervisor1 = @SEmployerNameOfSupervisor1, SEmployerHREmail1 = @SEmployerHREmail1, 
        AdditionalIncome = @AdditionalIncome, AdditionalIncomeReason = @AdditionalIncomeReason, 
        RelitiveName1 = @RelitiveName1, RelitiveRelationship1 = @RelitiveRelationship1, 
        RelitiveAddress11 = @RelitiveAddress11, RelitiveAddress12 = @RelitiveAddress12, 
        RelitiveEmployer1 = @RelitiveEmployer1, RelitiveHome1 = @RelitiveHome1, 
        RelitiveWork1 = @RelitiveWork1, RelitiveName2 = @RelitiveName2, 
        RelitiveRelationship2 = @RelitiveRelationship2, RelitiveAddress21 = @RelitiveAddress21, 
        RelitiveAddress22 = @RelitiveAddress22, RelitiveEmployer2 = @RelitiveEmployer2, 
        RelitiveHome2 = @RelitiveHome2, RelitiveWork2 = @RelitiveWork2, 
        Description1 = @Description1, Description2 = @Description2, Description3 = @Description3, 
        Total1 = @Total1, Total2 = @Total2, Total3 = @Total3, BankName = @BankName, 
        Branch = @Branch, AccountNo = @AccountNo, AccountType = @AccountType, 
        MethodeOfPayment = @MethodeOfPayment, DebitOrderDate = @DebitOrderDate, 
        PopiYes = @PopiYes, DebitOrderAgree = @DebitOrderAgree, TandCAgree = @TandCAgree, 
        PreAgreement = @PreAgreement, MarketingYes = @MarketingYes, 
        DoM = @DoM, FDD = @FDD, MandateFequincy = @MandateFequincy, peppip = @peppip, 
        AmplifinEmplyer = @AmplifinEmplyer, AuthNo = @AuthNo, EmploymentNotes = @EmploymentNotes,
        DateEngaged = @DateEngaged, ContractStartDate = @ContractStartDate, ContractEndDate = @ContractEndDate,
        IsShortTimePending = @IsShortTimePending, IsRetrenchmentPending = @IsRetrenchmentPending,
        IsDismissalPending = @IsDismissalPending, PayFrequency = @PayFrequency, PayDayOfWeek = @PayDayOfWeek, IsQuestionsAsked = @IsQuestionsAsked, ReferrerGuid = @ReferrerGuid, AuthForm = @AuthForm, PrefAccountID = @PrefAccountID,
LastUserID = @LastUserID, Modifyed_by = @Modifyed_by, Permanent_contract = @Permanent_contract, ContractType = @ContractType, includeSpouse = @includeSpouse, DualMandate = @DualMandate
        WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                // Fetch current name values before performing the update to check for changes
                string getNameSql = "SELECT Firstname1, Surname FROM ApplicationData WHERE ApplicationID = @ApplicationID";
                var currentData = await connection.QueryFirstOrDefaultAsync<dynamic>(getNameSql, new { ApplicationID = applicationDetails.ApplicationID });

                int rowsAffected = await connection.ExecuteAsync(sql, applicationDetails);
                await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());
                await CheckAndSetDataCapturedAsync(applicationDetails.ApplicationID.ToString());

                // If name changed, automatically resubmit files with OCR Name Mismatch
                if (rowsAffected > 0 && currentData != null)
                {
                    string existingFirstname = currentData.Firstname1?.ToString() ?? string.Empty;
                    string existingSurname = currentData.Surname?.ToString() ?? string.Empty;
                    string newFirstname = applicationDetails.Firstname1 ?? string.Empty;
                    string newSurname = applicationDetails.Surname ?? string.Empty;

                    if (!string.Equals(existingFirstname.Trim(), newFirstname.Trim(), StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(existingSurname.Trim(), newSurname.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        // Find all files with OCR name mismatch
                        string getMismatchFilesSql = @"
                            SELECT ID 
                            FROM ApplicationFiles 
                            WHERE ApplicationID = @ApplicationID 
                              AND (IsDeleted = 0 OR IsDeleted IS NULL)
                              AND (ErrorMessage LIKE '%SURNAME_MISMATCH%' 
                                   OR AiMessage LIKE '%SURNAME_MISMATCH%' 
                                   OR ErrorMessage LIKE '%mismatch%' 
                                   OR AiMessage LIKE '%mismatch%')";
                                   
                        var fileIds = await connection.QueryAsync<long>(getMismatchFilesSql, new { ApplicationID = applicationDetails.ApplicationID });

                        foreach (var fileId in fileIds)
                        {
                            await ResubmitApplicationFileAsync(fileId);
                        }
                    }
                }

                if (rowsAffected > 0)
                {
                    SharedModels.Classes.SystemEventLogger.Log(
                        "APP_DETAILS_CAPTURED",
                        "Application Details Captured/Updated",
                        "HeroHubRest",
                        applicationDetails.ApplicationID,
                        clientId: applicationDetails.Id_number,
                        user: userId);
                }

                return new ServiceResponse<bool>
                {
                    Data = rowsAffected > 0,
                    Success = rowsAffected > 0,
                    Message = rowsAffected > 0 ? "Application updated successfully." : "No records updated."
                };
            }
        }
        public async Task<ServiceResponse<bool>> UpdateApplicationDetailsAsync_old(AdditionalInfoFormDto applicationDetails)
        {
            // 1. Apply Sentence Case to all strings in the DTO automatically
            SanitizeDtoStrings(applicationDetails);

            // 2. LOGIC: Calculate Years/Months from DateEngaged if provided
            if (applicationDetails.DateEngaged.HasValue)
            {
                var engaged = applicationDetails.DateEngaged.Value;
                var now = DateTime.Now;

                // Calculate total months difference
                int totalMonths = ((now.Year - engaged.Year) * 12) + now.Month - engaged.Month;
                if (now.Day < engaged.Day) totalMonths--; // Adjust if day hasn't passed yet

                if (totalMonths < 0) totalMonths = 0; // Prevent negatives for future dates

                // Set the legacy fields
                applicationDetails.EmployerHowLongYears = (totalMonths / 12).ToString();
                applicationDetails.EmployerHowLongMonths = (totalMonths % 12).ToString();
            }

            // 3. SQL Update Statement (Added new fields at the bottom)
            string sql = @"UPDATE [dbo].[ApplicationData] SET 
                Surname = @Surname, Firstname1 = @Firstname1, Id_number = @Id_number, 
                KnownAs = @KnownAs, NumberofDependents = @NumberofDependents, 
                Date_of_birth = @Date_of_birth, Sex = @Sex, Marital_status = @Marital_status, 
                CustomerEmail = @CustomerEmail, WhatsAppNo = @WhatsAppNo, Phone_cell = @Phone_cell, 
                Owner_tenant = @Owner_tenant, Address1 = @Address1, Address2 = @Address2, 
                Suburb = @Suburb, City = @City, Province = @Province, Postcode = @Postcode, 
                Country = @Country, PostalAddress = @PostalAddress, RentAmount = @RentAmount, 
                HowLong = @HowLong, Loan_amount = @Loan_amount, PrevAddress1 = @PrevAddress1, 
                PrevAddress2 = @PrevAddress2, EmployerName = @EmployerName, 
                EmployerAddress1 = @EmployerAddress1, EmployerAddress2 = @EmployerAddress2, 
                EmployerClockNo = @EmployerClockNo, EmployerOcupation = @EmployerOcupation, 
                EmployerNetSalery = @EmployerNetSalery, EmployerHowLongYears = @EmployerHowLongYears, 
                EmployerHowLongMonths = @EmployerHowLongMonths, EmployerDepartment = @EmployerDepartment, 
                EmployerPayDate = @EmployerPayDate, EmployerNameOfSupervisor = @EmployerNameOfSupervisor, 
                EmployerHREmail = @EmployerHREmail, Phone_work_area_code = @Phone_work_area_code, 
                Phone_work_number = @Phone_work_number, SpouseName = @SpouseName, 
                SpouseCell = @SpouseCell, SpouseWorkNo = @SpouseWorkNo, SpouseIDNo = @SpouseIDNo, 
                SpouseEmail = @SpouseEmail, SEmployerName1 = @SEmployerName1, 
                SEmployerAddress11 = @SEmployerAddress11, SEmployerAddress21 = @SEmployerAddress21, 
                SEmployerClockNo1 = @SEmployerClockNo1, SEmployerOcupation1 = @SEmployerOcupation1, 
                SEmployerNetSalery1 = @SEmployerNetSalery1, SEmployerHowLong1 = @SEmployerHowLong1, 
                SEmployerDepartment1 = @SEmployerDepartment1, SEmployerPayDate1 = @SEmployerPayDate1, 
                SEmployerNameOfSupervisor1 = @SEmployerNameOfSupervisor1, SEmployerHREmail1 = @SEmployerHREmail1, 
                AdditionalIncome = @AdditionalIncome, AdditionalIncomeReason = @AdditionalIncomeReason, 
                RelitiveName1 = @RelitiveName1, RelitiveRelationship1 = @RelitiveRelationship1, 
                RelitiveAddress11 = @RelitiveAddress11, RelitiveAddress12 = @RelitiveAddress12, 
                RelitiveEmployer1 = @RelitiveEmployer1, RelitiveHome1 = @RelitiveHome1, 
                RelitiveWork1 = @RelitiveWork1, RelitiveName2 = @RelitiveName2, 
                RelitiveRelationship2 = @RelitiveRelationship2, RelitiveAddress21 = @RelitiveAddress21, 
                RelitiveAddress22 = @RelitiveAddress22, RelitiveEmployer2 = @RelitiveEmployer2, 
                RelitiveHome2 = @RelitiveHome2, RelitiveWork2 = @RelitiveWork2, 
                Description1 = @Description1, Description2 = @Description2, Description3 = @Description3, 
                Total1 = @Total1, Total2 = @Total2, Total3 = @Total3, BankName = @BankName, 
                Branch = @Branch, AccountNo = @AccountNo, AccountType = @AccountType, 
                MethodeOfPayment = @MethodeOfPayment, DebitOrderDate = @DebitOrderDate, 
                PopiYes = @PopiYes, DebitOrderAgree = @DebitOrderAgree, TandCAgree = @TandCAgree, 
                PreAgreement = @PreAgreement, MarketingYes = @MarketingYes, 
                DoM = @DoM, FDD = @FDD, MandateFequincy = @MandateFequincy, peppip = @peppip, 
                AmplifinEmplyer = @AmplifinEmplyer, AuthNo = @AuthNo, EmploymentNotes = @EmploymentNotes,

                -- NEW FIELDS
                DateEngaged = @DateEngaged,
                ContractStartDate = @ContractStartDate,
                ContractEndDate = @ContractEndDate,
                IsShortTimePending = @IsShortTimePending,
                IsRetrenchmentPending = @IsRetrenchmentPending,
                IsDismissalPending = @IsDismissalPending,
                PayFrequency = @PayFrequency,
                PayDayOfWeek = @PayDayOfWeek

                WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    // Map parameters
                    command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);
                    command.Parameters.AddWithValue("@Authno", (object)applicationDetails.Authno ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Surname", (object)applicationDetails.Surname ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Firstname1", (object)applicationDetails.Firstname1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Id_number", (object)applicationDetails.Id_number ?? DBNull.Value);
                    command.Parameters.AddWithValue("@KnownAs", (object)applicationDetails.KnownAs ?? DBNull.Value);
                    command.Parameters.AddWithValue("@NumberofDependents", (object)applicationDetails.NumberofDependents ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Date_of_birth", (object)applicationDetails.Date_of_birth ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Sex", (object)applicationDetails.Sex ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Marital_status", (object)applicationDetails.Marital_status ?? DBNull.Value);
                    command.Parameters.AddWithValue("@CustomerEmail", (object)applicationDetails.CustomerEmail ?? DBNull.Value);
                    command.Parameters.AddWithValue("@WhatsAppNo", (object)applicationDetails.WhatsAppNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Phone_cell", (object)applicationDetails.Phone_cell ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Owner_tenant", (object)applicationDetails.Owner_tenant ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Address1", (object)applicationDetails.Address1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Address2", (object)applicationDetails.Address2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Suburb", (object)applicationDetails.Suburb ?? DBNull.Value);
                    command.Parameters.AddWithValue("@City", (object)applicationDetails.City ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Province", (object)applicationDetails.Province ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Postcode", (object)applicationDetails.Postcode ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Country", (object)applicationDetails.Country ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PostalAddress", (object)applicationDetails.PostalAddress ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RentAmount", (object)applicationDetails.RentAmount ?? DBNull.Value);
                    command.Parameters.AddWithValue("@HowLong", (object)applicationDetails.HowLong ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Loan_amount", (object)applicationDetails.Loan_amount ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PrevAddress1", (object)applicationDetails.PrevAddress1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PrevAddress2", (object)applicationDetails.PrevAddress2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerName", (object)applicationDetails.EmployerName ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerAddress1", (object)applicationDetails.EmployerAddress1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerAddress2", (object)applicationDetails.EmployerAddress2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerClockNo", (object)applicationDetails.EmployerClockNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerOcupation", (object)applicationDetails.EmployerOcupation ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerNetSalery", (object)applicationDetails.EmployerNetSalery ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerHowLongYears", (object)applicationDetails.EmployerHowLongYears ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerHowLongMonths", (object)applicationDetails.EmployerHowLongMonths ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerDepartment", (object)applicationDetails.EmployerDepartment ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerPayDate", (object)applicationDetails.EmployerPayDate ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerNameOfSupervisor", (object)applicationDetails.EmployerNameOfSupervisor ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmployerHREmail", (object)applicationDetails.EmployerHREmail ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Phone_work_area_code", (object)applicationDetails.Phone_work_area_code ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Phone_work_number", (object)applicationDetails.Phone_work_number ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SpouseName", (object)applicationDetails.SpouseName ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SpouseCell", (object)applicationDetails.SpouseCell ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SpouseWorkNo", (object)applicationDetails.SpouseWorkNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SpouseIDNo", (object)applicationDetails.SpouseIDNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SpouseEmail", (object)applicationDetails.SpouseEmail ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerName1", (object)applicationDetails.SEmployerName1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerAddress11", (object)applicationDetails.SEmployerAddress11 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerAddress21", (object)applicationDetails.SEmployerAddress21 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerClockNo1", (object)applicationDetails.SEmployerClockNo1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerOcupation1", (object)applicationDetails.SEmployerOcupation1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerNetSalery1", (object)applicationDetails.SEmployerNetSalery1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerHowLong1", (object)applicationDetails.SEmployerHowLong1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerDepartment1", (object)applicationDetails.SEmployerDepartment1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerPayDate1", (object)applicationDetails.SEmployerPayDate1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerNameOfSupervisor1", (object)applicationDetails.SEmployerNameOfSupervisor1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@SEmployerHREmail1", (object)applicationDetails.SEmployerHREmail1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AdditionalIncome", (object)applicationDetails.AdditionalIncome ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AdditionalIncomeReason", (object)applicationDetails.AdditionalIncomeReason ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveName1", (object)applicationDetails.RelitiveName1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveRelationship1", (object)applicationDetails.RelitiveRelationship1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveAddress11", (object)applicationDetails.RelitiveAddress11 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveAddress12", (object)applicationDetails.RelitiveAddress12 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveEmployer1", (object)applicationDetails.RelitiveEmployer1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveHome1", (object)applicationDetails.RelitiveHome1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveWork1", (object)applicationDetails.RelitiveWork1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveName2", (object)applicationDetails.RelitiveName2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveRelationship2", (object)applicationDetails.RelitiveRelationship2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveAddress21", (object)applicationDetails.RelitiveAddress21 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveAddress22", (object)applicationDetails.RelitiveAddress22 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveEmployer2", (object)applicationDetails.RelitiveEmployer2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveHome2", (object)applicationDetails.RelitiveHome2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@RelitiveWork2", (object)applicationDetails.RelitiveWork2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Description1", (object)applicationDetails.Description1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Description2", (object)applicationDetails.Description2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Description3", (object)applicationDetails.Description3 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Total1", (object)applicationDetails.Total1 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Total2", (object)applicationDetails.Total2 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Total3", (object)applicationDetails.Total3 ?? DBNull.Value);
                    command.Parameters.AddWithValue("@BankName", (object)applicationDetails.BankName ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Branch", (object)applicationDetails.Branch ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AccountNo", (object)applicationDetails.AccountNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AccountType", (object)applicationDetails.AccountType ?? DBNull.Value);
                    command.Parameters.AddWithValue("@MethodeOfPayment", (object)applicationDetails.MethodeOfPayment ?? DBNull.Value);
                    command.Parameters.AddWithValue("@DebitOrderDate", (object)applicationDetails.DebitOrderDate ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PopiYes", (object)applicationDetails.PopiYes ?? DBNull.Value);
                    command.Parameters.AddWithValue("@DebitOrderAgree", (object)applicationDetails.DebitOrderAgree ?? DBNull.Value);
                    command.Parameters.AddWithValue("@TandCAgree", (object)applicationDetails.TandCAgree ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PreAgreement", (object)applicationDetails.PreAgreement ?? DBNull.Value);
                    command.Parameters.AddWithValue("@MarketingYes", (object)applicationDetails.MarketingYes ?? DBNull.Value);
                    command.Parameters.AddWithValue("@DoM", (object)applicationDetails.DoM ?? DBNull.Value);
                    command.Parameters.AddWithValue("@FDD", (object)applicationDetails.FDD ?? DBNull.Value);
                    command.Parameters.AddWithValue("@peppip", (object)applicationDetails.Peppip ?? DBNull.Value);
                    command.Parameters.AddWithValue("@MandateFequincy", (object)applicationDetails.MandateFequincy ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AmplifinEmplyer", (object)applicationDetails.AmplifinEmplyer ?? DBNull.Value);
                    //command.Parameters.AddWithValue("@AuthNo", (object)applicationDetails.Authno ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EmploymentNotes", (object)applicationDetails.EmploymentNotes ?? DBNull.Value);

                    // New Parameters
                    command.Parameters.AddWithValue("@DateEngaged", (object)applicationDetails.DateEngaged ?? DBNull.Value);
                    command.Parameters.AddWithValue("@ContractStartDate", (object)applicationDetails.ContractStartDate ?? DBNull.Value);
                    command.Parameters.AddWithValue("@ContractEndDate", (object)applicationDetails.ContractEndDate ?? DBNull.Value);
                    command.Parameters.AddWithValue("@IsShortTimePending", applicationDetails.IsShortTimePending);
                    command.Parameters.AddWithValue("@IsRetrenchmentPending", applicationDetails.IsRetrenchmentPending);
                    command.Parameters.AddWithValue("@IsDismissalPending", applicationDetails.IsDismissalPending);
                    command.Parameters.AddWithValue("@PayFrequency", (object)applicationDetails.PayFrequency ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PayDayOfWeek", (object)applicationDetails.PayDayOfWeek ?? DBNull.Value);

                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());

                        return new ServiceResponse<bool>
                        {
                            Data = rowsAffected > 0,
                            Success = rowsAffected > 0,
                            Message = rowsAffected > 0 ? "Application updated successfully." : "No records updated."
                        };
                    }
                    catch (Exception ex)
                    {
                        return new ServiceResponse<bool> { Success = false, Message = ex.Message };
                    }
                }
            }
        }

        private async Task<ServiceResponse<bool>> UpdateFullyCaptured(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"Update ApplicationUpdates
SET FullyCaptured = GETDATE(), Notes = NULL
Where ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);


                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application details updated successfully." : "No records were updated.";
                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }



        public async Task<ApplicationStepsDto> GetApplicationStepsAsync(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"SELECT       case when  ApplicationUpdates.DateCaptured is null then 1
when  ApplicationUpdates.FullyCaptured is null then 2
when  ApplicationUpdates.Documents is null then 3
when  ApplicationUpdates.AcceptInstallment is null then 4
when  ApplicationDetails.CustomerSigDate is null then 5 else 6 end as Step, Notes,
case when  ApplicationUpdates.DateCaptured is null then Notes else null end as Step1Error,
case when  ApplicationUpdates.FullyCaptured is null then Notes else null end as Step2Error,
case when  ApplicationUpdates.Documents is null then Notes else null end as Step3Error,
case when  ApplicationUpdates.AcceptInstallment is null then Notes else null end as Step4Error,
case when  ApplicationDetails.CustomerSigDate is null then Notes else null end as Step5Error
FROM            ApplicationUpdates INNER JOIN
                         ApplicationDetails ON ApplicationUpdates.ApplicationID = ApplicationDetails.ApplicationID
WHERE        (ApplicationUpdates.ApplicationID = @ApplicationID)";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var dto = new ApplicationStepsDto
                            {

                                Step1 = reader.GetInt32(reader.GetOrdinal("Step")),
                                Step1Error = reader.IsDBNull(reader.GetOrdinal("Step1Error")) ? null : reader.GetString(reader.GetOrdinal("Step1Error")),
                                Step2 = reader.GetInt32(reader.GetOrdinal("Step")),
                                Step2Error = reader.IsDBNull(reader.GetOrdinal("Step2Error")) ? null : reader.GetString(reader.GetOrdinal("Step2Error")),
                                Step3 = reader.GetInt32(reader.GetOrdinal("Step")),
                                Step3Error = reader.IsDBNull(reader.GetOrdinal("Step3Error")) ? null : reader.GetString(reader.GetOrdinal("Step3Error")),
                                Step4 = reader.GetInt32(reader.GetOrdinal("Step")),
                                Step4Error = reader.IsDBNull(reader.GetOrdinal("Step4Error")) ? null : reader.GetString(reader.GetOrdinal("Step4Error")),
                                Step5 = reader.GetInt32(reader.GetOrdinal("Step")),
                                Step5Error = reader.IsDBNull(reader.GetOrdinal("Step5Error")) ? null : reader.GetString(reader.GetOrdinal("Step5Error"))
                            };
                            return dto;
                        }
                    }
                }
            }
            return null;
        }

        public async Task<ServiceResponse<bool>> CreateApplicationImgAsync(ApplicationImageDto ImageDto)
        {
            if (ImageDto.Files != null && ImageDto.Files.Any())
            {
                foreach (var file in ImageDto.Files)
                {
                    var uploadsFolder = Path.Combine(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Applications\" + ImageDto.ApplicationID);
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    UploadedFileDto _file = new UploadedFileDto();
                    _file.FileName = ImageDto.FileName;
                    _file.URL = @"https://smswizard.challenorfinance.co.za/documents/Applications/" + ImageDto.ApplicationID + @"/" + uniqueFileName + "";
                    _file.DocumentType = ImageDto.DocumentType;
                    ServiceResponse<bool> _upload = await AddToApplicationFiledb(_file, ImageDto.ApplicationID);
                    await CheckAndSetDataCapturedAsync(ImageDto.ApplicationID);
                    return _upload;
                }
            }
            ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
            serviceResponse.Data = false;
            serviceResponse.Success = false;
            serviceResponse.Message = "Upload Failed";
            return serviceResponse;
        }

        private async Task<ServiceResponse<bool>> AddToApplicationFiledb(UploadedFileDto _File, string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"INSERT INTO ApplicationFiles
                         (ApplicationID, DocumentType, URL, FileName, DateUploaded, Error)
VALUES        (@ApplicationID,@DocType,@URL,@FileName, GETDATE(), 0)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    command.Parameters.AddWithValue("@DocType", (object)_File.DocumentType ?? DBNull.Value);
                    command.Parameters.AddWithValue("@URL", (object)_File.URL ?? DBNull.Value);
                    command.Parameters.AddWithValue("@FileName", (object)_File.FileName ?? DBNull.Value);


                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application File Uploaded successfully." : "No file were uploaded.";

                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }

        public async Task<ServiceResponse<List<ApplicationNoteDto>>> GetApplicationNotesAsync(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<ApplicationNoteDto>>();
            var notes = new List<ApplicationNoteDto>();

            const string sql = "SELECT ID, ApplicationID, Sender, UserID, Message, [Timestamp] FROM dbo.ApplicationNotes WHERE ApplicationID = @ApplicationID ORDER BY [Timestamp] DESC;"; // Changed to ASC for chat flow

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.Add("@ApplicationID", SqlDbType.Int).Value = applicationId;

                        await connection.OpenAsync();
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var note = new ApplicationNoteDto
                                {
                                    // Mapping data, handling DBNull and numeric conversion
                                    ID = reader.GetInt64(reader.GetOrdinal("ID")),
                                    ApplicationID = reader.GetDecimal(reader.GetOrdinal("ApplicationID")).ToString() != null ? (decimal)reader.GetDecimal(reader.GetOrdinal("ApplicationID")) : 0,
                                    Sender = reader.IsDBNull(reader.GetOrdinal("Sender")) ? null : reader.GetString(reader.GetOrdinal("Sender")),
                                    UserID = reader.IsDBNull(reader.GetOrdinal("UserID")) ? null : reader.GetString(reader.GetOrdinal("UserID")),
                                    Message = reader.IsDBNull(reader.GetOrdinal("Message")) ? null : reader.GetString(reader.GetOrdinal("Message")),
                                    Timestamp = reader.GetDateTime(reader.GetOrdinal("Timestamp"))
                                };
                                notes.Add(note);
                            }
                        }
                    }
                }

                response.Data = notes;
                response.Message = notes.Count > 0 ? "Notes retrieved successfully." : "No notes found for this application.";
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred while retrieving notes: {ex.Message}";
                response.Data = new List<ApplicationNoteDto>();
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> PostApplicationNoteAsync(ApplicationNoteDto note)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            const string sql = @"
                INSERT INTO dbo.ApplicationNotes 
                    (ApplicationID, Sender, UserID, Message, [Timestamp])
                VALUES 
                    (@ApplicationID, @Sender, @UserID, @Message, @Timestamp);";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        // Add parameters from the DTO
                        command.Parameters.Add("@ApplicationID", SqlDbType.Decimal).Value = note.ApplicationID;
                        command.Parameters.Add("@Sender", SqlDbType.VarChar, 30).Value = (object)note.Sender ?? DBNull.Value;
                        command.Parameters.Add("@UserID", SqlDbType.VarChar, 20).Value = (object)note.UserID ?? DBNull.Value;
                        command.Parameters.Add("@Message", SqlDbType.VarChar, 250).Value = (object)note.Message ?? DBNull.Value;
                        command.Parameters.Add("@Timestamp", SqlDbType.DateTime).Value = DateTime.Now; // Use current time for timestamp

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();


                        if (rowsAffected > 0)
                        {

                            response.Data = true;
                            response.Message = "Note saved successfully.";
                        }
                        else
                        {
                            response.Success = false;
                            response.Message = "Note was not saved. Zero rows affected.";
                        }
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred while saving the note: {ex.Message}";
                return response;
            }
        }


        public async Task<ServiceResponse<int>> CreateNewApplicationAsync(ClientApplicationModel newApplication)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"INSERT INTO ApplicationData
                         (ApplicationID, Id_number, Firstname1, Surname, Nettsalary, AdditionalIncome, DebtReviewYes, DebtReviewNo, Phone_cell, Dealer_code, CreatedByUserID, Date_of_birth, DateApplyed, Address1, Suburb, City, PostCode, Sex, PartnerOrganisationID, PartnerBranchID, PartnerConsultantID, SalesAreaID, SalesRepresentativeID)
VALUES        (@ApplicationID,@IDNumber,@Name,@Surname,@NetSalary,@AdditionalIncome, 'False', 'True',@CellNo,
        Contact, @Dealer_code, @CreatedByUserID, @Date_of_birth, GETDATE(), @Address1, @Suburb, @City, @PostalCode, @Sex, @PartnerOrganisationID, @PartnerBranchID, @PartnerConsultantID, @SalesAreaID, @SalesRepresentativeID)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    //clsDatabase _clsDatabase = new clsDatabase();
                    string ApplicationID = _clsDatabase.Get_NextNo("ApplicationID", "", 3);
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    command.Parameters.AddWithValue("@IDNumber", (object)newApplication.IDNo ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Name", (object)newApplication.Name ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Surname", (object)newApplication.Surname ?? DBNull.Value);
                    command.Parameters.AddWithValue("@NetSalary", (object)newApplication.Salary ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AdditionalIncome", (object)newApplication.AdditionalIncome ?? DBNull.Value);
                    command.Parameters.AddWithValue("@CellNo", (object)newApplication.CellNumber ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Dealer_code", (object)newApplication.DealerCode ?? DBNull.Value);
                    command.Parameters.AddWithValue("@CreatedByUserID", (object)newApplication.CreatedByUserID ?? DBNull.Value);
                    command.Parameters.Add("@Date_of_birth", SqlDbType.DateTime).Value = GetDateOfBirthFromId(newApplication.IDNo);
                    command.Parameters.AddWithValue("@Address1", (object)newApplication.Address ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Suburb", (object)newApplication.Suburb ?? DBNull.Value);
                    command.Parameters.AddWithValue("@City", (object)newApplication.City ?? DBNull.Value);
                    command.Parameters.AddWithValue("@PostalCode", (object)newApplication.PostalCode ?? DBNull.Value);
                    command.Parameters.Add("@Sex", SqlDbType.VarChar).Value = GetGenderFromId(newApplication.IDNo);

                    await connection.OpenAsync();

                    // Query consultant's partner organization and branch assignments
                    string snapshotSql = @"
                        SELECT 
                            u.ID AS PartnerConsultantID,
                            u.PartnerOrganisationID,
                            u.PartnerBranchID,
                            a.SalesRepUserID AS SalesRepresentativeID,
                            a.SalesAreaID
                        FROM dbo.PWords u
                        LEFT JOIN dbo.PartnerBranchAssignments a ON u.PartnerBranchID = CAST(a.BranchID AS VARCHAR(50)) AND a.IsActive = 1
                        WHERE u.ID = @UserID";

                    string snapshotOrg = null;
                    string snapshotBranch = null;
                    string snapshotConsultant = null;
                    string snapshotArea = null;
                    string snapshotRep = null;

                    using (var snapCmd = new SqlCommand(snapshotSql, connection))
                    {
                        snapCmd.Parameters.AddWithValue("@UserID", newApplication.CreatedByUserID ?? (object)DBNull.Value);
                        using (var reader = await snapCmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                snapshotConsultant = reader["PartnerConsultantID"]?.ToString();
                                snapshotOrg = reader["PartnerOrganisationID"]?.ToString();
                                snapshotBranch = reader["PartnerBranchID"]?.ToString();
                                snapshotRep = reader["SalesRepresentativeID"]?.ToString();
                                snapshotArea = reader["SalesAreaID"]?.ToString();
                            }
                        }
                    }

                    command.Parameters.AddWithValue("@PartnerOrganisationID", string.IsNullOrEmpty(snapshotOrg) ? (object)DBNull.Value : snapshotOrg);
                    command.Parameters.AddWithValue("@PartnerBranchID", string.IsNullOrEmpty(snapshotBranch) ? (object)DBNull.Value : snapshotBranch);
                    command.Parameters.AddWithValue("@PartnerConsultantID", string.IsNullOrEmpty(snapshotConsultant) ? (object)DBNull.Value : snapshotConsultant);
                    command.Parameters.AddWithValue("@SalesAreaID", string.IsNullOrEmpty(snapshotArea) ? (object)DBNull.Value : snapshotArea);
                    command.Parameters.AddWithValue("@SalesRepresentativeID", string.IsNullOrEmpty(snapshotRep) ? (object)DBNull.Value : snapshotRep);

                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<int> serviceResponse = new ServiceResponse<int>();
                        serviceResponse.Data = Convert.ToInt32(ApplicationID);
                        serviceResponse.Success = true;
                        serviceResponse.Message = "Application File Created successfully.";

                        try
                        {
                            long newAppId;
                            long.TryParse(ApplicationID, out newAppId);
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_CREATED",
                                "Application Created",
                                "HeroHubRest",
                                newAppId > 0 ? newAppId : (long?)null,
                                clientId: Convert.ToString(newApplication.IDNo),
                                user: Convert.ToString(newApplication.CreatedByUserID),
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { newApplication.DealerCode }));
                        }
                        catch { /* audit must never affect application creation */ }

                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<int> serviceResponse = new ServiceResponse<int>();
                        serviceResponse.Data = Convert.ToInt32(ApplicationID);
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }


        public async Task<ServiceResponse<List<ApplicationProgressLogDto>>> GetProgressLogAsync(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<ApplicationProgressLogDto>>();
            var logEntries = new List<ApplicationProgressLogDto>();

            const string sql = @"
                SELECT ApplicationID, StepName, StartDate, EndDate, Status, UserID, Notes, isWizard
                FROM dbo.ApplicationProgressLog
                WHERE ApplicationID = @ApplicationID 
                ORDER BY StartDate ASC, LogID ASC";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    // Use Dapper for clean mapping
                    var parameters = new { ApplicationID = applicationId };
                    var result = await connection.QueryAsync<ApplicationProgressLogDto>(sql, parameters);
                    logEntries = result.ToList();
                }

                response.Data = logEntries;
                response.Message = logEntries.Count > 0 ? "Progress log retrieved successfully." : "No log entries found.";
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred while retrieving the progress log: {ex.Message}";
                response.Data = new List<ApplicationProgressLogDto>();
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> CreateProgressLogEntryAsync(ApplicationProgressLogDto logEntry)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // SQL to insert a new log entry. LogID is auto-generated.
            const string sql = @"
                INSERT INTO dbo.ApplicationProgressLog 
                    (ApplicationID, StepName, StartDate, Status, UserID, Notes, isWizard)
                VALUES 
                    (@ApplicationID, @StepName, @StartDate, @Status, @UserID, @Notes, @isWizard)";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ApplicationID", logEntry.ApplicationID);
                        command.Parameters.AddWithValue("@StepName", logEntry.StepName);
                        command.Parameters.AddWithValue("@StartDate", logEntry.StartDate);
                        command.Parameters.AddWithValue("@Status", logEntry.Status);
                        command.Parameters.AddWithValue("@UserID", (object)logEntry.UserID ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Notes", (object)logEntry.Notes ?? DBNull.Value);
                        command.Parameters.AddWithValue("@isWizard", logEntry.isWizard);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? $"Log entry '{logEntry.StepName}' created successfully." : "Failed to create log entry.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"An error occurred while creating the log entry: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> UpdateProgressLogEntryAsync(long logId, ApplicationProgressLogDto logEntry)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // SQL to update an existing log entry by LogID. 
            // Primarily used to set EndDate and change Status to 'Completed'
            const string sql = @"
                UPDATE dbo.ApplicationProgressLog
                SET EndDate = @EndDate, 
                    Status = @Status, 
                    Notes = @Notes, 
                    UserID = @UserID,
                    isWizard = @isWizard
                WHERE LogID = @LogID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@LogID", logId);
                        // These fields are the ones likely to be updated upon step completion
                        command.Parameters.AddWithValue("@EndDate", (object)logEntry.EndDate ?? DateTime.Now); // Use current time if EndDate is null in DTO
                        command.Parameters.AddWithValue("@Status", logEntry.Status);
                        command.Parameters.AddWithValue("@Notes", (object)logEntry.Notes ?? DBNull.Value);
                        command.Parameters.AddWithValue("@UserID", (object)logEntry.UserID ?? DBNull.Value);
                        command.Parameters.AddWithValue("@isWizard", logEntry.isWizard);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? "Log entry updated successfully." : "Log entry not found or no changes made.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"An error occurred while updating the log entry: {ex.Message}";
                return response;
            }
        }

        /// <summary>
        /// Extracts the Date of Birth from the first six digits of a South African ID number.
        /// Assumes a 13-digit format.
        /// </summary>
        /// <param name="idNumber">The full 13-digit SA ID number string (e.g., "8108215272082").</param>
        /// <returns>A DateTime object representing the date of birth, or null if parsing fails.</returns>
        private static DateTime? GetDateOfBirthFromId(string idNumber)
        {
            if (string.IsNullOrWhiteSpace(idNumber) || idNumber.Length != 13 || !long.TryParse(idNumber, out _))
            {
                // Invalid format for a standard SA ID
                return null;
            }

            // The date of birth is contained in the first 6 digits (YYMMDD)
            string dateString = idNumber.Substring(0, 6);

            // Try to parse the date. We use "yyMMdd" format and guess the century.
            // SA IDs typically use the current century for dates after the year 30 (to account for older citizens),
            // but since 1981-08-21 is before 2000, we expect it to be 19XX.
            // DateTimeStyles.AssumeLocal will handle the date, but Calendar.TwoDigitYearMax controls the century.
            // By default, C# handles two-digit years from Date.Now - 100 to Date.Now + 1. 
            // This usually means any year >= 30 is 20th century. We use a custom setting for robustness.

            DateTime dob;

            // Use a culture that doesn't interfere with date format (like InvariantCulture)
            // and specify how to interpret the two-digit year.
            if (DateTime.TryParseExact(
                    dateString,
                    "yyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out dob))
            {
                // Handle the century explicitly based on standard SA ID conventions.
                // If the parsed year is greater than or equal to a cutoff (e.g., current year - 100), 
                // the system assumes the current century. We correct it to 19XX if necessary.

                int currentYear = DateTime.Now.Year;
                int century = dob.Year > (currentYear % 100) ? 1900 : 2000;

                // An ID number date like '000101' can represent 2000-01-01 or 1900-01-01.
                // In SA IDs, a date representing a living person born in the 20th century (1900s)
                // will typically have a 2-digit year greater than the current 2-digit year (e.g., '81' > '25').

                // Let's use a simpler logic relying on .NET's ability to interpret 'yy' correctly 
                // for the last 100 years, which is usually sufficient for ID parsing.
                // For the example 810821, .NET correctly interprets it as 1981.

                return dob;
            }

            return null; // Parsing failed for any reason
        }
        public enum Gender
        {
            U,
            M,
            F
        }
        public static Gender GetGenderFromId(string idNumber)
        {
            // 1. Basic validation
            if (string.IsNullOrEmpty(idNumber) || idNumber.Length != 13)
            {
                return Gender.U;
            }

            // 2. Ensure all characters are digits
            if (!idNumber.All(char.IsDigit))
            {
                return Gender.U;
            }

            // 3. Get the 7th character (at index 6)
            char genderChar = idNumber[6];

            // 4. Parse the character to an integer
            if (!int.TryParse(genderChar.ToString(), out int genderDigit))
            {
                return Gender.U; // Should not happen if .All(char.IsDigit) passed
            }

            // 5. Determine gender
            if (genderDigit >= 5 && genderDigit <= 9)
            {
                return Gender.M;
            }
            else if (genderDigit >= 0 && genderDigit <= 4)
            {
                return Gender.F;
            }
            else
            {
                return Gender.U; // Should not be possible with a single digit
            }
        }
        public async Task<ClientApplicationModel?> GetLastApplicationByClientIDAsync(string idNumber)
        {
            //clsDatabase _db = new clsDatabase();

            // SQL to fetch the necessary fields for ClientApplicationModel from ApplicationData.
            // It orders by a creation date/ApplicationID descending to get the 'last' one.
            // NOTE: You must have 'ID_number' and 'CreatedByUserID' in ApplicationData for this to work.
            string sql = @"
        SELECT TOP 1 
            Firstname1 AS Name, 
            Surname, 
            Address1 AS Address, 
            suburb AS Suburb,
            City,
            PostCode AS PostalCode,
            EmployerName, 
            Phone_cell AS CellNumber, 
            Nettsalary AS Salary, 
            AdditionalIncome,
            CASE WHEN DebtReviewYes = 'True' THEN 'Yes' ELSE 'No' END AS DebtReviewChoice,
            Id_number AS IDNo,
            Dealer_code AS DealerCode,
            CreatedByUserID , Appr_Decl
        FROM [dbo].[ApplicationData]
        WHERE Id_number = @IdNumber
        ORDER BY ApplicationID DESC; -- Order by the ApplicationID (PK) to get the most recent entry
    ";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var parameters = new { IdNumber = idNumber };
                    // Dapper query to map the result directly to ClientApplicationModel
                    var result = await connection.QueryFirstOrDefaultAsync<ClientApplicationModel>(sql, parameters);
                    return result; // Returns the model or null if not found
                }
            }
            catch (Exception ex)
            {
                // Log the exception
                Console.WriteLine($"Error fetching last application for ID {idNumber}: {ex.Message}");
                return null;
            }
        }

        public async Task<ApplicationUpdatesDto> GetApplicationUpdatesAsync(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            string sql = @"
        SELECT ApplicationID, AdditionalInfoError, AdditionalInfoErronNote, UploadedDocsError, UploadedDocsErrorNote
        FROM [dbo].[ApplicationUpdates]
        WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                // Using Dapper is generally cleaner if available, but here we use SqlCommand/SqlDataReader
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new ApplicationUpdatesDto
                            {
                                ApplicationID = reader.IsDBNull(reader.GetOrdinal("ApplicationID")) ? 0 : reader.GetDecimal(reader.GetOrdinal("ApplicationID")),
                                AdditionalInfoError = reader.IsDBNull(reader.GetOrdinal("AdditionalInfoError")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("AdditionalInfoError")),
                                AdditionalInfoErronNote = reader.IsDBNull(reader.GetOrdinal("AdditionalInfoErronNote")) ? null : reader.GetString(reader.GetOrdinal("AdditionalInfoErronNote")),
                                UploadedDocsError = reader.IsDBNull(reader.GetOrdinal("UploadedDocsError")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("UploadedDocsError")),
                                UploadedDocsErrorNote = reader.IsDBNull(reader.GetOrdinal("UploadedDocsErrorNote")) ? null : reader.GetString(reader.GetOrdinal("UploadedDocsErrorNote")),
                            };
                        }
                    }
                }
            }
            // Return a default, empty DTO if no record is found, preventing null reference errors.
            return new ApplicationUpdatesDto { ApplicationID = applicationId };
        }

        public async Task<ServiceResponse<bool>> UpdateApplicationStatusAndReasonAsync(int applicationId, string apprDeclStatus, string reason)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // SQL to update the Appr_Decl status and Reason in the main ApplicationData table
            // Set ApprovedDatetime (reused as terminal datetime) to GETDATE() for approved (A), declined (D), cancelled (C), or NULL for reinstate
            const string sql = @"
                UPDATE [dbo].[ApplicationData]
                SET Appr_Decl = @ApprDeclStatus,
                    Reason = @Reason,
                    ApprovedDatetime = CASE 
                        WHEN @ApprDeclStatus IN ('C', 'D', 'A') THEN GETDATE() 
                        WHEN @ApprDeclStatus IS NULL THEN NULL 
                        ELSE ApprovedDatetime 
                    END
                WHERE ApplicationID = @ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ApplicationID", applicationId);
                        // Status: 'D' (Declined), 'R' (Refer), 'A' (Approved/Passed)
                        command.Parameters.AddWithValue("@ApprDeclStatus", (object)apprDeclStatus ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Reason", (object)reason ?? DBNull.Value);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? "Application status updated successfully." : "Application not found or no changes made.";

                        if (rowsAffected > 0)
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_STATUS_CHANGED",
                                $"Status Changed: {apprDeclStatus}",
                                "HeroHubRest",
                                applicationId,
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { apprDeclStatus, reason }));
                        }

                        if (rowsAffected > 0 && (apprDeclStatus == "A" || apprDeclStatus == "Approved"))
                        {
                            try
                            {
                                using (var scope = _serviceProvider.CreateScope())
                                {
                                    var commissionService = scope.ServiceProvider.GetService<HeroHubRest.Interfaces.ICommissionInterface>();
                                    if (commissionService != null)
                                    {
                                        await commissionService.CalculateDealCommissionAsync(applicationId);
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                // Log but do not block status update transaction completion
                                Console.WriteLine($"Error triggering commission calculation on approval: {ex.Message}");
                            }
                        }
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"An error occurred while updating the application status: {ex.Message}";
                return response;
            }
        }

        public async Task<List<ApplicationLogDto>> GetApplicationLogsAsync(int applicationId)
        {
            List<ApplicationLogDto> logs = new List<ApplicationLogDto>();
            //clsDatabase _db = new clsDatabase();
            // IMPORTANT: Replace [dbo].[ApplicationLogs] with your actual table name
             string sql = @"
             SELECT        ApplicationProgressLog.LogID AS ApplicationLogID, 
                           ApplicationProgressLog.ApplicationID, 
                           CASE 
                               WHEN PWords.PName IS NOT NULL AND LTRIM(RTRIM(PWords.PName)) <> '' THEN PWords.PName 
                               WHEN ApplicationProgressLog.UserID IS NOT NULL AND LTRIM(RTRIM(ApplicationProgressLog.UserID)) <> '' THEN ApplicationProgressLog.UserID 
                               ELSE 'System' 
                           END AS LoggedByUserName, 
                           ApplicationProgressLog.UserID AS LoggedByUserID, 
                           ApplicationProgressLog.StartDate AS DateLogged, 
                           ApplicationProgressLog.StepName AS LogType, 
                           ApplicationProgressLog.Notes AS LogDetails, 
                           ApplicationProgressLog.isWizard
             FROM          ApplicationProgressLog 
             LEFT OUTER JOIN PWords ON ApplicationProgressLog.UserID = PWords.ID OR ApplicationProgressLog.UserID = PWords.PName
             WHERE        (ApplicationProgressLog.ApplicationID = @ApplicationID)
             ORDER BY DateLogged DESC";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var log = new ApplicationLogDto
                            {
                                // ADO.NET Mapping using Get methods and IsDBNull checks
                                ApplicationLogID = reader.GetInt64(reader.GetOrdinal("ApplicationLogID")),
                                ApplicationID = reader.GetDecimal(reader.GetOrdinal("ApplicationID")),
                                LoggedByUserID = reader.IsDBNull(reader.GetOrdinal("LoggedByUserID")) ? null : reader.GetString(reader.GetOrdinal("LoggedByUserID")),
                                LoggedByUserName = reader.IsDBNull(reader.GetOrdinal("LoggedByUserName")) ? null : reader.GetString(reader.GetOrdinal("LoggedByUserName")),
                                DateLogged = reader.GetDateTime(reader.GetOrdinal("DateLogged")), // DateTime is typically non-nullable in logs
                                LogType = reader.IsDBNull(reader.GetOrdinal("LogType")) ? null : reader.GetString(reader.GetOrdinal("LogType")),
                                LogDetails = reader.IsDBNull(reader.GetOrdinal("LogDetails")) ? null : reader.GetString(reader.GetOrdinal("LogDetails")),
                                isWizard = !reader.IsDBNull(reader.GetOrdinal("isWizard")) && reader.GetBoolean(reader.GetOrdinal("isWizard"))
                            };
                            logs.Add(log);
                        }
                    }
                }
            }
            return logs;
        }



        // -------------------------------------------------------------
        // REPO RATE IMPLEMENTATIONS
        // -------------------------------------------------------------

        public async Task<ServiceResponse<ApplicationRepoRateDto>> GetActiveRepoRateAsync()
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<ApplicationRepoRateDto>();
            // Note: Corrected table name to ApplicationRepoRate
            const string sql = @"
                SELECT TOP 1 ID, [Date], Rate, isActive 
                FROM [dbo].[ApplicationRepoRate] 
                WHERE isActive = 1 
                ORDER BY [Date] DESC";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await connection.QueryFirstOrDefaultAsync<ApplicationRepoRateDto>(sql);
                    if (result != null)
                    {
                        response.Data = result;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "No active repo rate found.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<List<ApplicationRepoRateDto>>> GetAllRepoRatesAsync()
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<ApplicationRepoRateDto>>();
            const string sql = "SELECT ID, [Date], Rate, isActive FROM [dbo].[ApplicationRepoRate] ORDER BY [Date] DESC";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await connection.QueryAsync<ApplicationRepoRateDto>(sql);
                    response.Data = result.ToList();
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<ApplicationRepoRateDto>> GetRepoRateByIdAsync(long id)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<ApplicationRepoRateDto>();
            const string sql = "SELECT ID, [Date], Rate, isActive FROM [dbo].[ApplicationRepoRate] WHERE ID = @ID";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await connection.QueryFirstOrDefaultAsync<ApplicationRepoRateDto>(sql, new { ID = id });
                    if (result != null)
                    {
                        response.Data = result;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Repo rate not found.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<long>> CreateRepoRateAsync(ApplicationRepoRateDto rateDto)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<long>();
            // Note: If isActive is true, we should probably deactivate all other rates.
            // This implementation just adds the new one.
            const string sql = @"
                INSERT INTO [dbo].[ApplicationRepoRate] ([Date], Rate, isActive) 
                VALUES (@Date, @Rate, @isActive);
                SELECT CAST(SCOPE_IDENTITY() AS bigint);";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Date", rateDto.Date);
                        command.Parameters.AddWithValue("@Rate", rateDto.Rate);
                        command.Parameters.AddWithValue("@isActive", rateDto.isActive);

                        await connection.OpenAsync();
                        long newId = (long)await command.ExecuteScalarAsync();

                        response.Data = newId;
                        response.Message = "Repo rate created successfully.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> UpdateRepoRateAsync(ApplicationRepoRateDto rateDto)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            const string sql = @"
                UPDATE [dbo].[ApplicationRepoRate]
                SET [Date] = @Date,
                    Rate = @Rate,
                    isActive = @isActive
                WHERE ID = @ID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ID", rateDto.ID);
                        command.Parameters.AddWithValue("@Date", rateDto.Date);
                        command.Parameters.AddWithValue("@Rate", rateDto.Rate);
                        command.Parameters.AddWithValue("@isActive", rateDto.isActive);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? "Repo rate updated successfully." : "Repo rate not found or no changes made.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> DeactivateRepoRateAsync(long id)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            const string sql = "UPDATE [dbo].[ApplicationRepoRate] SET isActive = 0 WHERE ID = @ID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ID", id);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? "Repo rate deactivated." : "Repo rate not found.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred: {ex.Message}";
                return response;
            }
        }
        private decimal CalculateAffordability(decimal income)
        {
            // Rule 1: Decline
            // If income < R 1 500.00 then decline
            if (income < 1500.00m)
            {
                return 0; // Represents the "decline" status
            }

            // Rule 2: >= R 1 500.00 and < R 6 250.00
            // We already know income is >= 1500, so we only check the upper bound.
            if (income < 6250.00m)
            {
                // Formula: (( Income ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“ 800.00 ) x 0.0675 ) + 800.00
                return ((income - 800.00m) * 0.0675m) + 800.00m;
            }

            // Rule 3: >= R 6 250.00 and < R 25 000.00
            if (income < 25000.00m)
            {
                // Formula: (( Income ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“ 1168.00 ) x 0.0900 ) + 1 168.00
                // Note: Corrected 0.0900.00 to 0.09m
                return ((income - 1168.00m) * 0.09m) + 1168.00m;
            }

            // Rule 4: >= R 25 000.00 and < R 50 000.00
            if (income < 50000.00m)
            {
                // Formula: (( Income ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“ 2855.00 ) x 0.0820 ) + 2855.00
                // Note: Corrected 0.0820.00 to 0.082m
                return ((income - 2855.00m) * 0.082m) + 2855.00m;
            }

            // Rule 5: >= R 50 000.00
            // If the code reaches this point, the income is >= 50,000.00
            else
            {
                // Formula: (( Income ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“ 4905.00 ) x 0.0675 ) + 4905.00
                // Note: Corrected 0.0675.00 to 0.0675m
                return ((income - 4905.00m) * 0.0675m) + 4905.00m;
            }
        }
        public async Task<ServiceResponse<bool>> UpdatePreApprovalSurplusAsync(int applicationId, decimal income)
        {
            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            var response = new ServiceResponse<bool>();
            string ssql = "";

            ssql =
                @" SELECT        cr.ApplicationID, SUM(cpa.INSTALMENT_AMOUNT) AS TotalInstallments, ApplicationData.Nettsalary + ApplicationData.AdditionalIncome AS income
FROM            CreditReport AS cr INNER JOIN
                         CPA_Accounts AS cpa ON cr.CC_ENQUIRY_ID = cpa.CC_ENQUIRY_ID RIGHT OUTER JOIN
                         ApplicationData ON cr.ApplicationID = ApplicationData.ApplicationID
WHERE        (cpa.STATUS_CODE_DESC = 'OPEN/CURRENT') AND (ApplicationData.ApplicationID = @ApplicationID) AND (Not(SUBSCRIBER_NAME like '%Challenor%'))
GROUP BY cr.ApplicationID, ApplicationData.Nettsalary, ApplicationData.AdditionalIncome
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.Parameters.AddWithValue("@ApplicationID", applicationId);
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            decimal surplus = 0.00m;
            if (dt.Rows.Count > 0)
            {
                try
                {
                    decimal totalInstallments = Convert.ToDecimal(dt.Rows[0]["TotalInstallments"]);
                    income = Convert.ToDecimal(dt.Rows[0]["income"]);
                    surplus = (income - totalInstallments);
                }
                catch
                {

                }

            }
            else
            {
                surplus = income;
            }
            if (await UpdateFinalSurplus(applicationId, surplus, income))
            {
                response.Success = false;
                response.Data = true;
                response.Message = "Pre-approval surplus updated successfully.";
                return response;
            }
            response.Success = false;
            response.Data = false;
            response.Message = $"An error occurred while updating the surplus";
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdatePreApproveSurplusDirectAsync(int applicationId, decimal amount)
        {
            var response = new ServiceResponse<bool>();
            const string sql = @"
                UPDATE ApplicationData
                SET PreApproveSurplus = @Amount
                WHERE ApplicationID = @ApplicationID AND AgreedDateTime IS NULL";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ApplicationID", applicationId);
                        command.Parameters.AddWithValue("@Amount", amount);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 
                            ? "Pre-offered amount updated successfully." 
                            : "Application cannot be updated because it has already proceeded past Step 2: Preapproval.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"An error occurred while updating the pre-offered amount: {ex.Message}";
                return response;
            }
        }

        private async Task<bool> UpdateFinalSurplus(int ApplicationId, decimal Surplus, decimal income)
        {

            //clsDatabase _db = new clsDatabase();

            decimal livingexpences = CalculateAffordability(income);
            // The CTE-based query to calculate and update the surplus
            const string sql = @"
               
               UPDATE       ApplicationData
SET                PreApproveSurplus = @PreSurplus
WHERE        (ApplicationID = @ApplicationID);
            ";

            try
            {
                decimal PreSurplusPer = await ProcessSurplusRule(Surplus);

                decimal PreSurplus = Surplus * PreSurplusPer;

                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        // Use a parameter to prevent SQL injection
                        command.Parameters.AddWithValue("@ApplicationID", ApplicationId);
                        command.Parameters.AddWithValue("@PreSurplus", PreSurplus);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {

                return false;
            }
        }

        private async Task<decimal> ProcessSurplusRule(decimal Surplus)
        {
            //clsDatabase _db = new clsDatabase();
            List<RuleDto> rules = new List<RuleDto>();
            string ssql = @"
                SELECT 
                    r.RuleID, r.CategoryID, c.CategoryName, r.RuleName, r.RuleKey, 
                    r.RuleType, r.ComparisonField, r.ComparisonOperator, r.ComparisonValue, 
                    r.FailureAction, r.FailureReason, r.IsActive
                FROM 
                    Rules r 
                INNER JOIN 
                    RuleCategory c ON r.CategoryID = c.CategoryID
                    WHERE CategoryName = 'Surplus Calculation'
                ORDER BY 
                    c.SequenceOrder, r.RuleID;
            ";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlCommand cmd = new SqlCommand(ssql, connection);
                await connection.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        rules.Add(new RuleDto
                        {
                            RuleID = reader.GetInt32(reader.GetOrdinal("RuleID")),
                            CategoryID = reader.GetInt32(reader.GetOrdinal("CategoryID")),
                            CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                            RuleName = reader.GetString(reader.GetOrdinal("RuleName")),
                            RuleKey = reader.GetString(reader.GetOrdinal("RuleKey")),
                            RuleType = reader.GetString(reader.GetOrdinal("RuleType")),
                            ComparisonField = reader.IsDBNull(reader.GetOrdinal("ComparisonField")) ? null : reader.GetString(reader.GetOrdinal("ComparisonField")),
                            ComparisonOperator = reader.IsDBNull(reader.GetOrdinal("ComparisonOperator")) ? null : reader.GetString(reader.GetOrdinal("ComparisonOperator")),
                            ComparisonValue = reader.IsDBNull(reader.GetOrdinal("ComparisonValue")) ? null : reader.GetString(reader.GetOrdinal("ComparisonValue")),
                            FailureAction = reader.GetString(reader.GetOrdinal("FailureAction")),
                            FailureReason = reader.IsDBNull(reader.GetOrdinal("FailureReason")) ? null : reader.GetString(reader.GetOrdinal("FailureReason")),
                            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                        });
                    }
                }
            }
            decimal conditionMet = 0.00m;
            foreach (var rule in rules)
            {

                switch (rule.RuleKey)
                {

                    case "1._SURPLUS_CALCULATION":
                        string[] Values = rule.ComparisonValue.Split(",");

                        // Check if we have at least 3 values (Min, Max, Result)
                        if (Values.Length >= 3)
                        {
                            // Parse the strings into numbers. 
                            // Using TryParse is safer in case the database string is malformatted.
                            bool minParsed = decimal.TryParse(Values[0].Trim(), out decimal minVal);
                            bool maxParsed = decimal.TryParse(Values[1].Trim(), out decimal maxVal);
                            bool resultParsed = decimal.TryParse(Values[2].Trim(), out decimal scoreVal);

                            if (minParsed && maxParsed && resultParsed)
                            {
                                // Check if Surplus is between the first two values (inclusive)
                                if (Surplus >= minVal && Surplus <= maxVal)
                                {
                                    // Set conditionMet to the 3rd value
                                    conditionMet = scoreVal;
                                }
                            }
                        }

                        break;
                    case "2._SURPLUS_CALCULATION":
                        string[] Values2 = rule.ComparisonValue.Split(",");

                        // Check if we have at least 3 values (Min, Max, Result)
                        if (Values2.Length >= 3)
                        {
                            // Parse the strings into numbers. 
                            // Using TryParse is safer in case the database string is malformatted.
                            bool minParsed = decimal.TryParse(Values2[0].Trim(), out decimal minVal);
                            bool maxParsed = decimal.TryParse(Values2[1].Trim(), out decimal maxVal);
                            bool resultParsed = decimal.TryParse(Values2[2].Trim(), out decimal scoreVal);

                            if (minParsed && maxParsed && resultParsed)
                            {
                                // Check if Surplus is between the first two values (inclusive)
                                if (Surplus >= minVal && Surplus <= maxVal)
                                {
                                    // Set conditionMet to the 3rd value
                                    conditionMet = scoreVal;
                                }
                            }
                        }

                        break;
                    case "3._SURPLUS_CALCULATION":
                        string[] Values3 = rule.ComparisonValue.Split(",");

                        // Check if we have at least 3 values (Min, Max, Result)
                        if (Values3.Length >= 3)
                        {
                            // Parse the strings into numbers. 
                            // Using TryParse is safer in case the database string is malformatted.
                            bool minParsed = decimal.TryParse(Values3[0].Trim(), out decimal minVal);
                            bool maxParsed = decimal.TryParse(Values3[1].Trim(), out decimal maxVal);
                            bool resultParsed = decimal.TryParse(Values3[2].Trim(), out decimal scoreVal);

                            if (minParsed && maxParsed && resultParsed)
                            {
                                // Check if Surplus is between the first two values (inclusive)
                                if (Surplus >= minVal && Surplus <= maxVal)
                                {
                                    // Set conditionMet to the 3rd value
                                    conditionMet = scoreVal;
                                }
                            }
                        }

                        break;
                    case "4._SURPLUS_CALCULATION":
                        string[] Values4 = rule.ComparisonValue.Split(",");

                        // Check if we have at least 3 values (Min, Max, Result)
                        if (Values4.Length >= 3)
                        {
                            // Parse the strings into numbers. 
                            // Using TryParse is safer in case the database string is malformatted.
                            bool minParsed = decimal.TryParse(Values4[0].Trim(), out decimal minVal);
                            bool maxParsed = decimal.TryParse(Values4[1].Trim(), out decimal maxVal);
                            bool resultParsed = decimal.TryParse(Values4[2].Trim(), out decimal scoreVal);

                            if (minParsed && maxParsed && resultParsed)
                            {
                                // Check if Surplus is between the first two values (inclusive)
                                if (Surplus >= minVal && Surplus <= maxVal)
                                {
                                    // Set conditionMet to the 3rd value
                                    conditionMet = scoreVal;
                                }
                            }
                        }
                        break;
                    //return conditionMet;
                    case "5._SURPLUS_CALCULATION":
                        string[] Values5 = rule.ComparisonValue.Split(",");

                        // Check if we have at least 3 values (Min, Max, Result)
                        if (Values5.Length >= 3)
                        {
                            // Parse the strings into numbers. 
                            // Using TryParse is safer in case the database string is malformatted.
                            bool minParsed = decimal.TryParse(Values5[0].Trim(), out decimal minVal);
                            bool maxParsed = decimal.TryParse(Values5[1].Trim(), out decimal maxVal);
                            bool resultParsed = decimal.TryParse(Values5[2].Trim(), out decimal scoreVal);

                            if (minParsed && maxParsed && resultParsed)
                            {
                                // Check if Surplus is between the first two values (inclusive)
                                if (Surplus >= minVal && Surplus <= maxVal)
                                {
                                    // Set conditionMet to the 3rd value
                                    conditionMet = scoreVal;
                                }
                            }
                        }

                        break;
                    //return conditionMet;
                    case "6._SURPLUS_CALCULATION":
                        string[] Values6 = rule.ComparisonValue.Split(",");

                        // Check if we have at least 3 values (Min, Max, Result)
                        if (Values6.Length >= 2)
                        {
                            // Parse the strings into numbers. 
                            // Using TryParse is safer in case the database string is malformatted.
                            bool minParsed = decimal.TryParse(Values6[0].Trim(), out decimal minVal);
                            bool resultParsed = decimal.TryParse(Values6[1].Trim(), out decimal scoreVal);

                            if (minParsed && resultParsed)
                            {
                                // Check if Surplus is between the first two values (inclusive)
                                if (Surplus >= minVal)
                                {
                                    // Set conditionMet to the 3rd value
                                    conditionMet = scoreVal;
                                }
                            }
                        }

                        break;


                    default:
                        // If a RuleKey is defined in the database but not handled here, it acts as a pass-through.
                        conditionMet = 0;
                        return conditionMet;
                }

            }
            return conditionMet;

        }

        private async Task<string> GetDealerType(string DealerCode)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<DealerDto>();

            // Your requested SQL Query
            string sql = @"
                SELECT Line, SalesRep, DealerName, DealerCode, Dlr_Cnslt, No_Deals_Y_N, 
                       Lnkd_Cnslt_Cd_1, Lnkd_Cnslt_Cd_2, Lnkd_Cnslt_Cd_3, Address, 
                       Address1, Address2, Address3, City, PostalCode, Tel, Fax, 
                       Dlr_Type_HFO, Min_Score, Cell, Owner, Contact, ContactNo, 
                       Owner_SA_ID, Spivs, Allocation_C_M_S, Cnslt_Per, Str_Per, Basic_Amt
                FROM Dealers
                WHERE (DealerCode = @DealerCode)";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    // Dapper maps the columns to the DTO properties automatically
                    var result = await connection.QueryFirstOrDefaultAsync<DealerDto>(sql, new { DealerCode = DealerCode });

                    if (result != null)
                    {

                        return result.Dlr_Type_HFO;
                    }
                    else
                    {
                        return "O";
                    }

                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving dealer: {ex.Message}";
                return "O";
            }
        }

        private async Task<string> GetUserIDFromDealerCode(string dlrType)
        {
            string sql = @"SELECT TOP 1 ID FROM PWords WHERE DealerID = @dlrType OR RepID = @dlrType OR ConsultentID = @dlrType";
            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    return await connection.QueryFirstOrDefaultAsync<string>(sql, new { dlrType = dlrType });
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<ServiceResponse<decimal>> GetInterestRateAsync(string dlrType, decimal nettIncome, string ApplicationID)
        {
            var response = new ServiceResponse<decimal>();

            try
            {
                // 1. Get active Repo Rate from ApplicationRepoRate
                var repoRateResponse = await GetActiveRepoRateAsync();
                if (!repoRateResponse.Success || repoRateResponse.Data == null)
                {
                    response.Success = false;
                    response.Message = "Could not retrieve the active repo rate. Cannot calculate interest.";
                    return response;
                }

                decimal repoRate = repoRateResponse.Data.Rate;

                // 2. Resolve Goods Category for Application Context
                string branchId = null;
                string partnerOrgId = null;
                string userId = null;
                string appSource = null;

                if (!string.IsNullOrEmpty(ApplicationID))
                {
                    using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                    {
                        var appData = await conn.QueryFirstOrDefaultAsync<dynamic>(
                            "SELECT PartnerBranchID, PartnerOrganisationID, CreatedByUserID, ApplicationSource FROM dbo.ApplicationData WHERE ApplicationID = @ApplicationID",
                            new { ApplicationID = ApplicationID });

                        if (appData != null)
                        {
                            branchId = appData.PartnerBranchID?.ToString();
                            partnerOrgId = appData.PartnerOrganisationID?.ToString();
                            userId = appData.CreatedByUserID?.ToString();
                            appSource = appData.ApplicationSource?.ToString();
                        }
                    }
                }

                var goodsCategoryService = _serviceProvider.GetService<IGoodsCategoryInterface>();
                SharedModels.DTO.GoodsCategories.GoodsCategoryDto category = null;
                if (goodsCategoryService != null)
                {
                    var resolvedRes = await goodsCategoryService.ResolveGoodsCategoryAsync(dlrType, branchId, partnerOrgId, userId, appSource);
                    if (resolvedRes.Success)
                    {
                        category = resolvedRes.Data;
                    }
                }

                decimal calculatedRate;
                int? categoryId = category?.CategoryID;
                string categoryName = category?.CategoryName ?? "Unknown";

                if (category != null)
                {
                    if (category.RuleType == "Developmental")
                    {
                        decimal threshold = category.IncomeThreshold ?? 7500.00m;
                        decimal devMargin = category.LowIncomeMargin ?? 27.00m;
                        decimal stdMargin = category.BaseMargin;

                        if (nettIncome < threshold)
                        {
                            calculatedRate = repoRate + devMargin;
                            response.Message = $"{categoryName} Developmental Rate applied (Repo {repoRate:F2}% + {devMargin:F2}% = {calculatedRate:F2}%).";
                        }
                        else
                        {
                            calculatedRate = repoRate + stdMargin;
                            response.Message = $"{categoryName} Standard Rate applied (Repo {repoRate:F2}% + {stdMargin:F2}% = {calculatedRate:F2}%).";
                        }
                    }
                    else // Standard or Fixed or Custom
                    {
                        decimal stdMargin = category.BaseMargin;
                        calculatedRate = repoRate + stdMargin;
                        response.Message = $"{categoryName} Standard Rate applied (Repo {repoRate:F2}% + {stdMargin:F2}% = {calculatedRate:F2}%).";
                    }
                }
                else
                {
                    // Fallback to Standard Repo + 21%
                    calculatedRate = repoRate + 21.00m;
                    response.Message = $"Standard Rate applied (Repo {repoRate:F2}% + 21.00% = {calculatedRate:F2}%).";
                }

                await UpdateRateApplication(ApplicationID, calculatedRate.ToString(), categoryId);
                response.Data = calculatedRate;
                response.Success = true;
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred while calculating interest rate: {ex.Message}";
                return response;
            }
        }

        private async Task UpdateRateApplication(string applicationId, string Intrest, int? categoryId = null)
        {
            const string sql = @"UPDATE ApplicationData 
                SET IntrestRate = @Intrest, 
                    GoodsCategoryID = ISNULL(@GoodsCategoryID, GoodsCategoryID)
                WHERE ApplicationID = @ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ApplicationID", applicationId);
                        command.Parameters.AddWithValue("@Intrest", Intrest);
                        command.Parameters.AddWithValue("@GoodsCategoryID", (object)categoryId ?? DBNull.Value);

                        await connection.OpenAsync();
                        await command.ExecuteNonQueryAsync();
                    }
                }
            }
            catch (Exception)
            {
                // Silent catch
            }
        }

        public async Task<ServiceResponse<bool>> UpdateApplicationAgreeDetailsAsync(AdditionalInfoFormDto applicationDetails)
        {
            //clsDatabase _db = new clsDatabase();
            // Switched to [dbo].[ApplicationData] and included all new fields
            string sql = @"UPDATE [dbo].[ApplicationData] SET 
                                AgreedInstallment = @AgreedInstallment,
                                AgreedTerm = @AgreedTerm,
                                AgreedLoanAmount = @AgreedLoanAmount,
                                AgreedDateTime = GETDATE()
                                WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    // Primary Key
                    command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);

                    // Personal/General Fields (From ApplicationData table definition)

                    command.Parameters.AddWithValue("@AgreedInstallment", (object)applicationDetails.AgreedInstallment ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AgreedTerm", (object)applicationDetails.AgreedTerm ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AgreedLoanAmount", (object)applicationDetails.AgreedLoanAmount ?? DBNull.Value);



                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application details updated successfully." : "No records were updated.";

                        if (rowsAffected > 0)
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_OFFER_ACCEPTED",
                                "Loan Offer Accepted (Installment Agreed)",
                                "HeroHubRest",
                                applicationDetails.ApplicationID,
                                user: "Customer",
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { applicationDetails.AgreedLoanAmount, applicationDetails.AgreedInstallment, applicationDetails.AgreedTerm }));
                        }

                        ServiceResponse<bool> _updateFullyCaptured = await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());
                        //if (!_updateFullyCaptured.Success)
                        //{
                        //    return _updateFullyCaptured;
                        //}
                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }

        public async Task<ServiceResponse<bool>> UpdateApplicationFinalLoanDetailsAsync(AdditionalInfoFormDto applicationDetails)
        {
            //clsDatabase _db = new clsDatabase();
            // Switched to [dbo].[ApplicationData] and included all new fields
            string sql = @"UPDATE       ApplicationData
SET           ROFinalAmount = @AgreedLoanAmount, ROFinalInstallment = @AgreedInstallment, ROFinalTerms = @AgreedTerm,     FinalInstallment = @AgreedInstallment, FinalTerm = @AgreedTerm, FinalLoanAmount = @AgreedLoanAmount
WHERE        (ApplicationID = @ApplicationID)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    // Primary Key
                    command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);

                    // Personal/General Fields (From ApplicationData table definition)

                    command.Parameters.AddWithValue("@AgreedInstallment", (object)applicationDetails.FinalInstallment ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AgreedTerm", (object)applicationDetails.FinalTerm ?? DBNull.Value);
                    command.Parameters.AddWithValue("@AgreedLoanAmount", (object)applicationDetails.FinalLoanAmount ?? DBNull.Value);



                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application details updated successfully." : "No records were updated.";

                        if (rowsAffected > 0)
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_FINAL_OFFER_ACCEPTED",
                                "Final Loan Offer Accepted",
                                "HeroHubRest",
                                applicationDetails.ApplicationID,
                                user: "Customer",
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { applicationDetails.FinalLoanAmount, applicationDetails.FinalInstallment, applicationDetails.FinalTerm }));
                        }

                        ServiceResponse<bool> _updateFullyCaptured = await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());
                        //if (!_updateFullyCaptured.Success)
                        //{
                        //    return _updateFullyCaptured;
                        //}
                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }

        public async Task<ServiceResponse<bool>> UpdateApplicationCancelDetailsAsync(AdditionalInfoFormDto applicationDetails)
        {
            //clsDatabase _db = new clsDatabase();
            // Switched to [dbo].[ApplicationData] and included all new fields. ApprovedDatetime reused as terminal state datetime.
            string sql = @"UPDATE [dbo].[ApplicationData] SET 
                                Appr_Decl = 'C',
                                ApprovedDatetime = GETDATE()
                                WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    // Primary Key
                    command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);



                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application details updated successfully." : "No records were updated.";
                        ServiceResponse<bool> _updateFullyCaptured = await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());
                        //if (!_updateFullyCaptured.Success)
                        //{
                        //    return _updateFullyCaptured;
                        //}
                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }

        public async Task<ServiceResponse<bool>> DeleteApplicationFileAsync(long fileId, string UserID)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                // Use a transaction so if one delete fails, everything rolls back
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Step 1: Get the ApplicationID and DocumentType for this file
                        string getFileInfoSql = "SELECT ApplicationID, DocumentType FROM ApplicationFiles WHERE ID = @ID";

                        var fileInfo = await connection.QueryFirstOrDefaultAsync(getFileInfoSql, new { ID = fileId }, transaction: transaction);

                        if (fileInfo == null)
                        {
                            transaction.Rollback();
                            response.Success = false;
                            response.Message = "File not found.";
                            return response;
                        }

                        decimal applicationId = fileInfo.ApplicationID;
                        string documentType = fileInfo.DocumentType;

                        // Step 2: Soft Delete the File (Mark IsDeleted and isOCR as true)
                        // We mark isOCR = 1 so the background service doesn't try to re-scan it.
                        string updateFileSql = @"
                    UPDATE ApplicationFiles 
                    SET IsDeleted = 1, 
                        isOCR = 1, 
                        DateUploaded = GETDATE() -- Optional: Update timestamp 
                    WHERE ID = @ID";

                        await connection.ExecuteAsync(updateFileSql, new { ID = fileId }, transaction: transaction);

                        string updateAppSql = @"
                    UPDATE       ApplicationData
SET                DataCapturedDate = NULL
FROM            ApplicationData INNER JOIN
                         ApplicationFiles ON ApplicationData.ApplicationID = ApplicationFiles.ApplicationID
WHERE        (ApplicationFiles.ID = @ID)";

                        await connection.ExecuteAsync(updateAppSql, new { ID = fileId }, transaction: transaction);

                        // Step 3: Conditionally update AffordabilityReport to inactive if it's a bank statement
                        if (documentType == "Bank Statements")
                        {
                            // Mark Affordability Report as inactive (Active = 0)
                            string updateAffReportSql = "UPDATE AffordabilityReport SET Active = 0 WHERE ApplicationId = @ApplicationID AND Active = 1";
                            await connection.ExecuteAsync(updateAffReportSql, new { ApplicationID = applicationId }, transaction: transaction);
                        }


                        // Commit the transaction
                        transaction.Commit();

                        response.Success = true;
                        response.Data = true;
                        if (documentType == "Bank Statements")
                        {
                            response.Message = "File deleted and related transaction data cleared successfully.";
                        }
                        else
                        {
                            response.Message = "File deleted successfully.";
                        }
                        ApplicationNoteDto noteDto = new ApplicationNoteDto
                        {
                            ApplicationID = applicationId,
                            Message = $"{documentType} deleted by {UserID}. Please reload",
                            Sender = "System",
                            Timestamp = DateTime.Now
                        };
                        await PostApplicationNoteAsync(noteDto);
                        ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationId,
                            StepName = "File Deleted",
                            StartDate = DateTime.Now,
                            Status = "Inprogress",
                            Notes = $"{documentType} deleted by {UserID}. Please reload"
                        };

                        await CreateProgressLogEntryAsync(progressLogDto);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        response.Success = false;
                        response.Data = false;
                        response.Message = $"Error deleting file: {ex.Message}";
                    }
                }
            }
            return response;
        }

        public async Task<ServiceResponse<decimal>> GetExperianInstallments(string ApplicationID)
        {
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            var response = new ServiceResponse<decimal>();

            string ssql = @"WITH LatestCreditReport AS (
    SELECT TOP 1 CC_ENQUIRY_ID
    FROM CreditReport
    WHERE ApplicationID = @ApplicationID
    ORDER BY DateCreated DESC -- Change CreatedDate to CC_ENQUIRY_ID or DateCreated as needed
)
SELECT ISNULL(SUM(InstalmentAmount), 0) AS TotalInstallments
FROM (
    SELECT cpa.INSTALMENT_AMOUNT AS InstalmentAmount
    FROM LatestCreditReport lcr
    INNER JOIN CPA_Accounts cpa ON lcr.CC_ENQUIRY_ID = cpa.CC_ENQUIRY_ID
    WHERE cpa.STATUS_CODE_DESC LIKE '%Open%'

    UNION ALL

    SELECT nlr.INSTALMENT_AMOUNT AS InstalmentAmount
    FROM LatestCreditReport lcr
    INNER JOIN NLR_Accounts nlr ON lcr.CC_ENQUIRY_ID = nlr.CC_ENQUIRY_ID
    WHERE nlr.STATUS_CODE_DESC LIKE '%Open%'
) AS CombinedAccounts;

";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            response.Success = true;
            if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
            {
                response.Data = Convert.ToDecimal(dt.Rows[0][0]);
            }
            else
            {
                response.Data = 0m;
            }
            response.Message = "";
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateApplicationEmploymentAsync(AdditionalInfoFormDto applicationDetails)
        {
            //clsDatabase _db = new clsDatabase();
            // Switched to [dbo].[ApplicationData] and included all new fields
            string sql = @"UPDATE [dbo].[ApplicationData] SET 
                                EmploymentConfirmed = 1,
                                EmplymentconfirmedDateTime = GETDATE(),
                                EmplymentConfirmationUserID = @EmplymentConfirmationUserID
                                WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    // Primary Key
                    command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);

                    // Personal/General Fields (From ApplicationData table definition)

                    command.Parameters.AddWithValue("@EmplymentConfirmationUserID", (object)applicationDetails.EmploymentConfirmedUserID ?? DBNull.Value);



                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application details updated successfully." : "No records were updated.";
                        ServiceResponse<bool> _updateFullyCaptured = await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());
                        //if (!_updateFullyCaptured.Success)
                        //{
                        //    return _updateFullyCaptured;
                        //}
                        ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationDetails.ApplicationID,
                            StepName = "Emplyment Confirmed",
                            StartDate = DateTime.Now,
                            Status = "Inprogress",
                            Notes = $"Employment Confirmed "
                        };
                        await CreateProgressLogEntryAsync(progressLogDto);

                        if (rowsAffected > 0)
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_EMPLOYMENT_CONFIRMED",
                                "Employment Confirmed",
                                "HeroHubRest",
                                applicationDetails.ApplicationID,
                                user: Convert.ToString(applicationDetails.EmploymentConfirmedUserID));
                        }

                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }

        public async Task<ServiceResponse<bool>> UpdateApplicationClientAsync(AdditionalInfoFormDto applicationDetails)
        {
            //clsDatabase _db = new clsDatabase();
            // Switched to [dbo].[ApplicationData] and included all new fields
            string sql = @"UPDATE [dbo].[ApplicationData] SET 
                                ClientConfirmed = 1,
                                ClientconfirmedDateTime = GETDATE(),
                                ClientconfirmedUserID = @ClientConfirmationUserID
                                WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    // Primary Key
                    command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);

                    // Personal/General Fields (From ApplicationData table definition)

                    command.Parameters.AddWithValue("@ClientConfirmationUserID", (object)applicationDetails.ClientConfirmedUserID ?? DBNull.Value);



                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application details updated successfully." : "No records were updated.";
                        ServiceResponse<bool> _updateFullyCaptured = await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());
                        //if (!_updateFullyCaptured.Success)
                        //{
                        //    return _updateFullyCaptured;
                        ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationDetails.ApplicationID,
                            StepName = "Client Confirmed",
                            StartDate = DateTime.Now,
                            Status = "Inprogress",
                            Notes = $"Client Confirmed "
                        }
                       ;
                        await CreateProgressLogEntryAsync(progressLogDto);

                        if (rowsAffected > 0)
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_CLIENT_CONFIRMED",
                                "Client Confirmed",
                                "HeroHubRest",
                                applicationDetails.ApplicationID,
                                user: Convert.ToString(applicationDetails.ClientConfirmedUserID));
                        }

                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }

        public async Task<ServiceResponse<bool>> UpdateReinstateApplicationAsync(AdditionalInfoFormDto applicationDetails)
        {
            //clsDatabase _db = new clsDatabase();
            // Switched to [dbo].[ApplicationData] and included all new fields. ApprovedDatetime reset to NULL on reinstatement.
            string sql = @"UPDATE       ApplicationData
SET                AdditionalIncome = @AdditionalIncome, Appr_Decl = NULL, Reason = @Reason, MonthEnd = NULL, ApprovedDatetime = NULL
WHERE        (ApplicationID = @ApplicationID)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    // Primary Key
                    command.Parameters.AddWithValue("@ApplicationID", applicationDetails.ApplicationID);
                    command.Parameters.AddWithValue("@AdditionalIncome", applicationDetails.AdditionalIncome);
                    command.Parameters.AddWithValue("@Reason", applicationDetails.Reason);

                    // Personal/General Fields (From ApplicationData table definition)




                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = rowsAffected > 0;
                        serviceResponse.Success = rowsAffected > 0;
                        serviceResponse.Message = rowsAffected > 0 ? "Application details updated successfully." : "No records were updated.";
                        ServiceResponse<bool> _updateFullyCaptured = await UpdateFullyCaptured(applicationDetails.ApplicationID.ToString());
                        //if (!_updateFullyCaptured.Success)
                        //{
                        //    return _updateFullyCaptured;
                        ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationDetails.ApplicationID,
                            StepName = "Application Reinstated",
                            StartDate = DateTime.Now,
                            Status = "Inprogress",
                            Notes = $"Reinstated. Reason: {applicationDetails.Reason}",
                            UserID = applicationDetails.LastUserID
                        };
                        await CreateProgressLogEntryAsync(progressLogDto);

                        if (rowsAffected > 0)
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_REINSTATED",
                                "Application Reinstated",
                                "HeroHubRest",
                                applicationDetails.ApplicationID,
                                user: Convert.ToString(applicationDetails.LastUserID),
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { applicationDetails.Reason }));
                        }

                        return serviceResponse;
                    }
                    catch (Exception ex)
                    {
                        ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                        serviceResponse.Data = false;
                        serviceResponse.Success = false;
                        serviceResponse.Message = ex.Message;
                        return serviceResponse;
                    }


                }
            }
        }

        public async Task<IEnumerable<AffordabilityReportDto>> GetVettingReport(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            var sql = @"SELECT        AffordabilityReport.*
FROM            AffordabilityReport
WHERE        (ApplicationId = @ApplicationID) AND (Active = 1)
            ";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var parameters = new { ApplicationID = ApplicationID };
                var result = await connection.QueryAsync<AffordabilityReportDto>(sql, parameters);
                return result;
            }
        }

        public async Task<ServiceResponse<bool>> PostSignature(Signature _Sig)
        {
            //clsDatabase _db = new clsDatabase();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (_Sig.SignatureType == "Customer")
            {
                ssql =
    @"UPDATE       ApplicationData
SET                CustomerSig = @Sig, CustomerSigDate = GETDATE()
WHERE        (ApplicationID = @ApplicationID)";
            }
            if (_Sig.SignatureType == "Spouse")
            {
                ssql =
    @"UPDATE       ApplicationData
SET                SpouseSig = @Sig, SpouseSigDate = GETDATE()
WHERE        (ApplicationID = @ApplicationID)";
            }
            if (_Sig.SignatureType == "Consultant")
            {
                ssql =
    @"UPDATE       ApplicationData
SET                ConsSig = @Sig, ConsSigDate = GETDATE()
WHERE        (ApplicationID = @ApplicationID)";
            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = _Sig.ApplicationID;
                cmd.Parameters.Add("@Sig", SqlDbType.NVarChar).Value = _Sig.SignatureBase64;




                try
                {
                    await cmd.ExecuteNonQueryAsync();

                    if (_Sig.SignatureType == "Customer")
                    {
                        await CheckAndSetDataCapturedAsync(_Sig.ApplicationID);
                    }

                    try
                    {
                        long sigAppId;
                        long.TryParse(_Sig.ApplicationID, out sigAppId);
                        SharedModels.Classes.SystemEventLogger.Log(
                            "APP_SIGNED",
                            "Signature Captured: " + _Sig.SignatureType,
                            "HeroHubRest",
                            sigAppId > 0 ? sigAppId : (long?)null,
                            user: _Sig.SignatureType,
                            details: "{\"signatureType\":\"" + _Sig.SignatureType + "\"}");
                    }
                    catch { /* audit must never affect signature capture */ }

                    ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                    serviceResponse.Data = true;
                    serviceResponse.Success = true;
                    serviceResponse.Message = "Signature saved successfully.";

                    return serviceResponse;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                    serviceResponse.Data = true;
                    serviceResponse.Success = true;
                    serviceResponse.Message = ex.Message;
                    return serviceResponse;
                }

            }

        }


        public async Task<ServiceResponse<bool>> PostResetSignature(Signature _Sig)
        {
            //clsDatabase _db = new clsDatabase();


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (_Sig.SignatureType == "Customer")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                CustomerSig = NULL, CustomerSigDate = NULL
WHERE        (ApplicationID = @ApplicationID)";
            }
            if (_Sig.SignatureType == "Spouse")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                SpouseSig = NULL, SpouseSigDate = NULL
WHERE        (ApplicationID = @ApplicationID)";
            }
            if (_Sig.SignatureType == "Consultant")
            {
                ssql =
    @"UPDATE       ApplicationDetails
SET                ConsSig = NULL, ConsSigDate = NULL
WHERE        (ApplicationID = @ApplicationID)";
            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = _Sig.ApplicationID;




                try
                {
                    cmd.ExecuteNonQuery();
                    ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                    serviceResponse.Data = true;
                    serviceResponse.Success = true;
                    serviceResponse.Message = "Signature saved successfully.";

                    return serviceResponse;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    ServiceResponse<bool> serviceResponse = new ServiceResponse<bool>();
                    serviceResponse.Data = true;
                    serviceResponse.Success = true;
                    serviceResponse.Message = ex.Message;
                    return serviceResponse;
                }

            }

        }

        public async Task<IEnumerable<ApplicationGridDto>> GetInProgressApplicationsAsync(string userId)
        {
            //clsDatabase _db = new clsDatabase();

            // 1. SELECT RAW DATA
            string sql = @"-- 1. Pre-calculate the link code for PWords to ensure fast JOINs
WITH NormalizedPWords AS (
    SELECT 
        ID, 
        PName, 
        CellNo,
        Contact,
        Role,
        ConsultentID, 
        DealerID,      
        RepID,         
        ISNULL(IsSubRep, 0) AS IsSubRep,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode
    FROM dbo.PWords
),

-- 2. Recursive check for security (Find all children of the logged-in user)
RecursiveUserHierarchy AS (
    SELECT ID AS UserID, Role, 1 AS Level
    FROM NormalizedPWords
    WHERE ID = @UserID

    UNION ALL

    SELECT uh.ChildID, child.Role, ruh.Level + 1
    FROM dbo.UserHierarchy uh
    INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
    INNER JOIN NormalizedPWords child ON uh.ChildID = child.ID
),

-- 3. Build the upward path (To find Managers/Reps for every user)
UserHierarchyPaths AS (
    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, ISNULL(IsSubRep, 0) AS IsSubRep, 0 AS Level
    FROM NormalizedPWords
    
    UNION ALL
    
    SELECT uhp.StartUserID, parent.ID, parent.Role, ISNULL(parent.IsSubRep, 0), uhp.Level + 1
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),

-- 4. Flatten the hierarchy map
HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS FoundRepID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS FoundDealerID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
),

-- 5. Sub-aggregates for performance
UnreadNotificationCounts AS (
    SELECT n.ApplicationId, COUNT(n.NotificationId) AS UnreadCount
    FROM Notifications n
    WHERE n.IsRead = 0 AND [Platform] = 'Wizard'
    GROUP BY n.ApplicationId
),

-- NEW CTE: Get only the most recent mandate per application
LatestMandate AS (
    SELECT 
        ApplicationID, 
        AuthenticationStatus, 
        DateCreated,
        ROW_NUMBER() OVER (PARTITION BY ApplicationID ORDER BY CASE WHEN AuthenticationStatus IN ('Authenticated', 'AUTHENTICATED') THEN 1 ELSE 2 END, DateCreated DESC) as rn
    FROM Amplifin_Mandates
    where AuthenticationStatus like 'Authenticated'
)

-- MAIN SELECT
SELECT 
    ad.ApplicationID,
    ad.AuthNo as Authno,
    ad.Dealer_code AS ConsultantID,

    -- Creator Info
    ad.Dealer_code AS CreatorCode,
    startingUser.PName AS CreatorName,
    startingUser.CellNo AS CreatorPhone,
    startingUser.Contact AS CreatorContact,

    -- Hierarchical Manager Info
    hm.FoundRepID AS SalesRepID, 
    repInfo.PName AS RepName,
    repInfo.CellNo AS RepPhone,
    repInfo.RepID,

    hm.FoundDealerID AS DealerID,
    dealerInfo.PName AS DealerName,
    dealerInfo.CellNo AS DealerPhone,
    dealerInfo.DealerID,

    -- Application Details
    ad.Firstname1 + ' ' + ad.Surname AS ClientName,
    ad.DateApplyed,
    ad.DealTotalValue,
    ad.Appr_Decl,
    ad.AgreedInstallment,
    ad.FinalInstallment,
    CASE WHEN ad.CustomerSig IS NULL OR ad.CustomerSigDate IS NULL THEN 'False' ELSE 'True' END AS CustomerSig,
    
    ISNULL(unc.UnreadCount, 0) AS UnreadNotificationCount,
    CAST(ISNULL(fe.Error, 0) AS BIT) AS UploadedDocsError,
    fe.ErrorMessage AS UploadedDocsErrorNote,
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,

    CASE WHEN ad.DataCapturedDate IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ar.Status AS AffordabilityStatus,
    ad.EmploymentConfirmed, 
    ad.ClientConfirmed, 
    -- Logic for newest mandate status
    af.AuthenticationStatus, 
    ad.Permanent_contract,
    ad.Id_number,
    ad.DataCapturedDate,
    ad.AgreedDateTime,
    ad.EmplymentconfirmedDateTime,
    ad.ClientconfirmedDateTime,
    ad.ApprovedDatetime,
    ar.VettingDateTime AS AffordabilityReportDate,
    af.DateCreated AS DebiCheckDate,
    ad.Reason,
    ad.DeclineBy,
    ad.EmploymentNotes,
    ad.AuthForm,
    ad.AgreedLoanAmount,
    COALESCE(ad.FinalLoanAmount, ar.VettedAmount, ad.ROFinalAmount, ad.CCFinalAmount) AS FinalLoanAmount,
    ad.ApplicationSource,
    CASE WHEN 
         (ad.Permanent_contract = 'SASSA' OR (ad.EmployerName IS NOT NULL AND ad.Phone_work_number IS NOT NULL AND ad.EmployerOcupation IS NOT NULL))
     AND ad.RelitiveName1 IS NOT NULL
     AND ad.RelitiveName2 IS NOT NULL
     AND ad.NumberofDependents IS NOT NULL
    THEN 1 ELSE 0 END AS FieldsCaptured,
    ISNULL(docs.BankStatementsCount, 0) AS BankStatementsCount,
    ISNULL(docs.IDDocumentCount, 0) AS IDDocumentCount,
    ISNULL(docs.PayslipCount, 0) AS PayslipCount,
    ISNULL(docs.BusinessBankStatementsCount, 0) AS BusinessBankStatementsCount,
    ISNULL(docs.CompanyRegCount, 0) AS CompanyRegCount,
    ISNULL(docs.LetterOfDrawingsCount, 0) AS LetterOfDrawingsCount,
    ISNULL(docs.SASSALetterCount, 0) AS SASSALetterCount,
    ISNULL(docs.OtherDocsCount, 0) AS OtherDocsCount

FROM [dbo].[ApplicationData] ad
LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
LEFT JOIN NormalizedPWords repInfo ON hm.FoundRepID = repInfo.ID
LEFT JOIN NormalizedPWords dealerInfo ON hm.FoundDealerID = dealerInfo.ID
LEFT JOIN UnreadNotificationCounts unc ON ad.ApplicationID = unc.ApplicationId
LEFT JOIN [dbo].[ApplicationUpdates] au ON ad.ApplicationID = au.ApplicationID
LEFT JOIN [dbo].[AffordabilityReport] ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1

-- Updated JOIN: Only join to the most recent record
LEFT JOIN LatestMandate af ON ad.ApplicationID = af.ApplicationID AND af.rn = 1

OUTER APPLY (
    SELECT 
        COUNT(DISTINCT CASE WHEN DocumentType = 'Bank Statements' THEN DocumentType END) AS BankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'ID Document' THEN DocumentType END) AS IDDocumentCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Pay Slips / Letter from employer' THEN DocumentType END) AS PayslipCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Business Bank Statements' THEN DocumentType END) AS BusinessBankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Company Registration Document' THEN DocumentType END) AS CompanyRegCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Letter of Drawings from Accounting Officer' THEN DocumentType END) AS LetterOfDrawingsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'SASSA Letter' THEN DocumentType END) AS SASSALetterCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Other' THEN DocumentType END) AS OtherDocsCount
    FROM ApplicationFiles fileTable
    WHERE fileTable.ApplicationID = ad.ApplicationID AND fileTable.IsDeleted = 0 AND (fileTable.Error = 'False' or fileTable.Error is null)
) docs

OUTER APPLY (
    SELECT TOP 1 Error, ErrorMessage 
    FROM ApplicationFiles 
    WHERE ApplicationID = ad.ApplicationID AND IsDeleted = 0 AND Error = 1 
    ORDER BY ID DESC
) fe
CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer

WHERE 
    ad.Firstname1 <> 'Test' 
    AND ad.MonthEnd IS NULL
    AND (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0)
    AND (
        viewer.Role IN ('Admin', 'Support')
        OR EXISTS (
            -- We ONLY care if the current 'Owner' of the deal is in your team
            SELECT 1 FROM RecursiveUserHierarchy ruh 
            WHERE ruh.UserID = startingUser.ID
        )
    )

ORDER BY ad.DateApplyed DESC;";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var parameters = new { UserID = userId };

                var applications = await connection.QueryAsync<ApplicationGridDto>(sql, parameters);

                // 2. LOOP AND CALCULATE LOGIC
                foreach (var app in applications)
                {
                    CalculateWorkflow(app);
                }

                return applications;
            }
        }

        public async Task<IEnumerable<ApplicationGridDto>> GetInProgressApplicationsPreviousMonthAsync(string userId, string? monthEnd = null)
        {
            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                // 1. GET THE LATEST MONTH-END STRING FROM THE DATA
                // (Because it is yyyy-MM format, a simple MAX() will accurately give you the latest year and month)
                string selectedMonth = monthEnd;
                if (string.IsNullOrEmpty(selectedMonth))
                {
                    selectedMonth = await connection.QueryFirstOrDefaultAsync<string>(
                        "SELECT MAX(MonthEnd) FROM [dbo].[ApplicationData] WHERE MonthEnd IS NOT NULL"
                    );
                }

                if (string.IsNullOrEmpty(selectedMonth))
                {
                    throw new Exception("No MonthEnd data found in ApplicationData table.");
                }

                // 2. PARSE AND BACK UP EXACTLY ONE MONTH
                //DateTime latestDate = DateTime.ParseExact(latestDbMonth, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
                string previousFinMonth = selectedMonth;

                // 3. SELECT RAW DATA (Fully Expanded with nothing missing)
                string sql = @"-- 1. Pre-calculate the link code for PWords to ensure fast JOINs
WITH NormalizedPWords AS (    
    SELECT         
        ID,         
        PName,         
        CellNo,        
        Contact,        
        Role,        
        ConsultentID, -- Kept for specific output if needed        
        DealerID,      -- Kept for specific output if needed        
        RepID,         -- Kept for specific output if needed        
        ISNULL(IsSubRep, 0) AS IsSubRep,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode    
    FROM dbo.PWords
),
-- 2. Recursive check for security (Find all children of the logged-in user)
RecursiveUserHierarchy AS (    
    SELECT ID AS UserID, Role, 1 AS Level    
    FROM NormalizedPWords    
    WHERE ID = @UserID    
    UNION ALL    
    SELECT uh.ChildID, child.Role, ruh.Level + 1    
    FROM dbo.UserHierarchy uh    
    INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID    
    INNER JOIN NormalizedPWords child ON uh.ChildID = child.ID
),
-- 3. Build the upward path (To find Managers/Reps for every user)
UserHierarchyPaths AS (    
    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, ISNULL(IsSubRep, 0) AS IsSubRep, 0 AS Level    
    FROM NormalizedPWords        
    UNION ALL        
    SELECT uhp.StartUserID, parent.ID, parent.Role, ISNULL(parent.IsSubRep, 0), uhp.Level + 1    
    FROM UserHierarchyPaths uhp    
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID    
    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID    
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),
-- 4. Flatten the hierarchy map
HierarchyMap AS (    
    SELECT         
        StartUserID,        
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS FoundRepID,        
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS FoundDealerID    
    FROM UserHierarchyPaths    
    GROUP BY StartUserID
),
-- 5. Sub-aggregates for performance
UnreadNotificationCounts AS (    
    SELECT n.ApplicationId, COUNT(n.NotificationId) AS UnreadCount    
    FROM Notifications n    
    WHERE n.IsRead = 0 AND [Platform] = 'Wizard'    
    GROUP BY n.ApplicationId
),
LatestMandate AS (    
    SELECT         
        ApplicationID,         
        AuthenticationStatus,         
        DateCreated,        
        ROW_NUMBER() OVER (PARTITION BY ApplicationID ORDER BY CASE WHEN AuthenticationStatus IN ('Authenticated', 'AUTHENTICATED') THEN 1 ELSE 2 END, DateCreated DESC) as rn    
    FROM Amplifin_Mandates
)
-- MAIN SELECT
SELECT     
    ad.ApplicationID,    
    ad.AuthNo as Authno,    
    ad.Dealer_code AS ConsultantID,    
    -- Creator Info (The ""startingUser"" is now matched efficiently)    
    ad.Dealer_code AS CreatorCode,    
    startingUser.PName AS CreatorName,    
    startingUser.CellNo AS CreatorPhone,    
    startingUser.Contact AS CreatorContact,    
    -- Hierarchical Manager Info    
    hm.FoundRepID AS SalesRepID,     
    repInfo.PName AS RepName,    
    repInfo.CellNo AS RepPhone,    
    repInfo.RepID,    
    hm.FoundDealerID AS DealerID,    
    dealerInfo.PName AS DealerName,    
    dealerInfo.CellNo AS DealerPhone,    
    dealerInfo.DealerID,    
    -- Application Details    
    ad.Firstname1 + ' ' + ad.Surname AS ClientName,    
    ad.DateApplyed,    
    ad.DealTotalValue,    
    ad.Appr_Decl,    
    ad.AgreedInstallment,    
    ad.FinalInstallment,    
    CASE WHEN ad.CustomerSig IS NULL OR ad.CustomerSigDate IS NULL THEN 'False' ELSE 'True' END AS CustomerSig,        
    ISNULL(unc.UnreadCount, 0) AS UnreadNotificationCount,    
    CAST(ISNULL(fe.Error, 0) AS BIT) AS UploadedDocsError,    
    fe.ErrorMessage AS UploadedDocsErrorNote,    
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,    
    CASE WHEN ad.DataCapturedDate IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,    
    ar.Status AS AffordabilityStatus,    
    ad.EmploymentConfirmed,     
    ad.ClientConfirmed,     
    af.AuthenticationStatus,     
    ad.Permanent_contract,    
    ad.Id_number,    
    ad.DataCapturedDate,    
    ad.AgreedDateTime,    
    ad.EmplymentconfirmedDateTime,    
    ad.ClientconfirmedDateTime,    
    ad.ApprovedDatetime,    
    ar.VettingDateTime AS AffordabilityReportDate,    
    af.DateCreated AS DebiCheckDate,    
    ad.Reason,    
    ad.DeclineBy,    
    ad.EmploymentNotes,    
    ad.AuthForm,    
    ad.AgreedLoanAmount,    
    ad.FinalLoanAmount,
    ad.ApplicationSource,
    CASE WHEN 
         (ad.Permanent_contract = 'SASSA' OR (ad.EmployerName IS NOT NULL AND ad.Phone_work_number IS NOT NULL AND ad.EmployerOcupation IS NOT NULL))
     AND ad.RelitiveName1 IS NOT NULL
     AND ad.RelitiveName2 IS NOT NULL
     AND ad.NumberofDependents IS NOT NULL
    THEN 1 ELSE 0 END AS FieldsCaptured,
    ISNULL(docs.BankStatementsCount, 0) AS BankStatementsCount,
    ISNULL(docs.IDDocumentCount, 0) AS IDDocumentCount,
    ISNULL(docs.PayslipCount, 0) AS PayslipCount,
    ISNULL(docs.BusinessBankStatementsCount, 0) AS BusinessBankStatementsCount,
    ISNULL(docs.CompanyRegCount, 0) AS CompanyRegCount,
    ISNULL(docs.LetterOfDrawingsCount, 0) AS LetterOfDrawingsCount,
    ISNULL(docs.SASSALetterCount, 0) AS SASSALetterCount,
    ISNULL(docs.OtherDocsCount, 0) AS OtherDocsCount
FROM [dbo].[ApplicationData] ad
-- Standard link to the ""Owner"" of the code
LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
-- Joins for Rep/Dealer Names
LEFT JOIN NormalizedPWords repInfo ON hm.FoundRepID = repInfo.ID
LEFT JOIN NormalizedPWords dealerInfo ON hm.FoundDealerID = dealerInfo.ID
-- Secondary Data Joins
LEFT JOIN UnreadNotificationCounts unc ON ad.ApplicationID = unc.ApplicationId
LEFT JOIN [dbo].[ApplicationUpdates] au ON ad.ApplicationID = au.ApplicationID
LEFT JOIN [dbo].[AffordabilityReport] ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
-- Updated JOIN: Only join to the most relevant mandate record
LEFT JOIN LatestMandate af ON ad.ApplicationID = af.ApplicationID AND af.rn = 1
-- Admin check
LEFT JOIN dbo.PWords viewer ON viewer.ID = @UserID
OUTER APPLY (
    SELECT 
        COUNT(DISTINCT CASE WHEN DocumentType = 'Bank Statements' THEN DocumentType END) AS BankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'ID Document' THEN DocumentType END) AS IDDocumentCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Pay Slips / Letter from employer' THEN DocumentType END) AS PayslipCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Business Bank Statements' THEN DocumentType END) AS BusinessBankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Company Registration Document' THEN DocumentType END) AS CompanyRegCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Letter of Drawings from Accounting Officer' THEN DocumentType END) AS LetterOfDrawingsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'SASSA Letter' THEN DocumentType END) AS SASSALetterCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Other' THEN DocumentType END) AS OtherDocsCount
    FROM ApplicationFiles fileTable
    WHERE fileTable.ApplicationID = ad.ApplicationID AND fileTable.IsDeleted = 0 AND (fileTable.Error = 'False' or fileTable.Error is null)
) docs
OUTER APPLY (    
    SELECT TOP 1 Error, ErrorMessage     
    FROM ApplicationFiles     
    WHERE ApplicationID = ad.ApplicationID AND IsDeleted = 0 AND Error = 1     
    ORDER BY ID DESC
) fe
WHERE     
    ad.Firstname1 <> 'Test'     
    AND (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0)
    AND (        
        viewer.Role IN ('Admin', 'Support')        
        OR startingUser.ID IN (SELECT UserID FROM RecursiveUserHierarchy)     
    )    
    AND ad.MonthEnd = @PrevMonth
ORDER BY ad.DateApplyed DESC;";

                var parameters = new
                {
                    UserID = userId,
                    PrevMonth = previousFinMonth
                };

                var applications = await connection.QueryAsync<ApplicationGridDto>(sql, parameters);

                // 4. LOOP AND CALCULATE LOGIC
                foreach (var app in applications)
                {
                    CalculateWorkflow(app);
                }

                return applications;
            }
        }

        public async Task<List<string>> GetPreviousMonthEndsAsync()
        {
            var sql = @"
                SELECT TOP 6 MonthEnd
                FROM ApplicationData
                GROUP BY MonthEnd
                HAVING (MonthEnd IS NOT NULL)
                ORDER BY MonthEnd DESC";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var result = await connection.QueryAsync<string>(sql);
                return result.ToList();
            }
        }

        // Helper method for Logic
        private void CalculateWorkflow(ApplicationGridDto app)
        {
            app.MissingStatusString = "";

            // 1. RAW STATUS
            if (app.Appr_Decl == "A") app.Status = "Approved";
            else if (app.Appr_Decl == "D") app.Status = "Declined";
            else if (app.Appr_Decl == "C") app.Status = "Cancelled";
            else if (app.UploadedDocsError) app.Status = "Pending Documents";
            else if (app.AdditionalInfoError) app.Status = "Awaiting Update";
            else app.Status = "Inprogress";

            // 2. BADGE COLORS
            app.StatusBadgeClass = app.Status switch
            {
                "Approved" => "status-badge status-badge-approved",
                "Declined" => "status-badge status-badge-declined",
                "Cancelled" => "status-badge status-badge-cancelled",
                "Pending Documents" => "status-badge status-badge-pending-documents",
                _ => "status-badge status-badge-under-review"
            };

            if (app.Status == "Cancelled")
            {
                app.CurrentStep = "Cancelled";
                app.RequiredAction = "Application is Cancelled.";
                app.StepColorClass = "bg-gray-400";
                return;
            }

            if (app.Status == "Declined")
            {
                app.CurrentStep = string.IsNullOrEmpty(app.DeclineBy) ? "Declined" : $"Declined - {app.DeclineBy}";
                app.RequiredAction = "Application is Declined.";
                app.StepColorClass = "bg-gray-400";
                return;
            }

            // --- STEP 2: PRE-OFFER ---
            if (!app.AgreedDateTime.HasValue)
            {
                app.CurrentStep = "Step 1: Accept Pre-Offer";
                app.RequiredAction = "Please review the preliminary installment offer.";
                app.StepColorClass = "step-dot-active";
                return;
            }

            // --- STEP 3 & 4 CATCH-ALL ---
            if (!app.DataCapturedDate.HasValue)
            {
                app.CurrentStep = "Step 3: Capture Full Details & Documents";
                app.StepColorClass = (app.UploadedDocsError || app.AdditionalInfoError) ? "step-dot-error" : "step-dot-active";

                if (app.UploadedDocsError) app.RequiredAction = "Error in documents. Please upload correct files.";
                else if (app.AdditionalInfoError) app.RequiredAction = "Error in client details. Please review.";
                else app.RequiredAction = "Upload all required documents, capture client details and obtain client signature.";

                var missingItems = new List<string>();

                // 1. Signature check
                if (!app.CustomerSig)
                {
                    missingItems.Add("Signature");
                }

                // 2. Fields check (Additional info)
                if (app.FieldsCaptured == 0)
                {
                    missingItems.Add("Additional info");
                }

                // 3. Document check
                var missingDocs = new List<string>();
                var requiredDocs = new List<(string Name, int Count)>();

                string contract = app.Permanent_contract ?? "";
                if (contract.Equals("Contract", StringComparison.OrdinalIgnoreCase) || 
                    contract.Equals("Permanent", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                    requiredDocs.Add(("Payslip", app.PayslipCount));
                }
                else if (contract.Equals("Self-employed", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                    requiredDocs.Add(("Business bank statement", app.BusinessBankStatementsCount));
                    requiredDocs.Add(("Company registration document", app.CompanyRegCount));
                    requiredDocs.Add(("Letter of drawings", app.LetterOfDrawingsCount));
                }
                else if (contract.Equals("SASSA", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));

                    // Age calculation for SASSA letter
                    bool requiresLetter = false;
                    string idNum = app.Id_number ?? "";
                    if (!string.IsNullOrEmpty(idNum) && idNum.Length >= 2)
                    {
                        if (int.TryParse(idNum.Substring(0, 2), out int yy))
                        {
                            int birthYear = yy > (DateTime.Now.Year % 100) ? 1900 + yy : 2000 + yy;
                            if (DateTime.Now.Year - birthYear < 60)
                            {
                                requiresLetter = true;
                            }
                        }
                    }

                    if (requiresLetter)
                    {
                        requiredDocs.Add(("SASSA letter", app.SASSALetterCount));
                    }
                }
                else
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                }

                int missingRequiredCount = 0;
                foreach (var doc in requiredDocs)
                {
                    if (doc.Count == 0)
                    {
                        missingRequiredCount++;
                        missingDocs.Add(doc.Name);
                    }
                }

                if (missingRequiredCount > 0)
                {
                    if (missingRequiredCount == requiredDocs.Count)
                    {
                        missingItems.Add("All docs");
                    }
                    else
                    {
                        missingItems.AddRange(missingDocs);
                    }
                }

                if (missingItems.Any())
                {
                    app.MissingStatusString = "MISSING: " + string.Join(", ", missingItems);
                }
                else
                {
                    app.MissingStatusString = "";
                }

                return;
            }

            // --- NEW STEP 5: AFFORDABILITY CHECK (SWAPPED) ---
            // Moved from original Step 5 position
            bool isAffordabilityComplete = !string.IsNullOrEmpty(app.AffordabilityStatus) &&
                                          app.AffordabilityStatus.Equals("Completed", StringComparison.OrdinalIgnoreCase);
            if (!isAffordabilityComplete)
            {
                app.CurrentStep = "Step 4: Affordability Check";
                app.RequiredAction = "System is calculating affordability.";
                app.StepColorClass = "step-dot-active";
                return;
            }


            // --- STEP 6: FINAL OFFER ---
            bool isStep6Complete = app.FinalInstallment != null && app.FinalInstallment > 0;
            if (!isStep6Complete)
            {
                app.CurrentStep = "Step 5: Final Offer";
                app.RequiredAction = "Please review and accept the final offer.";
                app.StepColorClass = "step-dot-active";
                return;
            }

            // --- STEP 7: OFFICE PROCESSING BREAKDOWN ---
            app.StepColorClass = "step-dot-success";

            // Sub-logic for Step 7 based on backend confirmation flags
            if (!app.EmplymentconfirmedDateTime.HasValue)
            {
                app.CurrentStep = "Step 6: OFFICE PROCESSING - Employment confirmation";
                app.RequiredAction = "Awaiting office to verify employment details.";
            }
            else if (!app.ClientconfirmedDateTime.HasValue)
            {
                app.CurrentStep = "Step 7: OFFICE PROCESSING - Customer confirmation";
                app.RequiredAction = "Awaiting final telephonic confirmation with client.";
            }
            else if (app.AuthenticationStatus != "Authenticated") // Checking for DebiCheck
            {
                app.CurrentStep = "Step 8: OFFICE PROCESSING - Debicheck";
                app.RequiredAction = "Awaiting DebiCheck authentication from the bank.";
            }
            else if (!app.ApprovedDatetime.HasValue)
            {
                app.CurrentStep = "Step 9: OFFICE PROCESSING - Approval Pending";
                app.RequiredAction = "All verifications complete. Waiting for final approval.";
            }
            else
            {
                app.CurrentStep = "Completed";
                app.RequiredAction = "Application Fully Approved.";
                app.StepColorClass = "step-dot-success";
            }

            // DURATION CALCULATIONS
            // 1. Creation to Offer (Safe because of the .HasValue check)
            if (app.DateApplyed.HasValue)
                app.CreationToOfferDuration = FormatDuration(DateTime.Now - app.DateApplyed.Value);

            // 2. Tracking Active Step Durations (Added extra null checks for 'start' dates)
            if (app.Status == "Inprogress")
            {
                if (!app.AgreedDateTime.HasValue && app.DateApplyed.HasValue)
                {
                    app.OfferToDataCapturedDuration = FormatDuration(DateTime.Now - app.DateApplyed.Value);
                }
                else if (!app.DataCapturedDate.HasValue && app.AgreedDateTime.HasValue)
                {
                    app.OfferToDataCapturedDuration = FormatDuration(DateTime.Now - app.AgreedDateTime.Value);
                }
                else if (app.AffordabilityStatus != "Completed" && app.DataCapturedDate.HasValue)
                {
                    app.DataCapturedToAffordabilityDuration = FormatDuration(DateTime.Now - app.DataCapturedDate.Value);
                }
                // FIX: Added .HasValue check for the STARTing point of the duration
                else if (!app.EmplymentconfirmedDateTime.HasValue && app.AffordabilityReportDate.HasValue)
                {
                    app.AffordabilityToEmploymentDuration = FormatDuration(DateTime.Now - app.AffordabilityReportDate.Value);
                }
                // FIX: Added .HasValue check for the STARTing point of the duration
                else if (!app.ClientconfirmedDateTime.HasValue && app.EmplymentconfirmedDateTime.HasValue)
                {
                    app.EmploymentToClientDuration = FormatDuration(DateTime.Now - app.EmplymentconfirmedDateTime.Value);
                }
                // FIX: Added .HasValue check for the STARTing point of the duration
                else if (app.AuthenticationStatus == null && app.ClientconfirmedDateTime.HasValue)
                {
                    app.ClientToDebicheckDuration = FormatDuration(DateTime.Now - app.ClientconfirmedDateTime.Value);
                }
                // FIX: Added .HasValue check for the STARTing point of the duration
                else if (!app.ApprovedDatetime.HasValue && app.DebiCheckDate.HasValue)
                {
                    app.DebicheckToApprovalDuration = FormatDuration(DateTime.Now - app.DebiCheckDate.Value);
                }
            }

            // Compute MissingStatusString for Step 3
            if (app.CurrentStep == "Step 3: Capture Full Details & Documents" || app.CurrentStep == "Step 3: Complete Application Info")
            {
                var missingItems = new List<string>();

                // 1. Signature check
                if (!app.CustomerSig)
                {
                    missingItems.Add("Signature");
                }

                // 2. Fields check (Additional info)
                if (app.FieldsCaptured == 0)
                {
                    missingItems.Add("Additional info");
                }

                // 3. Document check
                var missingDocs = new List<string>();
                var requiredDocs = new List<(string Name, int Count)>();

                string contract = app.Permanent_contract ?? "";
                if (contract.Equals("Contract", StringComparison.OrdinalIgnoreCase) || 
                    contract.Equals("Permanent", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                    requiredDocs.Add(("Payslip", app.PayslipCount));
                }
                else if (contract.Equals("Self-employed", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                    requiredDocs.Add(("Business bank statement", app.BusinessBankStatementsCount));
                    requiredDocs.Add(("Company registration document", app.CompanyRegCount));
                    requiredDocs.Add(("Letter of drawings", app.LetterOfDrawingsCount));
                }
                else if (contract.Equals("SASSA", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));

                    // Age calculation for SASSA letter
                    bool requiresLetter = false;
                    string idNum = app.Id_number ?? "";
                    if (!string.IsNullOrEmpty(idNum) && idNum.Length >= 2)
                    {
                        if (int.TryParse(idNum.Substring(0, 2), out int yy))
                        {
                            int birthYear = yy > (DateTime.Now.Year % 100) ? 1900 + yy : 2000 + yy;
                            if (DateTime.Now.Year - birthYear < 60)
                            {
                                requiresLetter = true;
                            }
                        }
                    }

                    if (requiresLetter)
                    {
                        requiredDocs.Add(("SASSA letter", app.SASSALetterCount));
                    }
                }
                else
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                }

                int missingRequiredCount = 0;
                foreach (var doc in requiredDocs)
                {
                    if (doc.Count == 0)
                    {
                        missingRequiredCount++;
                        missingDocs.Add(doc.Name);
                    }
                }

                if (missingRequiredCount > 0)
                {
                    if (missingRequiredCount == requiredDocs.Count)
                    {
                        missingItems.Add("All docs");
                    }
                    else
                    {
                        missingItems.AddRange(missingDocs);
                    }
                }

                if (missingItems.Any())
                {
                    app.MissingStatusString = "MISSING: " + string.Join(", ", missingItems);
                }
                else
                {
                    app.MissingStatusString = "";
                }
            }
            else
            {
                app.MissingStatusString = "";
            }
        }

        private string FormatDuration(TimeSpan span)
        {
            if (span.TotalDays >= 1)
                return $"{(int)span.TotalDays}d {span.Hours}h {span.Minutes}m";
            return $"{span.Hours}h {span.Minutes}m {span.Seconds}s";
        }

        public async Task CheckAndSetDataCapturedAsync(string applicationId)
        {
            if (string.IsNullOrEmpty(applicationId)) return;

            string query = @"
SELECT 
    CASE WHEN 
         (ad.Permanent_contract = 'SASSA' OR (ad.EmployerName IS NOT NULL AND ad.Phone_work_number IS NOT NULL AND ad.EmployerOcupation IS NOT NULL))
     AND ad.RelitiveName1 IS NOT NULL
     AND ad.RelitiveName2 IS NOT NULL
     AND ad.NumberofDependents IS NOT NULL
    THEN 1 ELSE 0 END AS FieldsCaptured,
    CASE WHEN ad.CustomerSig IS NULL OR ad.CustomerSigDate IS NULL THEN 0 ELSE 1 END AS Signed,
    ad.Permanent_contract,
    ad.Id_number,
    ISNULL(docs.BankStatementsCount, 0) AS BankStatementsCount,
    ISNULL(docs.IDDocumentCount, 0) AS IDDocumentCount,
    ISNULL(docs.PayslipCount, 0) AS PayslipCount,
    ISNULL(docs.BusinessBankStatementsCount, 0) AS BusinessBankStatementsCount,
    ISNULL(docs.CompanyRegCount, 0) AS CompanyRegCount,
    ISNULL(docs.LetterOfDrawingsCount, 0) AS LetterOfDrawingsCount,
    ISNULL(docs.SASSALetterCount, 0) AS SASSALetterCount,
    ISNULL(docs.OtherDocsCount, 0) AS OtherDocsCount,
    ad.DataCapturedDate
FROM ApplicationData ad
OUTER APPLY (
    SELECT 
        COUNT(DISTINCT CASE WHEN DocumentType = 'Bank Statements' THEN DocumentType END) AS BankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'ID Document' THEN DocumentType END) AS IDDocumentCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Pay Slips / Letter from employer' THEN DocumentType END) AS PayslipCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Business Bank Statements' THEN DocumentType END) AS BusinessBankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Company Registration Document' THEN DocumentType END) AS CompanyRegCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Letter of Drawings from Accounting Officer' THEN DocumentType END) AS LetterOfDrawingsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'SASSA Letter' THEN DocumentType END) AS SASSALetterCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Other' THEN DocumentType END) AS OtherDocsCount
    FROM ApplicationFiles fileTable
    WHERE fileTable.ApplicationID = ad.ApplicationID AND fileTable.IsDeleted = 0 AND (fileTable.Error = 'False' or fileTable.Error is null)
) docs
WHERE ad.ApplicationID = @AppID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await connection.QueryFirstOrDefaultAsync<dynamic>(query, new { AppID = applicationId });
                    if (result == null) return;

                    if (result.DataCapturedDate != null) return; // Already captured

                    bool isDataCaptured = false;
                    int fieldsCaptured = result.FieldsCaptured ?? 0;
                    int signed = result.Signed ?? 0;

                    if (fieldsCaptured == 1 && signed == 1)
                    {
                        string permContract = result.Permanent_contract;
                        int bankCount = result.BankStatementsCount ?? 0;
                        int idCount = result.IDDocumentCount ?? 0;
                        int payCount = result.PayslipCount ?? 0;
                        int busBankCount = result.BusinessBankStatementsCount ?? 0;
                        int coRegCount = result.CompanyRegCount ?? 0;
                        int lodCount = result.LetterOfDrawingsCount ?? 0;
                        int sassaLetterCount = result.SASSALetterCount ?? 0;
                        int otherCount = result.OtherDocsCount ?? 0;

                        if (permContract == "Contract" || permContract == "Permanent")
                        {
                            isDataCaptured = (bankCount >= 1 && idCount >= 1 && payCount >= 1);
                        }
                        else if (permContract == "Self-employed")
                        {
                            isDataCaptured = (bankCount >= 1 && idCount >= 1 && busBankCount >= 1 && coRegCount >= 1 && lodCount >= 1);
                        }
                        else if (permContract == "SASSA")
                        {
                            bool requiresLetter = false;
                            string idNum = result.Id_number;
                            if (!string.IsNullOrEmpty(idNum) && idNum.Length >= 2)
                            {
                                if (int.TryParse(idNum.Substring(0, 2), out int yy))
                                {
                                    int birthYear = yy > (DateTime.Now.Year % 100) ? 1900 + yy : 2000 + yy;
                                    if (DateTime.Now.Year - birthYear < 60)
                                        requiresLetter = true;
                                }
                            }

                            if (requiresLetter)
                                isDataCaptured = (bankCount >= 1 && idCount >= 1 && (sassaLetterCount >= 1 || otherCount >= 1));
                            else
                                isDataCaptured = (bankCount >= 1 && idCount >= 1);
                        }
                        else if (permContract == "Retired")
                        {
                            isDataCaptured = (bankCount >= 1 && idCount >= 1);
                        }
                        else
                        {
                            isDataCaptured = (bankCount >= 1 && idCount >= 1);
                        }
                    }

                    if (isDataCaptured)
                    {
                        string updateSql = "UPDATE ApplicationData SET DataCapturedDate = GETDATE() WHERE ApplicationID = @AppID AND DataCapturedDate IS NULL";
                        await connection.ExecuteAsync(updateSql, new { AppID = applicationId });
                    }
                }
            }
            catch (Exception)
            {
                // Silently fail to not prevent main operations
            }
        }

        public async Task<IEnumerable<HeroHubApplicationGridDto>> GetHeroHubApplicationsAsync(string userId)
        {
            // 1. Calculate the Financial Month Range (20th to 19th) for Approved deals
            DateTime now = DateTime.Now;
            DateTime finStart;
            DateTime finEnd;

            if (now.Day >= 22)
            {
                finStart = new DateTime(now.Year, now.Month, 22);
                finEnd = finStart.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);
            }
            else
            {
                finStart = new DateTime(now.Year, now.Month, 22).AddMonths(-1);
                finEnd = new DateTime(now.Year, now.Month, 21).AddHours(23).AddMinutes(59).AddSeconds(59);
            }

            // 2. Define the 30-day cutoff for historical cleanup
            DateTime cutoff30Days = now.AddDays(-30);

            string sql = @"WITH NormalizedPWords AS (
    SELECT 
        ID, 
        PName, 
        CellNo,
        Contact,
        Role,
        ISNULL(IsSubRep, 0) AS IsSubRep,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode
    FROM dbo.PWords
),

UserHierarchyPaths AS (
    SELECT 
        ID AS StartUserID,
        ID AS CurrentUserID,
        Role AS CurrentRole,
        ISNULL(IsSubRep, 0) AS IsSubRep,
        0 AS Level
    FROM NormalizedPWords
    
    UNION ALL
    
    SELECT 
        uhp.StartUserID,
        parent.ID AS CurrentUserID,
        parent.Role AS CurrentRole,
        ISNULL(parent.IsSubRep, 0),
        uhp.Level + 1 AS Level
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),

HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS FoundRepID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS FoundDealerID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
),

UnreadNotificationCounts AS (
    SELECT n.ApplicationId, COUNT(n.NotificationId) AS UnreadCount
    FROM Notifications n
    WHERE n.IsRead = 0 AND n.[Platform] = 'HeroHub' 
    GROUP BY n.ApplicationId
),

-- NEW CTE: Get only the most recent mandate per application
LatestMandate AS (
    SELECT 
        ApplicationID, 
        AuthenticationStatus, 
        DateCreated,
        ROW_NUMBER() OVER (PARTITION BY ApplicationID ORDER BY CASE WHEN AuthenticationStatus IN ('Authenticated', 'AUTHENTICATED') THEN 1 ELSE 2 END, DateCreated DESC) as rn
    FROM Amplifin_Mandates
),

BankStatementOCR AS (
   SELECT af.ApplicationID, 
          MAX(CASE WHEN af.isOCR = 1 AND ISNULL(af.Error, 0) = 0 AND ar.ApplicationId IS NOT NULL THEN 1 ELSE 0 END) AS IsOCRTrue,
          MAX(CASE WHEN af.isOCR = 1 AND ISNULL(af.Error, 0) = 1 THEN 1 ELSE 0 END) AS IsOCRError
   FROM ApplicationFiles af
   LEFT JOIN AffordabilityReport ar ON af.ApplicationID = ar.ApplicationId AND ar.Active = 1
   WHERE af.DocumentType = 'Bank statements' AND af.IsDeleted = 0
   GROUP BY af.ApplicationID
),

ProcessedEmploymentNotes AS (
 SELECT 
    ApplicationID, 
    CASE 
        WHEN LEN(CleanedMessage) > 580 THEN LEFT(CleanedMessage, 580) + '...' 
        ELSE CleanedMessage 
    END AS TruncatedNote
FROM (
    SELECT 
        ApplicationID, 
        -- Just trim the whitespace; no need to strip out the date prefix anymore
        LTRIM(RTRIM(LastLine)) AS CleanedMessage
    FROM (
        SELECT 
            ApplicationID, 
            REPLACE(REPLACE(
                CASE 
                    WHEN CHARINDEX(CHAR(10), REVERSE(EmploymentNotes)) > 0 
                    THEN REVERSE(SUBSTRING(REVERSE(EmploymentNotes), 1, CHARINDEX(CHAR(10), REVERSE(EmploymentNotes)) - 1))
                    ELSE EmploymentNotes 
                END, 
            CHAR(10), ''), CHAR(13), '') AS LastLine
        FROM ApplicationData
    ) AS SubLine
    -- Removed the WHERE clause that required a hyphen, 
    -- since we are keeping the full line now regardless of a '-' delimiter.
) AS SubMessage
)

-- MAIN SELECT BLOCK
SELECT 
    ad.ApplicationID, 
    ad.Authno, 
    ad.Firstname1 + ' ' + ad.Surname AS ClientName, 
    ad.DateApplyed, 
    ad.DealTotalValue, 
    ad.Appr_Decl, 
    ad.AgreedInstallment, 
    ISNULL(au.UploadedDocsError, 0) AS UploadedDocsError, 
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,
    CASE WHEN ad.DataCapturedDate IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ISNULL(ad.EmploymentConfirmed, 0) AS EmploymentConfirmed,
    ISNULL(ad.ClientConfirmed, 0) AS ClientConfirmed, 
    ar.Status AS AffordabilityStatus, 
    CASE WHEN ad.CustomerSig IS NULL OR ad.CustomerSigDate IS NULL THEN 0 ELSE 1 END AS Signed,

    am.AuthenticationStatus, 
    ad.Dealer_Code as DealerCode, 
    ISNULL(un.UnreadCount, 0) as UnreadNotificationCount, 
    ad.Permanent_contract,
    ad.Id_number,
    ad.DataCapturedDate,
    ad.AgreedDateTime,
    ad.EmplymentconfirmedDateTime,
    ad.ClientconfirmedDateTime,
    ad.ApprovedDatetime,
    ar.VettingDateTime AS AffordabilityReportDate,
    am.DateCreated AS DebiCheckDate,
    la.LastDateApproved,

    ad.Dealer_code AS CreatorCode,
    startingUser.PName AS CreatorName,
    startingUser.CellNo AS CreatorPhone,
    startingUser.Contact AS CreatorContact,

    hm.FoundRepID AS RepID, 
    repInfo.PName AS RepName,
    repInfo.CellNo AS RepPhone,
    hm.FoundDealerID AS DealerID,
    dealerInfo.PName AS DealerName,
    dealerInfo.CellNo AS DealerPhone,
    ad.Reason,
    ad.DeclineBy,

    ISNULL(bs.IsOCRTrue, 0) AS HasOCRBankStatement,
    ISNULL(bs.IsOCRError, 0) AS HasOCRError,
    ad.LastUserID,
    ISNULL(ln.TruncatedNote, '') AS LatestNote,
    ad.AgreedLoanAmount,
    ad.PreApproveSurplus,
    COALESCE(ad.FinalLoanAmount, ar.VettedAmount, ad.ROFinalAmount, ad.CCFinalAmount) AS FinalLoanAmount,
    CASE WHEN 
         (ad.Permanent_contract = 'SASSA' OR (ad.EmployerName IS NOT NULL AND ad.Phone_work_number IS NOT NULL AND ad.EmployerOcupation IS NOT NULL))
     AND ad.RelitiveName1 IS NOT NULL
     AND ad.RelitiveName2 IS NOT NULL
     AND ad.NumberofDependents IS NOT NULL
    THEN 1 ELSE 0 END AS FieldsCaptured,
    ISNULL(docs.BankStatementsCount, 0) AS BankStatementsCount,
    ISNULL(docs.IDDocumentCount, 0) AS IDDocumentCount,
    ISNULL(docs.PayslipCount, 0) AS PayslipCount,
    ISNULL(docs.BusinessBankStatementsCount, 0) AS BusinessBankStatementsCount,
    ISNULL(docs.CompanyRegCount, 0) AS CompanyRegCount,
    ISNULL(docs.LetterOfDrawingsCount, 0) AS LetterOfDrawingsCount,
    ISNULL(docs.SASSALetterCount, 0) AS SASSALetterCount,
    ISNULL(docs.OtherDocsCount, 0) AS OtherDocsCount

FROM ApplicationData AS ad
LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
LEFT JOIN NormalizedPWords repInfo ON hm.FoundRepID = repInfo.ID
LEFT JOIN NormalizedPWords dealerInfo ON hm.FoundDealerID = dealerInfo.ID

-- Updated JOIN: Only get the row where rn = 1 (the latest DateCreated)
LEFT JOIN LatestMandate am ON ad.ApplicationID = am.ApplicationID AND am.rn = 1

LEFT JOIN ApplicationUpdates AS au ON ad.ApplicationID = au.ApplicationID
LEFT JOIN AffordabilityReport AS ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
LEFT JOIN UnreadNotificationCounts AS un ON ad.ApplicationID = un.ApplicationId
LEFT JOIN (SELECT ApplicationID, MAX(DateApproved) as LastDateApproved FROM ApplicationApprovals GROUP BY ApplicationID) la ON ad.ApplicationID = la.ApplicationID
LEFT JOIN BankStatementOCR bs ON ad.ApplicationID = bs.ApplicationID
LEFT JOIN ProcessedEmploymentNotes ln ON ad.ApplicationID = ln.ApplicationID

OUTER APPLY (
    SELECT 
        COUNT(DISTINCT CASE WHEN DocumentType = 'Bank Statements' THEN DocumentType END) AS BankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'ID Document' THEN DocumentType END) AS IDDocumentCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Pay Slips / Letter from employer' THEN DocumentType END) AS PayslipCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Business Bank Statements' THEN DocumentType END) AS BusinessBankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Company Registration Document' THEN DocumentType END) AS CompanyRegCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Letter of Drawings from Accounting Officer' THEN DocumentType END) AS LetterOfDrawingsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'SASSA Letter' THEN DocumentType END) AS SASSALetterCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Other' THEN DocumentType END) AS OtherDocsCount
    FROM ApplicationFiles fileTable
    WHERE fileTable.ApplicationID = ad.ApplicationID AND fileTable.IsDeleted = 0 AND (fileTable.Error = 'False' or fileTable.Error is null)
) docs

WHERE 
    ad.Firstname1 <> 'Test' 
    AND ad.MonthEnd IS NULL
    AND (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0)
ORDER BY ad.DateApplyed DESC;";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var applications = await connection.QueryAsync<HeroHubApplicationGridDto>(sql, new
                {
                    FinStart = finStart,
                    FinEnd = finEnd,
                    Cutoff30 = cutoff30Days
                });

                foreach (var app in applications)
                {
                    CalculateHeroHubWorkflow(app);
                }

                return applications;
            }
        }
        public async Task<IEnumerable<HeroHubApplicationGridDto>> GetHeroHubApplicationsAsync_Old(string userId)
        {
            string sql = @"WITH UserHierarchyPaths AS (
    -- Base case: everyone starts as themselves
    SELECT 
        ID AS StartUserID,
        ID AS CurrentUserID,
        Role AS CurrentRole,
        ISNULL(IsSubRep, 0) AS IsSubRep,
        0 AS Level
    FROM dbo.PWords
    
    UNION ALL
    
    -- Recursive step: walk up the hierarchy
    SELECT 
        uhp.StartUserID,
        parent.ID AS CurrentUserID,
        parent.Role AS CurrentRole,
        ISNULL(parent.IsSubRep, 0),
        uhp.Level + 1 AS Level
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),
HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
),
UnreadNotificationCounts AS (
    SELECT 
        n.ApplicationId, 
        COUNT(n.NotificationId) AS UnreadCount
    FROM Notifications n
    WHERE n.IsRead = 0 AND n.[Platform] = 'HeroHub' 
    GROUP BY n.ApplicationId
),
LastApproval AS (
    SELECT 
        ApplicationID, 
        MAX(DateApproved) AS LastDateApproved
    FROM ApplicationApprovals
    GROUP BY ApplicationID
),
BankStatementOCR AS (
   SELECT ApplicationFiles.ApplicationID, 
          MAX(CASE WHEN isOCR = 1 AND ISNULL(Error, 0) = 0 AND NOT(AffordabilityReport.ApplicationId is null) THEN 1 ELSE 0 END) AS IsOCRTrue,
          MAX(CASE WHEN isOCR = 1 AND ISNULL(Error, 0) = 1 THEN 1 ELSE 0 END) AS IsOCRError
FROM ApplicationFiles LEFT OUTER JOIN
                         AffordabilityReport ON ApplicationFiles.ApplicationID = AffordabilityReport.ApplicationId AND AffordabilityReport.Active = 1
WHERE (ApplicationFiles.DocumentType = 'Bank statements') AND ApplicationFiles.IsDeleted = 0
GROUP BY ApplicationFiles.ApplicationID
),
-- NEW LOGIC: Extracting the last line and splitting after the second hyphen
ProcessedEmploymentNotes AS (
    SELECT 
        ApplicationID,
        CASE 
            WHEN LEN(CleanedMessage) > 580 THEN LEFT(CleanedMessage, 580) + '...' 
            ELSE CleanedMessage 
        END AS TruncatedNote
    FROM (
        SELECT 
            ApplicationID,
            LTRIM(RTRIM(REVERSE(SUBSTRING(REVERSE(LastLine), 1, CHARINDEX('-', REVERSE(LastLine)) - 1)))) AS CleanedMessage
        FROM (
            SELECT 
                ApplicationID,
                -- Isolating the last line and stripping hidden CR/LF characters
                REPLACE(REPLACE(
                    CASE 
                        WHEN CHARINDEX(CHAR(10), REVERSE(EmploymentNotes)) > 0 
                        THEN REVERSE(SUBSTRING(REVERSE(EmploymentNotes), 1, CHARINDEX(CHAR(10), REVERSE(EmploymentNotes)) - 1))
                        ELSE EmploymentNotes 
                    END, 
                CHAR(10), ''), CHAR(13), '') AS LastLine
            FROM ApplicationData
        ) AS SubLine
        -- Adding a safety check to ensure there is at least one hyphen to split on
        WHERE CHARINDEX('-', LastLine) > 0
    ) AS SubMessage
)

SELECT 
    ad.ApplicationID, 
    ad.Authno, 
    ad.Firstname1 + ' ' + ad.Surname AS ClientName, 
    ad.DateApplyed, 
    ad.DealTotalValue, 
    ad.Appr_Decl, 
    ad.AgreedInstallment, 
    ISNULL(au.UploadedDocsError, 0) AS UploadedDocsError, 
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,
    CASE WHEN ad.DataCapturedDate IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ISNULL(ad.EmploymentConfirmed, 0) AS EmploymentConfirmed,
    ISNULL(ad.ClientConfirmed, 0) AS ClientConfirmed, 
    ar.Status AS AffordabilityStatus, 
    CASE WHEN ad.CustomerSig IS NULL OR ad.CustomerSigDate IS NULL THEN 0 ELSE 1 END AS Signed,

    am.AuthenticationStatus, 
    ad.Dealer_Code as DealerCode, 
    ISNULL(un.UnreadCount, 0) as UnreadNotificationCount, 
    ad.Permanent_contract,
    ad.Id_number,
    ad.DataCapturedDate,
    ad.AgreedDateTime,
    ad.EmplymentconfirmedDateTime,
    ad.ClientconfirmedDateTime,
    ad.ApprovedDatetime,
    ar.VettingDateTime AS AffordabilityReportDate,
    am.DateCreated AS DebiCheckDate,
    la.LastDateApproved,

    -- Creator Info
    ad.Dealer_code AS CreatorCode,
    startingUser.PName AS CreatorName,
    startingUser.CellNo AS CreatorPhone,
    startingUser.Contact AS CreatorContact,

    -- Hierarchical Fields
    hm.RepID AS RepID, 
    repInfo.PName AS RepName,
    repInfo.CellNo AS RepPhone,
    hm.DealerID AS DealerID,
    dealerInfo.PName AS DealerName,
    dealerInfo.CellNo AS DealerPhone,
    ad.Reason,
    ad.DeclineBy,

    -- Boolean result: 1 if successful OCR, 0 if not
    CASE WHEN bs.IsOCRTrue = 1 THEN 1 ELSE 0 END AS HasOCRBankStatement,
    ad.LastUserID,
    -- Using the new note field here
    ISNULL(ln.TruncatedNote, '') AS LatestNote

FROM ApplicationData AS ad
LEFT JOIN [dbo].[PWords] startingUser 
    ON CAST(ad.Dealer_code AS VARCHAR(50)) IN (
        CAST(startingUser.ConsultentID AS VARCHAR(50)), 
        CAST(startingUser.DealerID AS VARCHAR(50)), 
        CAST(startingUser.RepID AS VARCHAR(50))
    )
LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
LEFT JOIN [dbo].[PWords] repInfo ON hm.RepID = repInfo.ID
LEFT JOIN [dbo].[PWords] dealerInfo ON hm.DealerID = dealerInfo.ID

LEFT OUTER JOIN Amplifin_Mandates am ON ad.ApplicationID = am.ApplicationID
LEFT OUTER JOIN ApplicationUpdates AS au ON ad.ApplicationID = au.ApplicationID
LEFT OUTER JOIN AffordabilityReport AS ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
LEFT OUTER JOIN UnreadNotificationCounts AS un ON ad.ApplicationID = un.ApplicationId
LEFT OUTER JOIN LastApproval la ON ad.ApplicationID = la.ApplicationID
LEFT OUTER JOIN BankStatementOCR bs ON ad.ApplicationID = bs.ApplicationID
    LEFT OUTER JOIN ProcessedEmploymentNotes ln ON ad.ApplicationID = ln.ApplicationID

    WHERE 
        ad.Firstname1 <> 'Test' 
        AND (
            (ISNULL(ad.Appr_Decl, '') NOT IN ('A', 'D', 'C'))
        OR 
        (
            ad.Appr_Decl = 'A' 
            AND ISNULL(ad.ApprovedDatetime, ad.DateApplyed) >= 
                CASE 
                    WHEN DAY(GETDATE()) >= 20 
                    THEN DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 20)
                    ELSE DATEFROMPARTS(YEAR(DATEADD(MONTH, -1, GETDATE())), MONTH(DATEADD(MONTH, -1, GETDATE())), 20)
                END
        )
        OR
        (
            ad.Appr_Decl IN ('D', 'C') 
            AND ad.DateApplyed >= DATEADD(DAY, -30, GETDATE())
        )
    )
ORDER BY ad.DateApplyed DESC;";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                // No change needed to the Dapper call, it will map the new columns automatically
                var applications = await connection.QueryAsync<HeroHubApplicationGridDto>(sql, new { UserID = userId });

                foreach (var app in applications)
                {
                    CalculateHeroHubWorkflow(app);
                }

                return applications;
            }
        }

        public async Task<HeroHubVettingStatsDto> GetHeroHubVettingStatsAsync(string userId)
        {
            var stats = new HeroHubVettingStatsDto();

            DateTime today = DateTime.Today;
            DateTime start;
            DateTime end;

            // SQL Shared logic for Hierarchy
            string hierarchySql = @"
WITH UserHierarchyPaths AS (
    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, ISNULL(IsSubRep, 0) AS IsSubRep, 0 AS Level
    FROM dbo.PWords
    UNION ALL
    SELECT uhp.StartUserID, parent.ID, parent.Role, ISNULL(parent.IsSubRep, 0), uhp.Level + 1
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),
HierarchyMap AS (
    SELECT StartUserID FROM UserHierarchyPaths GROUP BY StartUserID
)";

            // 1. Month Stats (Hierarchical)
            string monthSql = hierarchySql + @"
SELECT 
    AVG(CAST(ABS(DATEDIFF(SECOND, ar.VettingDateTime, ad.ApprovedDatetime)) AS FLOAT))
FROM ApplicationData ad
INNER JOIN AffordabilityReport ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
LEFT JOIN [dbo].[PWords] startingUser 
    ON CAST(ad.Dealer_code AS VARCHAR(50)) IN (
        CAST(startingUser.ConsultentID AS VARCHAR(50)), 
        CAST(startingUser.DealerID AS VARCHAR(50)), 
        CAST(startingUser.RepID AS VARCHAR(50))
    )
LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
WHERE ad.Appr_Decl = 'A' 
  AND ad.ApprovedDatetime IS NOT NULL
  AND ar.VettingDateTime IS NOT NULL
  AND ad.ApprovedDatetime >= @Start 
  AND ad.ApprovedDatetime <= @End
  AND (startingUser.ID = (SELECT ID FROM dbo.PWords WHERE ID = @UserID) OR hm.StartUserID IS NOT NULL)";

            // 2. All Time Stats (Global - No user filter)
            string allTimeSql = @"
SELECT 
    AVG(CAST(ABS(DATEDIFF(SECOND, ar.VettingDateTime, ad.ApprovedDatetime)) AS FLOAT))
FROM ApplicationData ad
INNER JOIN AffordabilityReport ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
WHERE ad.Appr_Decl = 'A' AND ad.ApprovedDatetime IS NOT NULL AND ar.VettingDateTime IS NOT NULL";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var monthDatesSql = @"
                    SELECT TOP 1 [ID], [MonthName], [ShortCode], [DateFrom], [EndDate]
                    FROM [dbo].[MonthEndDates]
                    WHERE @today >= [DateFrom] AND @today <= [EndDate]";

                var currentMonthDates = await connection.QueryFirstOrDefaultAsync<MonthEndDates>(monthDatesSql, new { today });
                if (currentMonthDates == null)
                {
                    var fallbackSql = @"
                        SELECT TOP 1 [ID], [MonthName], [ShortCode], [DateFrom], [EndDate]
                        FROM [dbo].[MonthEndDates]
                        ORDER BY [EndDate] DESC";
                    currentMonthDates = await connection.QueryFirstOrDefaultAsync<MonthEndDates>(fallbackSql);
                }

                if (currentMonthDates != null)
                {
                    start = currentMonthDates.DateFrom.Date;
                    end = currentMonthDates.EndDate.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                }
                else
                {
                    // Fallback to hardcoded logic if database has no month end dates setup
                    DateTime now = DateTime.Now;
                    if (now.Day >= 20)
                    {
                        start = new DateTime(now.Year, now.Month, 20);
                        end = start.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59);
                    }
                    else
                    {
                        start = new DateTime(now.Year, now.Month, 20).AddMonths(-1);
                        end = new DateTime(now.Year, now.Month, 19).AddHours(23).AddMinutes(59);
                    }
                }

                stats.MonthRange = $"{start:dd MMM} - {end:dd MMM}";

                var monthSeconds = await connection.ExecuteScalarAsync<double?>(monthSql, new { UserID = userId, Start = start, End = end });
                var allTimeSeconds = await connection.ExecuteScalarAsync<double?>(allTimeSql);

                stats.AvgVettingSecondsCurrentMonth = monthSeconds ?? 0;
                stats.AvgVettingSecondsAllTime = allTimeSeconds ?? 0;
            }

            return stats;
        }

        public async Task<IEnumerable<HeroHubApplicationGridDto>> GetHeroHubApplicationsByApplicationAsync(string ApplicationID)
        {
            string sql = @"WITH UserHierarchyPaths AS (
    -- Base case: everyone starts as themselves
    SELECT 
        ID AS StartUserID,
        ID AS CurrentUserID,
        Role AS CurrentRole,
        ISNULL(IsSubRep, 0) AS IsSubRep,
        0 AS Level
    FROM dbo.PWords
    
    UNION ALL
    
    -- Recursive step: walk up the hierarchy
    SELECT 
        uhp.StartUserID,
        parent.ID AS CurrentUserID,
        parent.Role AS CurrentRole,
        ISNULL(parent.IsSubRep, 0),
        uhp.Level + 1 AS Level
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),
HierarchyMap AS (
    -- Pivot the recursive path to extract BOTH Rep and Dealer for every starting user
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
),
UnreadNotificationCounts AS (
    SELECT 
        n.ApplicationId, 
        COUNT(n.NotificationId) AS UnreadCount
    FROM Notifications n
    WHERE n.IsRead = 0 AND n.[Platform] = 'HeroHub' 
    GROUP BY n.ApplicationId
),

LastApproval AS (
    SELECT 
        ApplicationID, 
        MAX(DateApproved) AS LastDateApproved
    FROM ApplicationApprovals
    GROUP BY ApplicationID
),
LatestMandate AS (
    SELECT 
        ApplicationID, 
        AuthenticationStatus, 
        DateCreated,
        ROW_NUMBER() OVER (PARTITION BY ApplicationID ORDER BY CASE WHEN AuthenticationStatus IN ('Authenticated', 'AUTHENTICATED') THEN 1 ELSE 2 END, DateCreated DESC) as rn
    FROM Amplifin_Mandates
)

SELECT 
    ad.ApplicationID, 
    ad.Authno, 
    ad.Firstname1 + ' ' + ad.Surname AS ClientName, 
    ad.DateApplyed, 
    ad.DealTotalValue, 
    ad.Appr_Decl, 
    ad.AgreedInstallment, 
    ISNULL(au.UploadedDocsError, 0) AS UploadedDocsError, 
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,
    CASE WHEN ad.DataCapturedDate IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ISNULL(ad.EmploymentConfirmed, 0) AS EmploymentConfirmed,
    ISNULL(ad.ClientConfirmed, 0) AS ClientConfirmed, 
    ar.Status AS AffordabilityStatus, 
    CASE WHEN ad.CustomerSig IS NULL OR ad.CustomerSigDate IS NULL THEN 0 ELSE 1 END AS Signed,

    am.AuthenticationStatus, 
    ad.Dealer_Code as DealerCode, 
    ISNULL(un.UnreadCount, 0) as UnreadNotificationCount, 
    ad.Permanent_contract,
    ad.Id_number,
    ad.DataCapturedDate,
    ad.AgreedDateTime,
    ad.EmplymentconfirmedDateTime,
    ad.ClientconfirmedDateTime,
    ad.ApprovedDatetime,
    ar.VettingDateTime AS AffordabilityReportDate,
    am.DateCreated AS DebiCheckDate,
    la.LastDateApproved,

    -- Creator Info
    ad.Dealer_code AS CreatorCode,
    startingUser.PName AS CreatorName,
    startingUser.CellNo AS CreatorPhone,
    startingUser.Contact AS CreatorContact,

    -- NEW: Hierarchical Fields
    hm.RepID AS RepID, 
    repInfo.PName AS RepName,
    repInfo.CellNo AS RepPhone,
    hm.DealerID AS DealerID,
    dealerInfo.PName AS DealerName,
    dealerInfo.CellNo AS DealerPhone,
    ad.PreApproveSurplus

FROM ApplicationData AS ad
-- Bridge to translate ad.Dealer_code (which is usually an ID like '123') into a PWords User ID (U0000...)
LEFT JOIN [dbo].[PWords] startingUser 
    ON CAST(ad.Dealer_code AS VARCHAR(50)) IN (
        CAST(startingUser.ConsultentID AS VARCHAR(50)), 
        CAST(startingUser.DealerID AS VARCHAR(50)), 
        CAST(startingUser.RepID AS VARCHAR(50))
    )
LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
LEFT JOIN [dbo].[PWords] repInfo ON hm.RepID = repInfo.ID
LEFT JOIN [dbo].[PWords] dealerInfo ON hm.DealerID = dealerInfo.ID

-- Updated JOIN: Only join to the most relevant mandate record
LEFT JOIN LatestMandate am ON ad.ApplicationID = am.ApplicationID AND am.rn = 1
LEFT OUTER JOIN ApplicationUpdates AS au ON ad.ApplicationID = au.ApplicationID
LEFT OUTER JOIN AffordabilityReport AS ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
LEFT OUTER JOIN UnreadNotificationCounts AS un ON ad.ApplicationID = un.ApplicationId

LEFT OUTER JOIN LastApproval la ON ad.ApplicationID = la.ApplicationID
WHERE 
    ad.ApplicationID = @ApplicationID
    AND (
        -- 1. Show all Pending/Other status (if any exist besides A, D, C)
        (ISNULL(ad.Appr_Decl, '') NOT IN ('A', 'D', 'C'))
        
        OR 
        
        -- 2. Approved logic (20th of month cutoff)
        (
            ad.Appr_Decl = 'A' 
            AND ISNULL(ad.ApprovedDatetime, ad.DateApplyed) >= 
                CASE 
                    WHEN DAY(GETDATE()) >= 20 
                    THEN DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 20)
                    ELSE DATEFROMPARTS(YEAR(DATEADD(MONTH, -1, GETDATE())), MONTH(DATEADD(MONTH, -1, GETDATE())), 20)
                END
        )

        OR

        -- 3. Declined/Cancelled logic (Last 30 days only)
        (
            ad.Appr_Decl IN ('D', 'C') 
            AND ad.DateApplyed >= DATEADD(DAY, -30, GETDATE())
        )
    )
ORDER BY ad.DateApplyed DESC;";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                // No change needed to the Dapper call, it will map the new columns automatically
                var applications = await connection.QueryAsync<HeroHubApplicationGridDto>(sql, new { ApplicationID = ApplicationID });

                foreach (var app in applications)
                {
                    CalculateHeroHubWorkflow(app);
                }

                return applications;
            }
        }

        private void CalculateHeroHubWorkflow(HeroHubApplicationGridDto app)
        {
            app.MissingStatusString = "";

            // 1. Status & Badge
            if (app.Appr_Decl == "A") { app.Status = "Approved"; app.StatusBadgeClass = "status-badge status-badge-approved"; }
            else if (app.Appr_Decl == "D") { app.Status = "Declined"; app.StatusBadgeClass = "status-badge status-badge-declined"; }
            else if (app.Appr_Decl == "C") { app.Status = "Cancelled"; app.StatusBadgeClass = "status-badge status-badge-cancelled"; }
            else { app.Status = "Inprogress"; app.StatusBadgeClass = "status-badge status-badge-under-review"; }

            if (app.Status == "Declined")
            {
                app.CurrentStep = string.IsNullOrEmpty(app.DeclineBy) ? "Declined" : $"Declined - {app.DeclineBy}";
                app.RequiredAction = "Application is Declined.";
                app.StepColorClass = "bg-gray-400";
                return;
            }

            if (app.Status == "Cancelled")
            {
                app.CurrentStep = "Cancelled";
                app.RequiredAction = "Application is Cancelled.";
                app.StepColorClass = "bg-gray-400";
                return;
            }

            // --- SEQUENTIAL STEP LOGIC ---

            // Step 2: Preapproval (AgreedInstallment)
            if (!app.AgreedDateTime.HasValue)
            {
                app.CurrentStep = "Step 2: Preapproval";
                app.RequiredAction = "Complete Preapproval details.";
                app.StepColorClass = "step-dot-active";
                return;
            }

            // Step 3 & 4: Full Details & Docs
            if (!app.DataCapturedDate.HasValue)
            {
                app.CurrentStep = "Step 3: Complete Application Info";
                app.StepColorClass = (app.UploadedDocsError || app.AdditionalInfoError) ? "step-dot-error" : "step-dot-active";

                if (app.UploadedDocsError) app.RequiredAction = "Error in documents. Please upload correct files.";
                else if (app.AdditionalInfoError) app.RequiredAction = "Error in client details. Please review.";
                else app.RequiredAction = "Upload required documents, capture full client details, and get signatures.";

                var missingItems = new List<string>();

                // 1. Signature check
                if (app.Signed == 0)
                {
                    missingItems.Add("Signature");
                }

                // 2. Fields check (Additional info)
                if (app.FieldsCaptured == 0)
                {
                    missingItems.Add("Additional info");
                }

                // 3. Document check
                var missingDocs = new List<string>();
                var requiredDocs = new List<(string Name, int Count)>();

                string contract = app.Permanent_contract ?? "";
                if (contract.Equals("Contract", StringComparison.OrdinalIgnoreCase) || 
                    contract.Equals("Permanent", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                    requiredDocs.Add(("Payslip", app.PayslipCount));
                }
                else if (contract.Equals("Self-employed", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                    requiredDocs.Add(("Business bank statement", app.BusinessBankStatementsCount));
                    requiredDocs.Add(("Company registration document", app.CompanyRegCount));
                    requiredDocs.Add(("Letter of drawings", app.LetterOfDrawingsCount));
                }
                else if (contract.Equals("SASSA", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));

                    // Age calculation for SASSA letter
                    bool requiresLetter = false;
                    string idNum = app.Id_number ?? "";
                    if (!string.IsNullOrEmpty(idNum) && idNum.Length >= 2)
                    {
                        if (int.TryParse(idNum.Substring(0, 2), out int yy))
                        {
                            int birthYear = yy > (DateTime.Now.Year % 100) ? 1900 + yy : 2000 + yy;
                            if (DateTime.Now.Year - birthYear < 60)
                            {
                                requiresLetter = true;
                            }
                        }
                    }

                    if (requiresLetter)
                    {
                        requiredDocs.Add(("SASSA letter", app.SASSALetterCount));
                    }
                }
                else
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                }

                int missingRequiredCount = 0;
                foreach (var doc in requiredDocs)
                {
                    if (doc.Count == 0)
                    {
                        missingRequiredCount++;
                        missingDocs.Add(doc.Name);
                    }
                }

                if (missingRequiredCount > 0)
                {
                    if (missingRequiredCount == requiredDocs.Count)
                    {
                        missingItems.Add("All docs");
                    }
                    else
                    {
                        missingItems.AddRange(missingDocs);
                    }
                }

                if (missingItems.Any())
                {
                    app.MissingStatusString = "MISSING: " + string.Join(", ", missingItems);
                }
                else
                {
                    app.MissingStatusString = "";
                }
            }
            else
            {
                bool isAffordabilityDone = string.Equals(app.AffordabilityStatus, "Completed", StringComparison.OrdinalIgnoreCase);
                if (!isAffordabilityDone)
                {
                    app.CurrentStep = "Step 5: Affordability";
                    app.RequiredAction = "Complete Affordability Vetting.";
                    app.StepColorClass = "step-dot-active";
                    return;
                }

                // Step 6: Employment Confirmation
                if (!app.EmplymentconfirmedDateTime.HasValue)
                {
                    app.CurrentStep = "Step 6: Employment Confirmation";
                    app.RequiredAction = "Awaiting Employment Verification.";
                    app.StepColorClass = "step-dot-active";
                    return;
                }

                // Step 7: Client Confirmation
                if (!app.ClientconfirmedDateTime.HasValue)
                {
                    app.CurrentStep = "Step 7: Client Confirmation";
                    app.RequiredAction = "Wait for Client Confirmation.";
                    app.StepColorClass = "step-dot-active";
                    return;
                }
                if (app.AuthenticationStatus != "Authenticated")
                {
                    app.CurrentStep = "Step 8: Debi Check";

                    // Provide more specific feedback based on the state
                    if (string.IsNullOrEmpty(app.AuthenticationStatus))
                    {
                        app.RequiredAction = "Perform DebiCheck Authentication.";
                    }
                    else
                    {
                        app.RequiredAction = $"DebiCheck Status: {app.AuthenticationStatus}. Awaiting Successful Authentication.";
                    }

                    app.StepColorClass = "step-dot-active";
                    return; // Stop here until the bank confirms authentication
                }

                // Step 9: Approval
                if (app.Status == "Approved")
                {
                    app.CurrentStep = "Completed";
                    app.RequiredAction = "Application Fully Approved.";
                    app.StepColorClass = "step-dot-success";
                }
                else
                {
                    app.CurrentStep = "Step 9: Approval";
                    app.RequiredAction = "Approval Required";
                    app.StepColorClass = "step-dot-active";
                }
            }

            // DURATION CALCULATIONS
            if (app.DateApplyed.HasValue)
                app.CreationToOfferDuration = FormatDuration(DateTime.Now - app.DateApplyed.Value);

            // 2. Tracking the "Active" Step Duration
            if (app.Status == "Inprogress")
            {
                // If we are waiting for Pre-Offer acceptance
                if (!app.AgreedDateTime.HasValue)
                {
                    app.OfferToDataCapturedDuration = FormatDuration(DateTime.Now - app.DateApplyed.Value);
                }
                // If we are waiting for Full Data/Docs (Step 3)
                else if (!app.DataCapturedDate.HasValue)
                {
                    app.OfferToDataCapturedDuration = FormatDuration(DateTime.Now - app.AgreedDateTime.Value);
                }
                // If we are waiting for Affordability Vetting (Step 5)
                else if (app.AffordabilityStatus != "Completed")
                {
                    app.DataCapturedToAffordabilityDuration = FormatDuration(DateTime.Now - app.DataCapturedDate.Value);
                }
                // If we are waiting for Employment Confirmation (Step 6)
                else if (!app.EmplymentconfirmedDateTime.HasValue)
                {
                    app.AffordabilityToEmploymentDuration = FormatDuration(DateTime.Now - app.AffordabilityReportDate.Value);
                }
                // If we are waiting for Client Confirmation (Step 7)
                else if (!app.ClientconfirmedDateTime.HasValue)
                {
                    app.EmploymentToClientDuration = FormatDuration(DateTime.Now - app.EmplymentconfirmedDateTime.Value);
                }
                // If we are waiting for DebiCheck (Step 8)
                else if (app.AuthenticationStatus == null)
                {
                    app.ClientToDebicheckDuration = FormatDuration(DateTime.Now - app.ClientconfirmedDateTime.Value);
                }
                // If we are waiting for Final Approval (Step 9)
                else if (!app.ApprovedDatetime.HasValue)
                {
                    app.DebicheckToApprovalDuration = FormatDuration(DateTime.Now - app.DebiCheckDate.Value);
                }
            }

            // Compute MissingStatusString for Step 3
            if (app.CurrentStep == "Step 3: Complete Application Info")
            {
                var missingItems = new List<string>();

                // 1. Signature check
                if (app.Signed == 0)
                {
                    missingItems.Add("Signature");
                }

                // 2. Fields check (Additional info)
                if (app.FieldsCaptured == 0)
                {
                    missingItems.Add("Additional info");
                }

                // 3. Document check
                var missingDocs = new List<string>();
                var requiredDocs = new List<(string Name, int Count)>();

                string contract = app.Permanent_contract ?? "";
                if (contract.Equals("Contract", StringComparison.OrdinalIgnoreCase) || 
                    contract.Equals("Permanent", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                    requiredDocs.Add(("Payslip", app.PayslipCount));
                }
                else if (contract.Equals("Self-employed", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                    requiredDocs.Add(("Business bank statement", app.BusinessBankStatementsCount));
                    requiredDocs.Add(("Company registration document", app.CompanyRegCount));
                    requiredDocs.Add(("Letter of drawings", app.LetterOfDrawingsCount));
                }
                else if (contract.Equals("SASSA", StringComparison.OrdinalIgnoreCase))
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));

                    // Age calculation for SASSA letter
                    bool requiresLetter = false;
                    string idNum = app.Id_number ?? "";
                    if (!string.IsNullOrEmpty(idNum) && idNum.Length >= 2)
                    {
                        if (int.TryParse(idNum.Substring(0, 2), out int yy))
                        {
                            int birthYear = yy > (DateTime.Now.Year % 100) ? 1900 + yy : 2000 + yy;
                            if (DateTime.Now.Year - birthYear < 60)
                            {
                                requiresLetter = true;
                            }
                        }
                    }

                    if (requiresLetter)
                    {
                        requiredDocs.Add(("SASSA letter", app.SASSALetterCount));
                    }
                }
                else
                {
                    requiredDocs.Add(("Bank statement", app.BankStatementsCount));
                    requiredDocs.Add(("ID document", app.IDDocumentCount));
                }

                int missingRequiredCount = 0;
                foreach (var doc in requiredDocs)
                {
                    if (doc.Count == 0)
                    {
                        missingRequiredCount++;
                        missingDocs.Add(doc.Name);
                    }
                }

                if (missingRequiredCount > 0)
                {
                    if (missingRequiredCount == requiredDocs.Count)
                    {
                        missingItems.Add("All docs");
                    }
                    else
                    {
                        missingItems.AddRange(missingDocs);
                    }
                }

                if (missingItems.Any())
                {
                    app.MissingStatusString = "MISSING: " + string.Join(", ", missingItems);
                }
                else
                {
                    app.MissingStatusString = "";
                }
            }
            else
            {
                app.MissingStatusString = "";
            }
        }

        public async Task<ServiceResponse<decimal>> GetMaxLoanAmountAsync(int score)
        {
            var response = new ServiceResponse<decimal>();
            //clsDatabase _db = new clsDatabase();

            // Default to 0 if no rule matches
            decimal maxLoanAmount = 0;
            bool ruleMatched = false;

            // 1. Fetch Rules for 'Max Loan Calculation'
            string ssql = @"
        SELECT r.ComparisonValue
        FROM Rules r 
        INNER JOIN RuleCategory c ON r.CategoryID = c.CategoryID
        WHERE c.CategoryName = 'Max Loan Calculation' AND r.IsActive = 1
        ORDER BY r.RuleID;";

            try
            {
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    SqlCommand cmd = new SqlCommand(ssql, connection);
                    await connection.OpenAsync();

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            // Format Expected in DB: "MinScore,MaxScore,LoanAmount"
                            // Example: "570,610,40000"
                            string compValue = reader.IsDBNull(0) ? "" : reader.GetString(0);
                            string[] values = compValue.Split(',');

                            if (values.Length >= 3)
                            {
                                if (decimal.TryParse(values[0].Trim(), out decimal minScore) &&
                                    decimal.TryParse(values[1].Trim(), out decimal maxScore) &&
                                    decimal.TryParse(values[2].Trim(), out decimal ruleLoanAmount))
                                {
                                    // Check if the provided score falls within this rule's range
                                    if (score >= minScore && score <= maxScore)
                                    {
                                        maxLoanAmount = ruleLoanAmount;
                                        ruleMatched = true;
                                        break; // Stop checking other rules once we find a match
                                    }
                                }
                            }
                        }
                    }
                }

                response.Data = maxLoanAmount;
                response.Success = true;

                if (ruleMatched)
                {
                    response.Message = $"Max loan calculated: R{maxLoanAmount:N2} based on score {score}.";
                }
                else
                {
                    // Handle the gap (e.g., score between 7 and 569, which wasn't on the image)
                    response.Message = $"No specific rule found for score {score}. Defaulting to R0.00.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error calculating max loan: {ex.Message}";
                response.Data = 0;
            }

            return response;
        }

        public async Task<ServiceResponse<int>> GetApplicationScore(string ApplicationID)
        {
            var response = new ServiceResponse<int>();
            //clsDatabase _db = new clsDatabase();
            string sql = @"SELECT        PersonScoreResult.ResultType, PersonScoreResult.Score, PersonScoreReport.ApplicationID
FROM            PersonScoreReport INNER JOIN
                         PersonScoreResult ON PersonScoreReport.PersonScoreReportID = PersonScoreResult.PersonScoreReportID
WHERE        (PersonScoreReport.ApplicationID = @ApplicationID) AND (PersonScoreResult.ResultType = 'SRC')";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            int _dealer = Convert.ToInt32(reader["Score"]);
                            response.Data = _dealer;
                            response.Success = true;
                            response.Message = "Score retrieved successfully.";
                            return response;
                            //return _dealer;
                        }
                    }
                }
            }
            response.Data = 0;
            response.Success = false;
            response.Message = "Score cant be retrieved";
            return response;

        }

        public async Task<ServiceResponse<int>> ProcessApplicationWorkflowAsync(SubmitApplicationRequestDto request)
        {
            if (!string.IsNullOrEmpty(request.WixPayload))
            {
                try
                {
                    request.ApplicationData = MapWixPayloadToModel(request.WixPayload);
                    request.DealerCode = "899";
                    request.UserID = "U999999";
                    request.ApplicationData.DealerCode = "899";
                    request.ApplicationData.CreatedByUserID = "U999999";
                    request.ApplicationData.ApplicationSource = "W";
                }
                catch (Exception ex)
                {
                    return new ServiceResponse<int>
                    {
                        Success = false,
                        Message = $"Wix Payload parsing/mapping failed: {ex.Message}"
                    };
                }
            }

            bool isPprConfig = _configuration.GetValue<bool>("AppSettings:IsPPR");

            bool isDemoMode = request.ApplicationData.IDNo == "0000000000000" && isPprConfig;

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                bool isWebsiteApp = request.ApplicationData?.ApplicationSource == "W" || !string.IsNullOrEmpty(request.WixPayload);
                string duplicateCheckSql;
                object queryParams;

                if (isWebsiteApp)
                {
                    int websiteDupHours = _configuration.GetValue<int?>("AppSettings:WebsiteDuplicatePreventionHours") ?? 24;
                    duplicateCheckSql = @"
                        SELECT TOP 1 ApplicationID 
                        FROM ApplicationData 
                        WHERE Id_number = @IDNo 
                        AND DateApplyed > DATEADD(hour, -@Hours, GETDATE())";
                    queryParams = new { IDNo = request.ApplicationData.IDNo, Hours = websiteDupHours };
                }
                else
                {
                    duplicateCheckSql = @"
                        SELECT TOP 1 ApplicationID 
                        FROM ApplicationData 
                        WHERE Id_number = @IDNo 
                        AND DateApplyed > DATEADD(second, -60, GETDATE())";
                    queryParams = new { IDNo = request.ApplicationData.IDNo };
                }

                var existingId = await connection.QueryFirstOrDefaultAsync<int?>(duplicateCheckSql, queryParams);

                if (existingId.HasValue)
                {
                    return new ServiceResponse<int>
                    {
                        Success = false,
                        Message = isWebsiteApp 
                            ? "A submission has already been received for this ID number recently. Please wait."
                            : "A submission is already in progress for this ID. Please wait a moment."
                    };
                }
            }

            var response = new ServiceResponse<int>();
            //clsDatabase _db = new clsDatabase();

            // Resolve services to break circular dependency
            var _ruleService = _serviceProvider.GetRequiredService<IRulesDataService>();
            var _experianService = _serviceProvider.GetRequiredService<IExperianService>();

            int appId = 0; // Track ID for cleanup

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                // REMOVED: using (var transaction = connection.BeginTransaction()) 
                // We run without a transaction scope so data is immediately visible to RuleService.

                try
                {
                    // 1. Create Application (Pass null for transaction)
                    // This immediately commits the row so RuleService can "See" it.

                    if (isDemoMode)
                    {
                        appId = await InsertApplicationDataTxDemo(request.ApplicationData, request.UserID, request.DealerCode, connection, null);
                        await CreateLogTx(appId, "Application Created", "Completed", "New Application Created", request.UserID, connection, null);
                        string dealerType = await GetDealerType(request.DealerCode);

                        var repoRateResponse = await GetActiveRepoRateAsync();
                        if (!repoRateResponse.Success) throw new Exception("Active Repo Rate not found");

                        var intrestrate = await GetInterestRateAsync(request.DealerCode, request.ApplicationData.Salary, appId.ToString());
                        decimal calculatedRate = intrestrate.Data;

                        // Pass null for transaction
                        await UpdateInterestRateTx(appId, calculatedRate, connection, null);

                        // 7. Calculate Surplus
                        // decimal surplus = await GetSurplusAsync(appId, 0, 0);

                        // Pass null for transactionawait
                        await UpdateSurplusTx(appId, 5000.00m, connection, null);
                        Random rnd = new Random();
                        CreditCheckRequest _creditCheck = new CreditCheckRequest
                        {
                            ApplicationID = appId.ToString(),
                            NetIncome = request.ApplicationData.Salary + request.ApplicationData.AdditionalIncome,
                            Rent = request.ApplicationData.RentAmount,
                            // RANDOMIZED FOR DEMO, OTHERWISE REAL DATA
                            ExistingDebtInstalments = isDemoMode ? rnd.Next(150, 2501) : await GetAllExperianExpensysAsync(appId.ToString()),
                            LivingExpenses = CalculateAffordability(request.ApplicationData.Salary + request.ApplicationData.AdditionalIncome),
                            CreditScore = isDemoMode ? rnd.Next(575, 626) : await GetCreditScoreAsync(appId.ToString()),
                            RequestType = "PreCheck",
                            EmploymentType = request.ApplicationData.EmploymentType
                        };

                        ServiceResponse<CreditCheckResponse> CreditAmount = await _creditCalculationInterface.CalculateCreditLimitAsync(_creditCheck);

                        if (CreditAmount.Data.IsQualified == false)
                        {
                            throw new Exception(CreditAmount.Data.QualificationMessage);
                        }

                        response.Success = true;
                        response.Data = appId;
                        response.Message = isDemoMode ? "Demo Application Processed Successfully" : "Application Processed Successfully";
                    }
                    else
                    {
                        appId = await InsertApplicationDataTx(request.ApplicationData, request.UserID, request.DealerCode, connection, null);
                        await CreateLogTx(appId, "Application Created", "Completed", "New Application Created", request.UserID, connection, null);
                        // 2. Rule: Pre-Credit Check
                        // Now this will work because the INSERT above is committed/visible
                        var preCheckResult = await _ruleService.ProcessApplicationAsync(appId, "Pre-Credit Check");
                        if (!preCheckResult.Passed)
                        {

                            throw new Exception($"Rule Check Failed: {preCheckResult.Reason}");

                        }

                        // 3. Experian Quick Check
                        var scoreRequest = new GetPersonScore_Request { IdNumber = request.ApplicationData.IDNo, ApplicationID = appId.ToString() };
                        PersonScoreResponse quickCheckPassed = await _experianService.GetPersonsScoreAsync(scoreRequest);


                        if (quickCheckPassed == null) // Assuming null means failure/offline based on your logic
                        {
                            throw new Exception("Experian Quick Rule Check Failed (Service returned null).");
                        }

                        // Check for the Sigma Score (SS) in the Results list
                        bool hasSigmaScore = false;
                        if (quickCheckPassed.Results != null)
                        {
                            foreach (var result in quickCheckPassed.Results)
                            {
                                if (result.ResultType == "SRC")
                                {
                                    hasSigmaScore = true;
                                    break;
                                }
                            }
                        }


                        if (!hasSigmaScore)
                        {
                            // This triggers your manual rollback/decline logic in the catch block
                            throw new Exception("Rule Check Failed: No Sigma Score (SRC) found. Experian data issue for this ID. Please Contact Challenor Office Vetting Team");
                        }


                        // 4. Rule: Scorecard Lookup
                        var scorecardResult = await _ruleService.ProcessApplicationAsync(appId, "Scorecard Lookup");
                        if (!scorecardResult.Passed)
                        {
                            throw new Exception($"Rule Check Failed: {scorecardResult.Reason}");
                        }

                        // 5. Experian Full Report
                        Gender gender = GetGenderFromId(request.ApplicationData.IDNo);
                        NS_Request fullReq = new NS_Request
                        {
                            Address1 = request.ApplicationData.Address,
                            Address2 = request.ApplicationData.City,
                            Address3 = request.ApplicationData.Suburb,
                            Identity_number = request.ApplicationData.IDNo,
                            Forename = request.ApplicationData.Name,
                            Surname = request.ApplicationData.Surname,
                            CellTelNo = request.ApplicationData.CellNumber,
                            DateOfBirth = GetDateOfBirthFromIdstring(request.ApplicationData.IDNo),
                            Gender = gender.ToString(),
                            PostalCode = request.ApplicationData.PostalCode,
                            ClientRef = appId.ToString()
                        };

                        try
                        {
                            NS_FullCreditReport fullReportSuccess = await _experianService.GetFullCreditReportAsync(fullReq, appId.ToString());
                            if (fullReportSuccess == null)
                            {
                                throw new Exception("Full Credit Report generation failed.");
                            }
                        }
                        catch
                        {

                        }


                        // 6. Calculate Interest Rate
                        string dealerType = await GetDealerType(request.DealerCode);

                        var repoRateResponse = await GetActiveRepoRateAsync();
                        if (!repoRateResponse.Success) throw new Exception("Active Repo Rate not found");

                        var intrestrate = await GetInterestRateAsync(request.DealerCode, request.ApplicationData.Salary, appId.ToString());
                        decimal calculatedRate = intrestrate.Data;

                        // Pass null for transaction
                        await UpdateInterestRateTx(appId, calculatedRate, connection, null);

                        // 7. Calculate Surplus
                        decimal surplus = await GetSurplusAsync(appId, 0, 0);

                        // Pass null for transaction
                        await UpdateSurplusTx(appId, surplus, connection, null);

                        // 8. Rule: Credit Bureau (Full)
                        var finalRuleResult = await _ruleService.ProcessApplicationAsync(appId, "Credit Bureau (Full)");
                        if (!finalRuleResult.Passed)
                        {


                            throw new Exception($"Final Credit Bureau Rule Check Failed: {finalRuleResult.Reason}");
                        }
                        CreditCheckRequest _creditCheck = new CreditCheckRequest
                        {
                            ApplicationID = appId.ToString(),
                            NetIncome = request.ApplicationData.Salary + request.ApplicationData.AdditionalIncome,
                            Rent = request.ApplicationData.RentAmount,
                            ExistingDebtInstalments = await GetAllExperianExpensysAsync(appId.ToString()), // You can enhance this to fetch actual instalments if needed
                            LivingExpenses = CalculateAffordability(request.ApplicationData.Salary + request.ApplicationData.AdditionalIncome), // You can enhance this to fetch actual living expenses if needed
                            CreditScore = await GetCreditScoreAsync(appId.ToString()),
                            RequestType = "PreCheck",
                            EmploymentType = request.ApplicationData.EmploymentType
                        };

                        ServiceResponse<CreditCheckResponse> CreditAmount = await _creditCalculationInterface.CalculateCreditLimitAsync(_creditCheck);

                        if (CreditAmount.Data.IsQualified == false)
                        {
                            //response.Success = false;
                            //response.Data = appId;
                            //response.Message = CreditAmount.Data.QualificationMessage;
                            throw new Exception(CreditAmount.Data.QualificationMessage);
                        }
                    }

                    // Wix Application Success Path: Reassign to next round-robin dealer code
                    if (request.ApplicationData?.ApplicationSource == "W")
                    {
                        var eligibleDealer = await GetNextRoundRobinDealerAsync(connection);
                        string updateDealerSql = @"
                            UPDATE ApplicationData 
                            SET Dealer_code = @DealerCode, CreatedByUserID = @UserId 
                            WHERE ApplicationID = @AppId";
                        using (var updateCmd = new SqlCommand(updateDealerSql, connection))
                        {
                            updateCmd.Parameters.AddWithValue("@DealerCode", eligibleDealer.DealerCode);
                            updateCmd.Parameters.AddWithValue("@UserId", eligibleDealer.UserId);
                            updateCmd.Parameters.AddWithValue("@AppId", appId);
                            await updateCmd.ExecuteNonQueryAsync();
                        }
                        await CreateLogTx(appId, "Application Assigned", "Completed", $"Application assigned to Dealer {eligibleDealer.DealerCode} via Round-Robin", eligibleDealer.UserId, connection, null);
                    }

                    // SUCCESS
                    // SUCCESS
                    response.Success = true;
                    response.Data = appId;
                    response.Message = "Application Processed Successfully";
                }
                catch (Exception ex)
                {
                    // MANUAL ROLLBACK
                    // Since we committed Step 1 immediately, we must manually delete the "Orphan" application
                    string msg = ex.Message;
                    if (appId > 0)
                    {

                        msg = msg.Replace("Rule Check Failed", "");
                        msg = msg.Replace("Final Credit Bureau Rule Check Failed", "");
                        msg = msg.Replace("Scorecard Lookup Rule Check Failed", "");
                        msg = msg.Replace("Final Credit Bureau ", "");
                        msg = msg.Replace("Final Credit Bureau", "");
                        msg = msg.Replace(":", "");
                        msg = msg.Trim();
                        await DeclineApplication(appId, msg, connection);
                        await SendApplicationNotification(appId.ToString(), "HUB APP quick check decline", "123", false, "123", null, null, null);


                        // await DeclineApplication(appId, ex.Message, connection);
                        // await CleanupFailedApplication(appId, connection);


                    }

                    response.Success = false;
                    response.Data = 0;
                    response.Message = msg;
                    Console.WriteLine(ex.ToString());
                }
            }
            return response;
        }

        private class EligibleDealer
        {
            public string UserId { get; set; } = string.Empty;
            public string DealerCode { get; set; } = string.Empty;
        }

        private string CleanNumericString(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var sb = new StringBuilder();
            foreach (char c in value)
            {
                if (char.IsDigit(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private string CleanCellNumberString(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var sb = new StringBuilder();
            string trimmed = value.Trim();
            if (trimmed.StartsWith("+"))
            {
                sb.Append("+");
            }
            foreach (char c in trimmed)
            {
                if (char.IsDigit(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private decimal ParseDecimal(string? value)
        {
            if (string.IsNullOrEmpty(value)) return 0;
            string cleaned = value.Replace("\u00A0", "").Replace(" ", "").Replace("\t", "").Replace(",", "").Trim();
            if (decimal.TryParse(cleaned, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal result))
            {
                return result;
            }
            return 0;
        }

        private ClientApplicationModel MapWixPayloadToModel(string wixJson)
        {
            var appModel = new ClientApplicationModel();
            var obj = Newtonsoft.Json.Linq.JObject.Parse(wixJson);
            var dataToken = obj["data"] ?? obj;

            var submissionsArray = dataToken["submissions"] as Newtonsoft.Json.Linq.JArray;
            if (submissionsArray != null)
            {
                foreach (var item in submissionsArray)
                {
                    string label = item["label"]?.ToString()?.Trim() ?? string.Empty;
                    string val = item["value"]?.ToString() ?? string.Empty;

                    if (string.IsNullOrEmpty(label)) continue;

                    if (label.Equals("First Name", StringComparison.OrdinalIgnoreCase) || label.Contains("First Name"))
                    {
                        appModel.Name = val.Trim();
                    }
                    else if (label.Equals("Surname", StringComparison.OrdinalIgnoreCase) || label.Equals("Last Name", StringComparison.OrdinalIgnoreCase) || label.Contains("Surname") || label.Contains("Last Name"))
                    {
                        appModel.Surname = val.Trim();
                    }
                    else if (label.Equals("RSA ID Number", StringComparison.OrdinalIgnoreCase) || label.Contains("ID Number") || label.Contains("ID No") || label.Contains("Identity"))
                    {
                        appModel.IDNo = CleanNumericString(val);
                    }
                    else if (label.Equals("Phone Number", StringComparison.OrdinalIgnoreCase) || label.Contains("Phone") || label.Contains("Cell") || label.Contains("Mobile"))
                    {
                        appModel.CellNumber = CleanCellNumberString(val);
                    }
                    else if (label.Equals("Employment Status", StringComparison.OrdinalIgnoreCase) || label.Contains("Employment"))
                    {
                        appModel.EmployerStatus = val.Trim();
                        appModel.EmploymentType = val.Trim();
                    }
                    else if (label.Equals("Nett Salary", StringComparison.OrdinalIgnoreCase) || label.Contains("Salary") || label.Contains("Nett"))
                    {
                        appModel.Salary = ParseDecimal(val);
                    }
                    else if (label.Equals("Additional Income", StringComparison.OrdinalIgnoreCase) || label.Contains("Additional"))
                    {
                        appModel.AdditionalIncome = ParseDecimal(val);
                    }
                    else if (label.Equals("Rent Amount", StringComparison.OrdinalIgnoreCase) || label.Contains("Rent") || label.Contains("Bond"))
                    {
                        appModel.RentAmount = ParseDecimal(val);
                    }
                    else if (label.Equals("Multi-line address", StringComparison.OrdinalIgnoreCase) || label.Contains("address"))
                    {
                        appModel.Address = val.Trim();
                    }
                }
            }

            var contactToken = dataToken["contact"];
            if (contactToken != null)
            {
                if (string.IsNullOrEmpty(appModel.Name))
                {
                    appModel.Name = contactToken["name"]?["first"]?.ToString()?.Trim() ?? string.Empty;
                }
                if (string.IsNullOrEmpty(appModel.Surname))
                {
                    appModel.Surname = contactToken["name"]?["last"]?.ToString()?.Trim() ?? string.Empty;
                }
                if (string.IsNullOrEmpty(appModel.CellNumber))
                {
                    appModel.CellNumber = CleanCellNumberString(contactToken["phone"]?.ToString());
                }

                var addressToken = contactToken["address"];
                if (addressToken != null)
                {
                    if (string.IsNullOrEmpty(appModel.Address))
                    {
                        appModel.Address = addressToken["addressLine"]?.ToString()?.Trim() ?? string.Empty;
                    }
                    if (string.IsNullOrEmpty(appModel.City))
                    {
                        appModel.City = addressToken["city"]?.ToString()?.Trim() ?? string.Empty;
                    }
                    if (string.IsNullOrEmpty(appModel.PostalCode))
                    {
                        appModel.PostalCode = CleanNumericString(addressToken["postalCode"]?.ToString());
                    }
                    if (string.IsNullOrEmpty(appModel.Suburb))
                    {
                        appModel.Suburb = addressToken["subdivision"]?.ToString()?.Trim() ?? string.Empty;
                    }
                }
            }

            if (string.IsNullOrEmpty(appModel.IDNo))
            {
                appModel.IDNo = CleanNumericString(dataToken["field:rsa_id_number"]?.ToString());
            }
            if (string.IsNullOrEmpty(appModel.CellNumber))
            {
                appModel.CellNumber = CleanCellNumberString(dataToken["field:form_field_f3be"]?.ToString());
            }
            if (string.IsNullOrEmpty(appModel.Name))
            {
                appModel.Name = dataToken["field:form_field_3a9c"]?.ToString()?.Trim() ?? string.Empty;
            }
            if (string.IsNullOrEmpty(appModel.Surname))
            {
                appModel.Surname = dataToken["field:surname"]?.ToString()?.Trim() ?? string.Empty;
            }
            if (appModel.Salary == 0)
            {
                appModel.Salary = ParseDecimal(dataToken["field:nett_salary"]?.ToString());
            }
            if (appModel.AdditionalIncome == 0)
            {
                appModel.AdditionalIncome = ParseDecimal(dataToken["field:additional_income"]?.ToString());
            }
            if (appModel.RentAmount == 0)
            {
                appModel.RentAmount = ParseDecimal(dataToken["field:loan_amount_1"]?.ToString());
            }
            if (string.IsNullOrEmpty(appModel.EmployerStatus))
            {
                appModel.EmployerStatus = dataToken["field:employment_status"]?.ToString()?.Trim() ?? string.Empty;
                appModel.EmploymentType = appModel.EmployerStatus;
            }

            appModel.DebtReviewChoice = "No";
            appModel.WhatsappChoice = "Yes";
            appModel.ApplicationSource = "W";

            return appModel;
        }

        private async Task<EligibleDealer> GetNextRoundRobinDealerAsync(SqlConnection connection)
        {
            string createTableSql = @"
                IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RoundRobinState]') AND type in (N'U'))
                BEGIN
                    CREATE TABLE [dbo].[RoundRobinState] (
                        [Key] NVARCHAR(100) PRIMARY KEY,
                        [LastValue] NVARCHAR(100) NOT NULL,
                        [UpdatedAt] DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END";
            using (var createCmd = new SqlCommand(createTableSql, connection))
            {
                await createCmd.ExecuteNonQueryAsync();
            }

            string fetchDealersSql = @"
                SELECT PWords.ID AS UserId, vw_DealerCodes.ActiveRepresentative AS DealerCode
                FROM PWords 
                INNER JOIN vw_DealerCodes ON PWords.ID = vw_DealerCodes.ID
                WHERE (PWords.Receive_WebApplications = 1)";

            var dealers = new List<EligibleDealer>();
            using (var fetchCmd = new SqlCommand(fetchDealersSql, connection))
            {
                using (var reader = await fetchCmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        string userId = reader["UserId"]?.ToString()?.Trim() ?? string.Empty;
                        string dealerCode = reader["DealerCode"]?.ToString()?.Trim() ?? string.Empty;
                        if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(dealerCode))
                        {
                            dealers.Add(new EligibleDealer { UserId = userId, DealerCode = dealerCode });
                        }
                    }
                }
            }

            if (dealers.Count == 0)
            {
                throw new Exception("No active representatives authorized to receive web applications found.");
            }

            dealers = dealers.OrderBy(d => d.DealerCode).ToList();

            if (dealers.Count == 1)
            {
                return dealers[0];
            }

            string lastAssigned = string.Empty;
            string fetchStateSql = "SELECT LastValue FROM [dbo].[RoundRobinState] WHERE [Key] = 'LastAssignedDealer'";
            using (var stateCmd = new SqlCommand(fetchStateSql, connection))
            {
                var result = await stateCmd.ExecuteScalarAsync();
                if (result != null)
                {
                    lastAssigned = result.ToString()?.Trim() ?? string.Empty;
                }
            }

            int nextIndex = 0;
            if (!string.IsNullOrEmpty(lastAssigned))
            {
                int currentIndex = dealers.FindIndex(d => d.DealerCode == lastAssigned);
                if (currentIndex != -1)
                {
                    nextIndex = (currentIndex + 1) % dealers.Count;
                }
            }

            var selectedDealer = dealers[nextIndex];

            string saveStateSql = @"
                MERGE INTO [dbo].[RoundRobinState] AS Target
                USING (SELECT 'LastAssignedDealer' AS [Key], @LastValue AS LastValue) AS Source
                ON Target.[Key] = Source.[Key]
                WHEN MATCHED THEN
                    UPDATE SET LastValue = Source.LastValue, UpdatedAt = GETDATE()
                WHEN NOT MATCHED THEN
                    INSERT ([Key], LastValue, UpdatedAt) VALUES (Source.[Key], Source.LastValue, GETDATE());";
            using (var saveCmd = new SqlCommand(saveStateSql, connection))
            {
                saveCmd.Parameters.AddWithValue("@LastValue", selectedDealer.DealerCode);
                await saveCmd.ExecuteNonQueryAsync();
            }

            return selectedDealer;
        }

        public async Task<ServiceResponse<bool>> RequestNewCreditReport(string ApplicationID, string? userId = null)
        {
            var response = new ServiceResponse<bool>();
            var _experianService = _serviceProvider.GetRequiredService<IExperianService>();

            AdditionalInfoFormDto _appinfo = GetApplicationDetailsAsync(Convert.ToInt32(ApplicationID)).Result;

            Gender gender = GetGenderFromId(_appinfo.Id_number);
            NS_Request fullReq = new NS_Request
            {
                Address1 = _appinfo.Address1,
                Address2 = _appinfo.City,
                Address3 = _appinfo.Suburb,
                Identity_number = _appinfo.Id_number,
                Forename = _appinfo.Firstname1,
                Surname = _appinfo.Surname,
                CellTelNo = _appinfo.Phone_cell,
                DateOfBirth = GetDateOfBirthFromIdstring(_appinfo.Id_number),
                Gender = gender.ToString(),
                PostalCode = _appinfo.Postcode,
                ClientRef = ApplicationID
            };


            NS_FullCreditReport fullReportSuccess = await _experianService.GetFullCreditReportAsync(fullReq, ApplicationID, userId);
            if (fullReportSuccess == null)
            {
                response.Success = false;
                response.Data = false;
                response.Message = "Full Credit Report generation failed.";
                return response;
                throw new Exception("Full Credit Report generation failed.");
            }
            response.Success = true;
            response.Data = true;
            response.Message = "";
            return response;
        }


        public async Task UpdateIntrestRate(string applicationId, string DealerCode, decimal Salary)
        {
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                var intrestrate = await GetInterestRateAsync(DealerCode, Salary, applicationId);
                decimal calculatedRate = intrestrate.Data;

                // Pass null for transaction
                await UpdateInterestRateTx(Convert.ToInt32(applicationId), calculatedRate, connection, null);
            }
        }
        public async Task<decimal> GetSurplusAsync(int applicationId, decimal income, decimal Rent)
        {
            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            var response = new ServiceResponse<bool>();
            string ssql = "";

            ssql =
                @" SELECT        cr.ApplicationID, SUM(cpa.INSTALMENT_AMOUNT) AS TotalInstallments, ApplicationData.Nettsalary + ApplicationData.AdditionalIncome AS income, case when RentAmount is null then 0 else RentAmount end as RentAmount
FROM            CreditReport AS cr INNER JOIN
                         CPA_Accounts AS cpa ON cr.CC_ENQUIRY_ID = cpa.CC_ENQUIRY_ID RIGHT OUTER JOIN
                         ApplicationData ON cr.ApplicationID = ApplicationData.ApplicationID
WHERE        (cpa.STATUS_CODE_DESC = 'OPEN/CURRENT') AND (ApplicationData.ApplicationID = @ApplicationID) AND (Not(SUBSCRIBER_NAME like '%Challenor%'))
GROUP BY cr.ApplicationID, ApplicationData.Nettsalary, ApplicationData.AdditionalIncome, RentAmount
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.Parameters.AddWithValue("@ApplicationID", applicationId);
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            decimal surplus = 0.00m;
            if (dt.Rows.Count > 0)
            {
                try
                {
                    decimal totalInstallments = Convert.ToDecimal(dt.Rows[0]["TotalInstallments"]);
                    income = Convert.ToDecimal(dt.Rows[0]["income"]);
                    decimal rentAmount = Convert.ToDecimal(dt.Rows[0]["RentAmount"]);
                    surplus = (income - totalInstallments) - rentAmount;
                }
                catch
                {

                }

            }


            return surplus;
        }

        public async Task<decimal> GetAllExperianExpensysAsync(string applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            var response = new ServiceResponse<bool>();
            string ssql = "";

            ssql =
                @"WITH LatestCreditReport AS (
    SELECT 
        ApplicationID,
        CC_ENQUIRY_ID,
        ROW_NUMBER() OVER (PARTITION BY ApplicationID ORDER BY DateCreated DESC) AS RowNum
    FROM CreditReport
    WHERE ApplicationID = @ApplicationID -- Kept your specific filter
),
CombinedAccounts AS (
    -- Query 1 (CPA) using only the latest credit report
    SELECT cr.ApplicationID, SUM(cpa.INSTALMENT_AMOUNT) AS TotalInstallments, ApplicationData.Nettsalary + ApplicationData.AdditionalIncome AS income, RentAmount
    FROM LatestCreditReport AS cr 
    INNER JOIN CPA_Accounts AS cpa ON cr.CC_ENQUIRY_ID = cpa.CC_ENQUIRY_ID 
    RIGHT OUTER JOIN ApplicationData ON cr.ApplicationID = ApplicationData.ApplicationID
    WHERE cr.RowNum = 1 -- <--- This magic line filters for only the newest report
      AND (cpa.STATUS_CODE_DESC IN ('OPEN/CURRENT', 'TERMS EXTENDED')) 
      AND (ApplicationData.ApplicationID = @ApplicationID) 
      AND (SUBSCRIBER_NAME NOT LIKE '%Challenor%')
    GROUP BY cr.ApplicationID, ApplicationData.Nettsalary, ApplicationData.AdditionalIncome, RentAmount

    UNION ALL

    -- Query 2 (NLR) using only the latest credit report
    SELECT cr.ApplicationID, SUM(cpa.INSTALMENT_AMOUNT) AS TotalInstallments, ApplicationData.Nettsalary + ApplicationData.AdditionalIncome AS income, RentAmount
    FROM LatestCreditReport AS cr 
    INNER JOIN NLR_Accounts AS cpa ON cr.CC_ENQUIRY_ID = cpa.CC_ENQUIRY_ID 
    RIGHT OUTER JOIN ApplicationData ON cr.ApplicationID = ApplicationData.ApplicationID
    WHERE cr.RowNum = 1 -- <--- This magic line filters for only the newest report
      AND (cpa.STATUS_CODE_DESC IN ('OPEN/CURRENT', 'TERMS EXTENDED')) 
      AND (ApplicationData.ApplicationID = @ApplicationID) 
      AND (SUBSCRIBER_NAME NOT LIKE '%Challenor%')
    GROUP BY cr.ApplicationID, ApplicationData.Nettsalary, ApplicationData.AdditionalIncome, RentAmount
)
SELECT 
    ApplicationID, 
    SUM(TotalInstallments) AS GrandTotalInstallments, 
    MAX(income) AS TotalIncome, 
    ISNULL(MAX(RentAmount), 0) AS RentAmount
FROM CombinedAccounts
GROUP BY ApplicationID;
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.Parameters.AddWithValue("@ApplicationID", applicationId);
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            decimal surplus = 0.00m;
            if (dt.Rows.Count > 0)
            {
                try
                {
                    return Convert.ToDecimal(dt.Rows[0][1].ToString());
                    //income = Convert.ToDecimal(dt.Rows[0]["income"]);
                    //  decimal rentAmount = Convert.ToDecimal(dt.Rows[0]["RentAmount"]);
                    // surplus = (income - totalInstallments) - rentAmount;
                }
                catch
                {
                    return 0;
                }

            }
            return 0;

            return surplus;
        }

        public async Task<int> GetCreditScoreAsync(string applicationId)
        {
            //clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            var response = new ServiceResponse<bool>();
            string ssql = "";

            ssql =
                @" SELECT        cr.ApplicationID, SUM(cpa.INSTALMENT_AMOUNT) AS TotalInstallments, ApplicationData.Nettsalary + ApplicationData.AdditionalIncome AS income, CASE WHEN RentAmount IS NULL 
                         THEN 0 ELSE RentAmount END AS RentAmount, CompuScores.SCORE_TYPE, CompuScores.SCORE
FROM            CreditReport AS cr INNER JOIN
                         CPA_Accounts AS cpa ON cr.CC_ENQUIRY_ID = cpa.CC_ENQUIRY_ID INNER JOIN
                         CompuScores ON cr.CC_ENQUIRY_ID = CompuScores.CC_ENQUIRY_ID RIGHT OUTER JOIN
                         ApplicationData ON cr.ApplicationID = ApplicationData.ApplicationID
WHERE        (cpa.STATUS_CODE_DESC = 'OPEN/CURRENT') AND (ApplicationData.ApplicationID = @ApplicationID) AND (NOT (cpa.SUBSCRIBER_NAME LIKE '%Challenor%'))
GROUP BY cr.ApplicationID, ApplicationData.Nettsalary, ApplicationData.AdditionalIncome, ApplicationData.RentAmount, CompuScores.SCORE_TYPE, CompuScores.SCORE
HAVING        (CompuScores.SCORE_TYPE = 'src')
";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.Parameters.AddWithValue("@ApplicationID", applicationId);
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

            decimal surplus = 0.00m;
            if (dt.Rows.Count > 0)
            {
                try
                {
                    return Convert.ToInt32(dt.Rows[0]["SCORE"]);
                }
                catch
                {
                }

            }

            try
            {
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    const string fallbackSql = @"
                        SELECT TOP 1 cs.SCORE
                        FROM CreditReport cr
                        INNER JOIN CompuScores cs ON cr.CC_ENQUIRY_ID = cs.CC_ENQUIRY_ID
                        WHERE cr.ApplicationID = @ApplicationID AND LOWER(cs.SCORE_TYPE) = 'src'
                        ORDER BY cr.DateCreated DESC";

                    int? fallbackScore = await connection.QueryFirstOrDefaultAsync<int?>(fallbackSql, new { ApplicationID = applicationId });
                    if (fallbackScore.HasValue && fallbackScore.Value > 0)
                    {
                        return fallbackScore.Value;
                    }
                }
            }
            catch
            {
            }

            return 0;


        }

        // Add this Helper method to ApplicationsService class


        // ... [Keep the rest of your helper methods (InsertApplicationDataTx, UpdateInterestRateTx, etc.)] ...

        // Ensure you keep your private transaction helpers from the previous fix here.
        private async Task<int> InsertApplicationDataTx(ClientApplicationModel app, string userId, string dealerCode, SqlConnection conn, SqlTransaction trans)
        {
            // Fetch snapshot fields
            string snapshotSql = @"
                SELECT 
                    u.ID AS PartnerConsultantID,
                    u.PartnerOrganisationID,
                    u.PartnerBranchID,
                    a.SalesRepUserID AS SalesRepresentativeID,
                    a.SalesAreaID
                FROM dbo.PWords u
                LEFT JOIN dbo.PartnerBranchAssignments a ON u.PartnerBranchID = CAST(a.BranchID AS VARCHAR(50)) AND a.IsActive = 1
                WHERE u.ID = @UserID";

            string snapshotOrg = null;
            string snapshotBranch = null;
            string snapshotConsultant = null;
            string snapshotArea = null;
            string snapshotRep = null;

            using (var snapCmd = new SqlCommand(snapshotSql, conn, trans))
            {
                snapCmd.Parameters.AddWithValue("@UserID", userId ?? (object)DBNull.Value);
                using (var reader = await snapCmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        snapshotConsultant = reader["PartnerConsultantID"]?.ToString();
                        snapshotOrg = reader["PartnerOrganisationID"]?.ToString();
                        snapshotBranch = reader["PartnerBranchID"]?.ToString();
                        snapshotRep = reader["SalesRepresentativeID"]?.ToString();
                        snapshotArea = reader["SalesAreaID"]?.ToString();
                    }
                }
            }

            //clsDatabase _clsDatabase = new clsDatabase();
            string newAppID = _clsDatabase.Get_NextNo("ApplicationID", "", 3);

            string sql = @"INSERT INTO ApplicationData
                  (ApplicationID, Id_number, Firstname1, Surname, Nettsalary, AdditionalIncome, DebtReviewYes, DebtReviewNo, Phone_cell, Dealer_code, CreatedByUserID, Date_of_birth, DateApplyed, Address1, Suburb, City, PostCode, Sex, RentAmount, Permanent_contract, ReferrerGuid, NumberofDependents, ApplicationSource, isStaffLoan, PreApproveSurplus, Loan_amount, PartnerOrganisationID, PartnerBranchID, PartnerConsultantID, SalesAreaID, SalesRepresentativeID)
                  VALUES 
                  (@ApplicationID, @IDNumber, @Name, @Surname, @NetSalary, @AdditionalIncome, 'False', 'True', @CellNo, @Dealer_code, @CreatedByUserID, @Date_of_birth, GETDATE(), @Address1, @Suburb, @City, @PostalCode, @Sex, @RentAmount, @Permanent_contract, @ReferrerGuid, @NumberofDependents, @ApplicationSource, @isStaffLoan, @PreApproveSurplus, @Loan_amount, @PartnerOrganisationID, @PartnerBranchID, @PartnerConsultantID, @SalesAreaID, @SalesRepresentativeID)";

            using (var command = new SqlCommand(sql, conn, trans))
            {
                command.Parameters.AddWithValue("@ApplicationID", newAppID);
                command.Parameters.AddWithValue("@IDNumber", (object)app.IDNo ?? DBNull.Value);
                command.Parameters.AddWithValue("@Name", (object)app.Name ?? DBNull.Value);
                command.Parameters.AddWithValue("@Surname", (object)app.Surname ?? DBNull.Value);
                command.Parameters.AddWithValue("@NetSalary", (object)app.Salary ?? DBNull.Value);
                command.Parameters.AddWithValue("@AdditionalIncome", (object)app.AdditionalIncome ?? DBNull.Value);
                command.Parameters.AddWithValue("@CellNo", (object)app.CellNumber ?? DBNull.Value);
                command.Parameters.AddWithValue("@Dealer_code", (object)dealerCode ?? DBNull.Value);
                command.Parameters.AddWithValue("@CreatedByUserID", (object)userId ?? DBNull.Value);
                command.Parameters.AddWithValue("@ApplicationSource", (object)app.ApplicationSource ?? "D");
                command.Parameters.Add("@Date_of_birth", SqlDbType.DateTime).Value = GetDateOfBirthFromId(app.IDNo);
                command.Parameters.AddWithValue("@Address1", (object)app.Address ?? DBNull.Value);
                command.Parameters.AddWithValue("@Suburb", (object)app.Suburb ?? DBNull.Value);
                command.Parameters.AddWithValue("@Permanent_contract", (object)app.EmployerStatus ?? DBNull.Value);
                command.Parameters.Add("@ReferrerGuid", SqlDbType.UniqueIdentifier).Value =
                            app.ReferrerGuid == Guid.Empty || app.ReferrerGuid == null
                            ? DBNull.Value
                            : (object)app.ReferrerGuid;
                command.Parameters.AddWithValue("@City", (object)app.City ?? DBNull.Value);
                command.Parameters.AddWithValue("@PostalCode", (object)app.PostalCode ?? DBNull.Value);
                command.Parameters.Add("@Sex", SqlDbType.VarChar).Value = GetGenderFromId(app.IDNo);
                command.Parameters.AddWithValue("@RentAmount", (object)app.RentAmount ?? DBNull.Value);
                command.Parameters.AddWithValue("@NumberofDependents", app.NumberofDependents);
                command.Parameters.AddWithValue("@isStaffLoan", app.isStaffLoan);
                command.Parameters.AddWithValue("@PreApproveSurplus", (object)app.PreApproveSurplus ?? DBNull.Value);
                command.Parameters.AddWithValue("@Loan_amount", (object)app.Loan_amount ?? DBNull.Value);
                command.Parameters.AddWithValue("@PartnerOrganisationID", string.IsNullOrEmpty(snapshotOrg) ? (object)DBNull.Value : snapshotOrg);
                command.Parameters.AddWithValue("@PartnerBranchID", string.IsNullOrEmpty(snapshotBranch) ? (object)DBNull.Value : snapshotBranch);
                command.Parameters.AddWithValue("@PartnerConsultantID", string.IsNullOrEmpty(snapshotConsultant) ? (object)DBNull.Value : snapshotConsultant);
                command.Parameters.AddWithValue("@SalesAreaID", string.IsNullOrEmpty(snapshotArea) ? (object)DBNull.Value : snapshotArea);
                command.Parameters.AddWithValue("@SalesRepresentativeID", string.IsNullOrEmpty(snapshotRep) ? (object)DBNull.Value : snapshotRep);

                await command.ExecuteNonQueryAsync();
            }
            return Convert.ToInt32(newAppID);
        }

        private async Task<int> InsertApplicationDataTxDemo(ClientApplicationModel app, string userId, string dealerCode, SqlConnection conn, SqlTransaction trans)
        {
            // Fetch snapshot fields
            string snapshotSql = @"
                SELECT 
                    u.ID AS PartnerConsultantID,
                    u.PartnerOrganisationID,
                    u.PartnerBranchID,
                    a.SalesRepUserID AS SalesRepresentativeID,
                    a.SalesAreaID
                FROM dbo.PWords u
                LEFT JOIN dbo.PartnerBranchAssignments a ON u.PartnerBranchID = CAST(a.BranchID AS VARCHAR(50)) AND a.IsActive = 1
                WHERE u.ID = @UserID";

            string snapshotOrg = null;
            string snapshotBranch = null;
            string snapshotConsultant = null;
            string snapshotArea = null;
            string snapshotRep = null;

            using (var snapCmd = new SqlCommand(snapshotSql, conn, trans))
            {
                snapCmd.Parameters.AddWithValue("@UserID", userId ?? (object)DBNull.Value);
                using (var reader = await snapCmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        snapshotConsultant = reader["PartnerConsultantID"]?.ToString();
                        snapshotOrg = reader["PartnerOrganisationID"]?.ToString();
                        snapshotBranch = reader["PartnerBranchID"]?.ToString();
                        snapshotRep = reader["SalesRepresentativeID"]?.ToString();
                        snapshotArea = reader["SalesAreaID"]?.ToString();
                    }
                }
            }

            //clsDatabase _clsDatabase = new clsDatabase();
            string newAppID = _clsDatabase.Get_NextNo("ApplicationID", "", 3);

            string sql = @"INSERT INTO ApplicationData
                  (ApplicationID, Id_number, Firstname1, Surname, Nettsalary, AdditionalIncome, DebtReviewYes, DebtReviewNo, Phone_cell, Dealer_code, CreatedByUserID, Date_of_birth, DateApplyed, Address1, Suburb, City, PostCode, Sex, RentAmount, Permanent_contract, ReferrerGuid, NumberofDependents, ApplicationSource, isStaffLoan, PartnerOrganisationID, PartnerBranchID, PartnerConsultantID, SalesAreaID, SalesRepresentativeID)
                  VALUES 
                  (@ApplicationID, @IDNumber, @Name, @Surname, @NetSalary, @AdditionalIncome, 'False', 'True', @CellNo, @Dealer_code, @CreatedByUserID, @Date_of_birth, GETDATE(), @Address1, @Suburb, @City, @PostalCode, @Sex, @RentAmount, @Permanent_contract, @ReferrerGuid, @NumberofDependents, @ApplicationSource, @isStaffLoan, @PartnerOrganisationID, @PartnerBranchID, @PartnerConsultantID, @SalesAreaID, @SalesRepresentativeID)";

            using (var command = new SqlCommand(sql, conn, trans))
            {
                command.Parameters.AddWithValue("@ApplicationID", newAppID);
                command.Parameters.AddWithValue("@IDNumber", (object)app.IDNo ?? DBNull.Value);
                command.Parameters.AddWithValue("@Name", (object)app.Name ?? DBNull.Value);
                command.Parameters.AddWithValue("@Surname", (object)app.Surname ?? DBNull.Value);
                command.Parameters.AddWithValue("@NetSalary", (object)app.Salary ?? DBNull.Value);
                command.Parameters.AddWithValue("@AdditionalIncome", (object)app.AdditionalIncome ?? DBNull.Value);
                command.Parameters.AddWithValue("@CellNo", (object)app.CellNumber ?? DBNull.Value);
                command.Parameters.AddWithValue("@Dealer_code", (object)dealerCode ?? DBNull.Value);
                command.Parameters.AddWithValue("@CreatedByUserID", (object)userId ?? DBNull.Value);
                command.Parameters.AddWithValue("@ApplicationSource", (object)app.ApplicationSource ?? "D");
                command.Parameters.Add("@Date_of_birth", SqlDbType.DateTime).Value = "2000-01-01";
                command.Parameters.AddWithValue("@Address1", (object)app.Address ?? DBNull.Value);
                command.Parameters.AddWithValue("@Suburb", (object)app.Suburb ?? DBNull.Value);
                command.Parameters.AddWithValue("@Permanent_contract", (object)app.EmployerStatus ?? DBNull.Value);
                command.Parameters.Add("@ReferrerGuid", SqlDbType.UniqueIdentifier).Value =
                            app.ReferrerGuid == Guid.Empty || app.ReferrerGuid == null
                            ? DBNull.Value
                            : (object)app.ReferrerGuid;
                command.Parameters.AddWithValue("@City", (object)app.City ?? DBNull.Value);
                command.Parameters.AddWithValue("@PostalCode", (object)app.PostalCode ?? DBNull.Value);
                command.Parameters.Add("@Sex", SqlDbType.VarChar).Value = GetGenderFromId(app.IDNo);
                command.Parameters.AddWithValue("@RentAmount", (object)app.RentAmount ?? DBNull.Value);
                command.Parameters.AddWithValue("@NumberofDependents", app.NumberofDependents);
                command.Parameters.AddWithValue("@isStaffLoan", app.isStaffLoan);
                command.Parameters.AddWithValue("@PartnerOrganisationID", string.IsNullOrEmpty(snapshotOrg) ? (object)DBNull.Value : snapshotOrg);
                command.Parameters.AddWithValue("@PartnerBranchID", string.IsNullOrEmpty(snapshotBranch) ? (object)DBNull.Value : snapshotBranch);
                command.Parameters.AddWithValue("@PartnerConsultantID", string.IsNullOrEmpty(snapshotConsultant) ? (object)DBNull.Value : snapshotConsultant);
                command.Parameters.AddWithValue("@SalesAreaID", string.IsNullOrEmpty(snapshotArea) ? (object)DBNull.Value : snapshotArea);
                command.Parameters.AddWithValue("@SalesRepresentativeID", string.IsNullOrEmpty(snapshotRep) ? (object)DBNull.Value : snapshotRep);

                await command.ExecuteNonQueryAsync();
            }
            return Convert.ToInt32(newAppID);
        }

        private async Task CreateLogTx(int appId, string step, string status, string notes, string userId, SqlConnection conn, SqlTransaction trans)
        {
            string sql = @"INSERT INTO dbo.ApplicationProgressLog (ApplicationID, StepName, StartDate, Status, UserID, Notes)
                   VALUES (@ApplicationID, @StepName, GETDATE(), @Status, @UserID, @Notes)";
            using (var command = new SqlCommand(sql, conn, trans))
            {
                command.Parameters.AddWithValue("@ApplicationID", appId);
                command.Parameters.AddWithValue("@StepName", step);
                command.Parameters.AddWithValue("@Status", status);
                command.Parameters.AddWithValue("@UserID", (object)userId ?? DBNull.Value);
                command.Parameters.AddWithValue("@Notes", (object)notes ?? DBNull.Value);
                await command.ExecuteNonQueryAsync();
            }
        }

        private async Task UpdateInterestRateTx(int appId, decimal rate, SqlConnection conn, SqlTransaction trans)
        {
            string sql = @"
                UPDATE ApplicationData 
                SET IntrestRate = @Rate,
                    FinalInstallment = CASE 
                        WHEN ISNULL(FinalLoanAmount, 0) > 0 AND ISNULL(FinalTerm, 0) > 0 THEN 
                            CASE WHEN @Rate > 0 THEN 
                                CAST((FinalLoanAmount * (@Rate / 1200.0) / (1.0 - POWER(1.0 + (@Rate / 1200.0), -FinalTerm))) AS DECIMAL(18,2))
                            ELSE 
                                CAST((FinalLoanAmount / FinalTerm) AS DECIMAL(18,2))
                            END
                        ELSE FinalInstallment
                    END
                WHERE ApplicationID = @ApplicationID";
            using (var cmd = new SqlCommand(sql, conn, trans))
            {
                cmd.Parameters.AddWithValue("@Rate", rate);
                cmd.Parameters.AddWithValue("@ApplicationID", appId);
                await cmd.ExecuteNonQueryAsync();
            }
        }

        private async Task UpdateSurplusTx(int appId, decimal surplus, SqlConnection conn, SqlTransaction trans)
        {
            decimal PreSurplusPer = await ProcessSurplusRule(surplus);
            decimal PreSurplus = surplus * PreSurplusPer;

            string sql = "UPDATE ApplicationData SET PreApproveSurplus = @PreSurplus WHERE ApplicationID = @ApplicationID";
            using (var cmd = new SqlCommand(sql, conn, trans))
            {
                cmd.Parameters.AddWithValue("@PreSurplus", PreSurplus);
                cmd.Parameters.AddWithValue("@ApplicationID", appId);
                await cmd.ExecuteNonQueryAsync();
            }
        }

        private async Task CleanupFailedApplication(int appId, SqlConnection conn)
        {
            try
            {
                // Delete the main record. Cascading deletes in SQL usually handle the logs, 
                // but if not, you might need to delete from ApplicationProgressLog first.
                string sql = "DELETE FROM ApplicationData WHERE ApplicationID = @AppID";
                string sqlLog = "DELETE FROM ApplicationProgressLog WHERE ApplicationID = @AppID";

                using (var cmd = new SqlCommand(sqlLog, conn))
                {
                    cmd.Parameters.AddWithValue("@AppID", appId);
                    await cmd.ExecuteNonQueryAsync();
                }

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@AppID", appId);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            catch (Exception cleanupEx)
            {
                Console.WriteLine($"Critical Error: Failed to cleanup orphan application {appId}: {cleanupEx.Message}");
            }
        }

        private async Task DeclineApplication(int appId, string Reason, SqlConnection conn)
        {
            try
            {
                // Delete the main record. Cascading deletes in SQL usually handle the logs, 
                // but if not, you might need to delete from ApplicationProgressLog first. ApprovedDatetime reused as terminal datetime.
                string sql = "UPDATE       ApplicationData SET                Appr_Decl = N'D', Reason = @Reason, DeclineBy = 'System', ApprovedDatetime = GETDATE() WHERE        (ApplicationID = @AppID)";



                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@AppID", appId);
                    cmd.Parameters.AddWithValue("@Reason", Reason);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            catch (Exception cleanupEx)
            {
                Console.WriteLine($"Critical Error: Failed to cleanup orphan application {appId}: {cleanupEx.Message}");
            }
        }

        private static string GetDateOfBirthFromIdstring(string idNumber)
        {
            if (string.IsNullOrWhiteSpace(idNumber) || idNumber.Length != 13 || !long.TryParse(idNumber, out _))
            {
                // Invalid format for a standard SA ID
                return null;
            }

            // The date of birth is contained in the first 6 digits (YYMMDD)
            string dateString = idNumber.Substring(0, 6);

            // Try to parse the date. We use "yyMMdd" format and guess the century.
            // SA IDs typically use the current century for dates after the year 30 (to account for older citizens),
            // but since 1981-08-21 is before 2000, we expect it to be 19XX.
            // DateTimeStyles.AssumeLocal will handle the date, but Calendar.TwoDigitYearMax controls the century.
            // By default, C# handles two-digit years from Date.Now - 100 to Date.Now + 1.
            // This usually means any year >= 30 is 20th century. We use a custom setting for robustness.

            DateTime dob;

            // Use a culture that doesn't interfere with date format (like InvariantCulture)
            // and specify how to interpret the two-digit year.
            if (DateTime.TryParseExact(
                    dateString,
                    "yyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out dob))
            {
                // Handle the century explicitly based on standard SA ID conventions.
                // If the parsed year is greater than or equal to a cutoff (e.g., current year - 100),
                // the system assumes the current century. We correct it to 19XX if necessary.

                int currentYear = DateTime.Now.Year;
                int century = dob.Year > (currentYear % 100) ? 1900 : 2000;

                // An ID number date like '000101' can represent 2000-01-01 or 1900-01-01.
                // In SA IDs, a date representing a living person born in the 20th century (1900s)
                // will typically have a 2-digit year greater than the current 2-digit year (e.g., '81' > '25').

                // Let's use a simpler logic relying on .NET's ability to interpret 'yy' correctly
                // for the last 100 years, which is usually sufficient for ID parsing.
                // For the example 810821, .NET correctly interprets it as 1981.

                return dob.ToString("yyyyMMdd");
            }

            return null; // Parsing failed for any reason
        }

        public async Task<ServiceResponse<bool>> CancelApplicationAsync(int applicationId, string reason, string? category = null, string? userId = null)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // ApprovedDatetime is reused to store the cancel date and time
            const string sql = @"
        UPDATE [dbo].[ApplicationData]
        SET Appr_Decl = 'C',
            Reason = @Reason,
            DeclineCategory = ISNULL(@Category, DeclineCategory),
            ApprovedDatetime = GETDATE()
        WHERE ApplicationID = @ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ApplicationID", applicationId);
                        command.Parameters.AddWithValue("@Reason", (object)reason ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Category", (object)category ?? DBNull.Value);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? "Application cancelled successfully." : "Application not found or already updated.";

                        if (rowsAffected > 0)
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_CANCELLED",
                                "Application Cancelled",
                                "HeroHubRest",
                                applicationId,
                                user: userId,
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { reason }));
                        }

                        // Optional: Log the cancellation in the progress log
                        ApplicationProgressLogDto cancelLog = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationId,
                            StepName = "Application Cancelled",
                            StartDate = DateTime.Now,
                            Status = "Cancelled",
                            Notes = reason,
                            UserID = userId
                        };
                        await CreateProgressLogEntryAsync(cancelLog);
                    }
                }

                // Hook to cancel associated Amplifin mandates
                if (response.Success)
                {
                    try
                    {
                        using (var scope = _serviceProvider.CreateScope())
                        {
                            var amplifinService = scope.ServiceProvider.GetRequiredService<HeroHubRest.Interfaces.Amplifin.IAmplifinService>();
                            await amplifinService.CancelMandateByApplicationAsync(applicationId, userId);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log fallback error but don't fail the application cancellation
                        try
                        {
                            using (var conn = new SqlConnection(_db.ConnectionString()))
                            {
                                string logSql = "INSERT INTO Amplifin_Logs (LogDate, LogType, Content, ApplicationID) VALUES (GETDATE(), 'HookException', @Msg, @AppID)";
                                await conn.ExecuteAsync(logSql, new { Msg = "Exception during CancelApplicationAsync hook: " + ex.Message, AppID = (long)applicationId });
                            }
                        }
                        catch
                        {
                            // Silent fallback if logging fails
                        }
                    }
                }

                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"An error occurred while cancelling the application: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> DeclineApplicationAsync(int applicationId, string reason, string? category = null, string? secondaryReason = null, string? userId = null, string? declineBy = null)
        {
            var response = new ServiceResponse<bool>();

            // ApprovedDatetime is reused to store the decline date and time
            const string sql = @"
UPDATE [dbo].[ApplicationData]
SET Appr_Decl = 'D',
    Reason = @Reason,
    DeclineCategory = @Category,
    SecondaryReason = @SecondaryReason,
    DeclineBy = @DeclineBy,
    ApprovedDatetime = GETDATE()
WHERE ApplicationID = @ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ApplicationID", applicationId);
                        command.Parameters.AddWithValue("@Reason", (object)reason ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Category", (object)category ?? DBNull.Value);
                        command.Parameters.AddWithValue("@SecondaryReason", (object)secondaryReason ?? DBNull.Value);
                        command.Parameters.AddWithValue("@DeclineBy", (object)declineBy ?? DBNull.Value);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? "Application declined successfully." : "Application not found or already updated.";

                        if (rowsAffected > 0)
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_DECLINED",
                                "Application Declined",
                                "HeroHubRest",
                                applicationId,
                                user: userId ?? declineBy ?? "System",
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { reason, category, secondaryReason, declineBy }));
                        }

                        // Log the decline in the progress log
                        ApplicationProgressLogDto declineLog = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationId,
                            StepName = "Application Declined",
                            StartDate = DateTime.Now,
                            Status = "Declined",
                            Notes = $"{reason}{(string.IsNullOrWhiteSpace(secondaryReason) ? "" : $" | Secondary: {secondaryReason}")}",
                            UserID = userId
                        };
                        await CreateProgressLogEntryAsync(declineLog);
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"An error occurred while declining the application: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<List<dto_ApplicationReason>>> GetApplicationReasonsAsync(string? type = null)
        {
            var response = new ServiceResponse<List<dto_ApplicationReason>>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = @"
                        SELECT ReasonID, ReasonType, Category, ReasonText, RequiresComments, DisplayOrder, IsActive
                        FROM [dbo].[ApplicationReasons]
                        WHERE IsActive = 1
                          AND (@Type IS NULL OR ReasonType = @Type)
                        ORDER BY Category, DisplayOrder, ReasonText";

                    var reasons = (await connection.QueryAsync<dto_ApplicationReason>(sql, new { Type = type })).ToList();
                    response.Data = reasons;
                    response.Success = true;
                    response.Message = "Reasons retrieved successfully.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = new List<dto_ApplicationReason>();
                response.Message = $"Error retrieving application reasons: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<List<dto_ApplicationReason>>> GetAllApplicationReasonsAsync()
        {
            var response = new ServiceResponse<List<dto_ApplicationReason>>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = @"
                        SELECT ReasonID, ReasonType, Category, ReasonText, RequiresComments, DisplayOrder, IsActive
                        FROM [dbo].[ApplicationReasons]
                        ORDER BY ReasonType, Category, DisplayOrder, ReasonText";

                    var reasons = (await connection.QueryAsync<dto_ApplicationReason>(sql)).ToList();
                    response.Data = reasons;
                    response.Success = true;
                    response.Message = "All reasons retrieved successfully.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = new List<dto_ApplicationReason>();
                response.Message = $"Error retrieving application reasons: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> SaveApplicationReasonAsync(dto_ApplicationReason reason)
        {
            var response = new ServiceResponse<bool>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    if (reason.ReasonID > 0)
                    {
                        string sql = @"
                            UPDATE [dbo].[ApplicationReasons]
                            SET ReasonType = @ReasonType,
                                Category = @Category,
                                ReasonText = @ReasonText,
                                RequiresComments = @RequiresComments,
                                DisplayOrder = @DisplayOrder,
                                IsActive = @IsActive
                            WHERE ReasonID = @ReasonID";
                        int rows = await connection.ExecuteAsync(sql, reason);
                        response.Success = rows > 0;
                        response.Data = rows > 0;
                        response.Message = rows > 0 ? "Reason updated successfully." : "Reason not found.";
                    }
                    else
                    {
                        string sql = @"
                            INSERT INTO [dbo].[ApplicationReasons] (ReasonType, Category, ReasonText, RequiresComments, DisplayOrder, IsActive)
                            VALUES (@ReasonType, @Category, @ReasonText, @RequiresComments, @DisplayOrder, @IsActive)";
                        int rows = await connection.ExecuteAsync(sql, reason);
                        response.Success = rows > 0;
                        response.Data = rows > 0;
                        response.Message = rows > 0 ? "Reason created successfully." : "Failed to create reason.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"Error saving reason: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> ToggleApplicationReasonStatusAsync(int reasonId)
        {
            var response = new ServiceResponse<bool>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = @"
                        UPDATE [dbo].[ApplicationReasons]
                        SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END
                        WHERE ReasonID = @ReasonId";
                    int rows = await connection.ExecuteAsync(sql, new { ReasonId = reasonId });
                    response.Success = rows > 0;
                    response.Data = rows > 0;
                    response.Message = rows > 0 ? "Reason status updated." : "Reason not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"Error updating reason status: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeleteApplicationReasonAsync(int reasonId)
        {
            var response = new ServiceResponse<bool>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = @"DELETE FROM [dbo].[ApplicationReasons] WHERE ReasonID = @ReasonId";
                    int rows = await connection.ExecuteAsync(sql, new { ReasonId = reasonId });
                    response.Success = rows > 0;
                    response.Data = rows > 0;
                    response.Message = rows > 0 ? "Reason deleted." : "Reason not found.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"Error deleting reason: {ex.Message}";
            }
            return response;
        }

        public async Task<byte[]> GetApplicationExportCsvAsync()
        {
            //clsDatabase _db = new clsDatabase();
            var csvBuilder = new System.Text.StringBuilder();
            List<string> exportedIds = new List<string>();
            // 1. Define the SQL Query provided
            string sql = @"WITH RankedScores AS (
    SELECT 
        CR.ApplicationID, 
        CS.CC_ENQUIRY_ID, 
        CS.SCORE_TYPE, 
        CS.RISK_TYPE, 
        CS.SCORE, 
        CR.DateCreated,
        ROW_NUMBER() OVER (
            PARTITION BY CR.ApplicationID 
            ORDER BY CR.DateCreated DESC, CR.CC_ENQUIRY_ID DESC
        ) AS RowNum
    FROM CreditReport CR
    INNER JOIN CompuScores CS ON CR.CC_ENQUIRY_ID = CS.CC_ENQUIRY_ID
    WHERE CS.SCORE_TYPE = 'SRC'
),

-- NEW: Filter for the latest Authenticated mandate per application
LatestAuthenticatedMandate AS (
    SELECT 
        ApplicationID,
        RecordID,
        DateCreated,
        AuthenticationStatus,
        ROW_NUMBER() OVER (
            PARTITION BY ApplicationID 
            ORDER BY DateCreated DESC
        ) AS MandateRowNum
    FROM Amplifin_Mandates
    WHERE AuthenticationStatus = 'Authenticated'
)

SELECT distinct
    ad.ApplicationID AS entry_id, 
    ad.DateApplyed AS entry_date, 
    ad.Id_number AS rsa_id, 
    ad.Authno AS auth_no, 
    ad.Surname AS surname, 
    ad.Firstname1 AS firstname1, 
    ad.Secondname AS Firstname2, 
    ad.Thirdname AS Firstname3, 
    ad.EmployerName AS employer, 
    ad.EmployerOcupation AS occupation, 
    ad.Permanent_contract AS permanent_contract, 
    ISNULL(ad.EmployerHowLongYears, N'0') + 'YEARS' + ISNULL(ad.EmployerHowLongMonths, N'0') + 'MONTHS' AS months_employed, 
    'M' AS pay_weekly_monthly, 
    ad.DoM AS pay_date, 
    ar.VettedFinalSalary AS nett_salary_or_wage, 
    ad.BankName AS bank, 
    ad.Branch AS branch, 
    ad.AccountNo AS bank_account_no, 
    '1' AS bank_account_type, 
    ad.Date_of_birth AS date_of_birth, 
    ad.Owner_tenant AS owner_tenant, 
    ad.Address1 AS address1, 
    ad.Address2 AS address2, 
    ad.Suburb AS suburb, 
    ad.City AS city, 
    ad.Province AS province, 
    ad.Postcode AS postcode, 
    ad.Country AS country, 
    ad.FinalLoanAmount AS loan_amount, 
    ad.FinalTerm AS terms_months, 
    '' AS TermCode, 
    ad.Marital_status AS marital_status, 
    ad.CustomerEmail AS applicant_email, 
    ad.WhatsAppNo AS phone_home_number, 
    ad.Phone_cell AS phone_cell, 
    '' AS phone_alternative, 
    ad.Sex AS Gender, 
    ISNULL(CASE WHEN pw.Role = 'Consultant' THEN parent_data.DealerID ELSE ad.Dealer_code END, ad.Dealer_code) AS dealer_code, 
    CASE WHEN pw.Role IN ('Consultant', 'Dealer') THEN ad.Dealer_code ELSE '' END AS sales_person, 
    rs.SCORE AS sigma_score, 
    rs.DateCreated AS sigma_date, 
    am.RecordID AS promissory_id, 
    CASE 
        WHEN ad.MandateFequincy = '0' THEN 'W' 
        WHEN ad.PayFrequency = '2' THEN 'M' 
        WHEN ad.PayFrequency = '1' THEN 'E' 
    END AS pay_period, 
    ad.FDD AS first_deduction_date,
    ad.EmployerDepartment AS Dept,
    ad.Phone_work_number AS [WkHO Tel],
    ad.EmployerClockNo AS [Emp No],
    ad.EmployerAddress1 AS [Work Addr1],
    ad.EmployerAddress2 AS [Work Addr2],
    ad.EmployerAddress3 AS [Work Addr3],
    '' AS [Work Addr4],
    ad.EmployerPostCode AS [Work Pst Code],
    ad.Description1 AS [Item Desc 1],
    ad.Total1 AS [Amount 1],
    ad.Description2 AS [Item Desc 2],
    ad.Total2 AS [Amount 2],
    ad.Description3 AS [Item Desc 3],
    ad.Total3 AS [Amount 3],
    ad.SpouseName AS Spouse_Name,
    ad.SEmployerName1 AS Sp_Employer,
    ad.SpouseWorkNo AS [Sp Work Tel],
    ad.SpouseCell AS [Sp Cell],
    ad.RelitiveName1 AS [Relative 1 Name],
    ad.RelitiveRelationship1 AS [Relationship 1],
    ad.RelitiveHome1 AS [Rel Cell 1],
    ad.RelitiveName2 AS [Relative 2 Name],
    ad.RelitiveRelationship2 AS [Relationship 2],
    ad.RelitiveHome2 AS [Rel Cell 2]

FROM ApplicationData ad
INNER JOIN RankedScores rs ON ad.ApplicationID = rs.ApplicationID AND rs.RowNum = 1
INNER JOIN AffordabilityReport ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1 
-- Join to the new CTE to ensure we only get Authenticated records
INNER JOIN LatestAuthenticatedMandate am ON ad.ApplicationID = am.ApplicationID AND am.MandateRowNum = 1
LEFT JOIN dbo.PWords pw ON CAST(ad.Dealer_code AS VARCHAR(50)) IN (CAST(pw.ConsultentID AS VARCHAR(50)), CAST(pw.DealerID AS VARCHAR(50)), CAST(pw.RepID AS VARCHAR(50)))
OUTER APPLY (
    SELECT TOP 1 p_pw.DealerID 
    FROM dbo.UserHierarchy uh 
    INNER JOIN dbo.PWords p_pw ON uh.ParentID = p_pw.ID 
    WHERE uh.ChildID = pw.ID AND uh.IsActive = 1 
    ORDER BY uh.CreatedDate DESC
) parent_data
WHERE ad.Appr_Decl = N'A' 
  AND ad.Extract_Date IS NULL;";

            // 2. Execute and Build CSV
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var command = new SqlCommand(sql, connection))
                {
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        // A. Build Headers
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            csvBuilder.Append(reader.GetName(i));
                            if (i < reader.FieldCount - 1) csvBuilder.Append(",");
                        }
                        csvBuilder.AppendLine();

                        // B. Build Rows
                        while (await reader.ReadAsync())
                        {
                            if (!reader.IsDBNull(0))
                            {
                                exportedIds.Add(reader.GetValue(0).ToString());
                            }

                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string columnName = reader.GetName(i).ToLower();
                                object value = reader.GetValue(i);
                                string stringValue = "";

                                if (value == DBNull.Value || value == null)
                                {
                                    if (columnName == "permanent_contract")
                                    {
                                        if (value == "Employed ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“ Contract")
                                        { stringValue = "C"; }
                                        else if (value == "Employed ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Å“ Permanent")
                                        { stringValue = "P"; }
                                        else if (value == "Self-employed")
                                        { stringValue = "P"; }
                                        else if (value == "SASSA")
                                        { stringValue = "P"; }
                                        else if (value == "Retired")
                                        { stringValue = "P"; }
                                        else
                                        { stringValue = "P"; }
                                    }
                                    else
                                    {
                                        stringValue = "";
                                    }
                                    // Rule: Leave empty fields blank (No "NULL")
                                }
                                else
                                {
                                    // Rule: All dates must be yyyy/MM/dd
                                    if (value is DateTime dateVal)
                                    {

                                        stringValue = dateVal.ToString("yyyy/MM/dd");
                                    }
                                    else if (columnName == "entry_id" || columnName == "auth_no")
                                    {
                                        // Convert to Int64 (long) to strip decimals, then ToString
                                        stringValue = Convert.ToInt64(value).ToString();
                                    }
                                    else if (columnName == "bank_account_no")
                                    {
                                        stringValue = Convert.ToString(value).Trim();
                                    }
                                    // Rule: Monetary fields must have 2 decimal places (nett_salary_or_wage, loan_amount)
                                    else if (columnName == "nett_salary_or_wage" || columnName == "loan_amount" || value is decimal)
                                    {
                                        stringValue = Convert.ToDecimal(value).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                                    }
                                    // Special handling for AccountType (Source 3 in CSV comments implies needing '1' or '2')
                                    // If your DB has strings "Savings", this line keeps it as is. 
                                    // If logic is needed to convert "Savings" -> "1", add it here.
                                    else if (columnName == "permanent_contract")
                                    {
                                        if (value == "Employed - Contract")
                                        { stringValue = "C"; }
                                        else if (value == "Employed - Permanent")
                                        { stringValue = "P"; }
                                        else if (value == "Self-employed")
                                        { stringValue = "P"; }
                                        else if (value == "SASSA")
                                        { stringValue = "P"; }
                                        else if (value == "Retired")
                                        { stringValue = "P"; }
                                        else
                                        { stringValue = value.ToString().Trim(); }
                                    }
                                    else
                                    {
                                        stringValue = value.ToString().Trim();
                                    }
                                    if (value is DateTime first_deduction_date)
                                    {

                                        stringValue = first_deduction_date.ToString("yyyy/MM/dd");
                                    }
                                }

                                // Sanitize: If data contains a comma, wrap in quotes (CSV Standard)
                                if (stringValue.Contains(","))
                                {
                                    stringValue = $"\"{stringValue}\"";
                                }

                                csvBuilder.Append(stringValue);

                                if (i < reader.FieldCount - 1) csvBuilder.Append(",");
                            }
                            csvBuilder.AppendLine();
                        }
                    }
                }
                if (exportedIds.Count > 0)
                {
                    // Join IDs into a string like "101, 102, 103"
                    string idList = string.Join(",", exportedIds);

                    string updateSql = $@"UPDATE ApplicationData 
                                  SET Extract_Date = GETDATE() 
                                  WHERE ApplicationID IN ({idList})";

                    using (var updateCommand = new SqlCommand(updateSql, connection))
                    {
                        await updateCommand.ExecuteNonQueryAsync();
                    }
                }
            }

            // 3. Return Bytes
            return System.Text.Encoding.ASCII.GetBytes(csvBuilder.ToString());
        }

        public async Task<byte[]> GetApplicationExportCsvLegacyAsync()
        {
            var csvBuilder = new System.Text.StringBuilder();
            List<string> exportedIds = new List<string>();
            string sql = @"WITH RankedScores AS (
    SELECT 
        CR.ApplicationID, 
        CS.CC_ENQUIRY_ID, 
        CS.SCORE_TYPE, 
        CS.RISK_TYPE, 
        CS.SCORE, 
        CR.DateCreated,
        ROW_NUMBER() OVER (
            PARTITION BY CR.ApplicationID 
            ORDER BY CR.DateCreated DESC, CR.CC_ENQUIRY_ID DESC
        ) AS RowNum
    FROM CreditReport CR
    INNER JOIN CompuScores CS ON CR.CC_ENQUIRY_ID = CS.CC_ENQUIRY_ID
    WHERE CS.SCORE_TYPE = 'SRC'
),

LatestAuthenticatedMandate AS (
    SELECT 
        ApplicationID,
        RecordID,
        DateCreated,
        AuthenticationStatus,
        ROW_NUMBER() OVER (
            PARTITION BY ApplicationID 
            ORDER BY DateCreated DESC
        ) AS MandateRowNum
    FROM Amplifin_Mandates
    WHERE AuthenticationStatus = 'Authenticated'
)

SELECT DISTINCT
    ad.ApplicationID AS entry_id, 
    ad.DateApplyed AS entry_date, 
    ad.Id_number AS rsa_id, 
    ad.Authno AS auth_no, 
    ad.Surname AS surname, 
    ad.Firstname1 AS firstname1, 
    ad.Secondname AS Firstname2, 
    ad.Thirdname AS Firstname3, 
    ad.EmployerName AS employer, 
    ad.EmployerOcupation AS occupation, 
    ad.Permanent_contract AS permanent_contract, 
    ISNULL(ad.EmployerHowLongYears, N'0') + 'YEARS' + ISNULL(ad.EmployerHowLongMonths, N'0') + 'MONTHS' AS months_employed, 
    'M' AS pay_weekly_monthly, 
    ad.DoM AS pay_date, 
    ar.VettedFinalSalary AS nett_salary_or_wage, 
    ad.BankName AS bank, 
    ad.Branch AS branch, 
    ad.AccountNo AS bank_account_no, 
    '1' AS bank_account_type, 
    ad.Date_of_birth AS date_of_birth, 
    ad.Owner_tenant AS owner_tenant, 
    ad.Address1 AS address1, 
    ad.Address2 AS address2, 
    ad.Suburb AS suburb, 
    ad.City AS city, 
    ad.Province AS province, 
    ad.Postcode AS postcode, 
    ad.Country AS country, 
    ad.FinalLoanAmount AS loan_amount, 
    ad.FinalTerm AS terms_months, 
    '' AS TermCode, 
    ad.Marital_status AS marital_status, 
    ad.CustomerEmail AS applicant_email, 
    ad.WhatsAppNo AS phone_home_number, 
    ad.Phone_cell AS phone_cell, 
    '' AS phone_alternative, 
    ad.Sex AS Gender, 
    ISNULL(CASE WHEN pw.Role = 'Consultant' THEN parent_data.DealerID ELSE ad.Dealer_code END, ad.Dealer_code) AS dealer_code, 
    CASE WHEN pw.Role IN ('Consultant', 'Dealer') THEN ad.Dealer_code ELSE '' END AS sales_person, 
    rs.SCORE AS sigma_score, 
    rs.DateCreated AS sigma_date, 
    am.RecordID AS promissory_id, 
    CASE 
        WHEN ad.MandateFequincy = '0' THEN 'W' 
        WHEN ad.PayFrequency = '2' THEN 'M' 
        WHEN ad.PayFrequency = '1' THEN 'E' 
    END AS pay_period, 
    ad.FDD AS first_deduction_date,
    ad.EmployerDepartment AS Dept,
    ad.Phone_work_number AS [WkHO Tel],
    ad.EmployerClockNo AS [Emp No],
    ad.EmployerAddress1 AS [Work Addr1],
    ad.EmployerAddress2 AS [Work Addr2],
    ad.EmployerAddress3 AS [Work Addr3],
    '' AS [Work Addr4],
    ad.EmployerPostCode AS [Work Pst Code],
    ad.Description1 AS [Item Desc 1],
    ad.Total1 AS [Amount 1],
    ad.Description2 AS [Item Desc 2],
    ad.Total2 AS [Amount 2],
    ad.Description3 AS [Item Desc 3],
    ad.Total3 AS [Amount 3],
    ad.SpouseName AS Spouse_Name,
    ad.SEmployerName1 AS Sp_Employer,
    ad.SpouseWorkNo AS [Sp Work Tel],
    ad.SpouseCell AS [Sp Cell],
    ad.RelitiveName1 AS [Relative 1 Name],
    ad.RelitiveRelationship1 AS [Relationship 1],
    ad.RelitiveHome1 AS [Rel Cell 1],
    ad.RelitiveName2 AS [Relative 2 Name],
    ad.RelitiveRelationship2 AS [Relationship 2],
    ad.RelitiveHome2 AS [Rel Cell 2]

FROM ApplicationData ad
INNER JOIN RankedScores rs ON ad.ApplicationID = rs.ApplicationID AND rs.RowNum = 1
INNER JOIN AffordabilityReport ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1 
INNER JOIN LatestAuthenticatedMandate am ON ad.ApplicationID = am.ApplicationID AND am.MandateRowNum = 1
LEFT JOIN dbo.PWords pw ON CAST(ad.Dealer_code AS VARCHAR(50)) IN (CAST(pw.ConsultentID AS VARCHAR(50)), CAST(pw.DealerID AS VARCHAR(50)), CAST(pw.RepID AS VARCHAR(50)))
OUTER APPLY (
    SELECT TOP 1 p_pw.DealerID 
    FROM dbo.UserHierarchy uh 
    INNER JOIN dbo.PWords p_pw ON uh.ParentID = p_pw.ID 
    WHERE uh.ChildID = pw.ID AND uh.IsActive = 1 
    ORDER BY uh.CreatedDate DESC
) parent_data
WHERE ad.Appr_Decl = N'A' 
  AND ad.Extract_Date IS NULL
ORDER BY ad.DateApplyed DESC;";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var command = new SqlCommand(sql, connection))
                {
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        int firstDeductionDateIndex = -1;
                        int deptIndex = -1;
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            if (reader.GetName(i).Equals("first_deduction_date", StringComparison.OrdinalIgnoreCase))
                            {
                                firstDeductionDateIndex = i;
                            }
                            if (reader.GetName(i).Equals("Dept", StringComparison.OrdinalIgnoreCase))
                            {
                                deptIndex = i;
                            }
                        }

                        if (firstDeductionDateIndex == -1 || deptIndex == -1)
                        {
                            firstDeductionDateIndex = 43;
                            deptIndex = 44;
                        }

                        // A. Build Headers
                        for (int i = 0; i <= firstDeductionDateIndex; i++)
                        {
                            csvBuilder.Append(reader.GetName(i));
                            if (i < firstDeductionDateIndex) csvBuilder.Append("|");
                        }
                        csvBuilder.AppendLine();

                        csvBuilder.Append(reader.GetName(0)).Append("|");
                        for (int i = deptIndex; i < reader.FieldCount; i++)
                        {
                            csvBuilder.Append(reader.GetName(i));
                            if (i < reader.FieldCount - 1) csvBuilder.Append("|");
                        }
                        csvBuilder.AppendLine();

                        // B. Build Rows
                        while (await reader.ReadAsync())
                        {
                            if (!reader.IsDBNull(0))
                            {
                                exportedIds.Add(reader.GetValue(0).ToString());
                            }

                            string FormatValue(string columnName, object value)
                            {
                                string stringValue = "";

                                if (value == DBNull.Value || value == null)
                                {
                                    if (columnName == "permanent_contract")
                                    {
                                        if (value as string == "Employed - Contract")
                                        { stringValue = "C"; }
                                        else if (value as string == "Employed - Permanent")
                                        { stringValue = "P"; }
                                        else if (value as string == "Self-employed")
                                        { stringValue = "P"; }
                                        else if (value as string == "SASSA")
                                        { stringValue = "P"; }
                                        else if (value as string == "Retired")
                                        { stringValue = "P"; }
                                        else
                                        { stringValue = "P"; }
                                    }
                                    else
                                    {
                                        stringValue = "";
                                    }
                                }
                                else
                                {
                                    if (value is DateTime dateVal)
                                    {
                                        stringValue = dateVal.ToString("yyyy/MM/dd");
                                    }
                                    else if (columnName == "entry_id" || columnName == "auth_no")
                                    {
                                        stringValue = Convert.ToInt64(value).ToString();
                                    }
                                    else if (columnName == "bank_account_no")
                                    {
                                        stringValue = Convert.ToString(value).Trim();
                                    }
                                    else if (columnName == "nett_salary_or_wage" || columnName == "loan_amount" || value is decimal)
                                    {
                                        stringValue = Convert.ToDecimal(value).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                                    }
                                    else if (columnName == "permanent_contract")
                                    {
                                        if (value.ToString() == "Employed - Contract")
                                        { stringValue = "C"; }
                                        else if (value.ToString() == "Employed - Permanent")
                                        { stringValue = "P"; }
                                        else if (value.ToString() == "Self-employed")
                                        { stringValue = "P"; }
                                        else if (value.ToString() == "SASSA")
                                        { stringValue = "P"; }
                                        else if (value.ToString() == "Retired")
                                        { stringValue = "P"; }
                                        else
                                        { stringValue = value.ToString().Trim(); }
                                    }
                                    else
                                    {
                                        stringValue = value.ToString().Trim();
                                    }
                                    if (value is DateTime first_deduction_date)
                                    {
                                        stringValue = first_deduction_date.ToString("yyyy/MM/dd");
                                    }
                                }

                                if (stringValue.Contains(","))
                                {
                                    stringValue = $"\"{stringValue}\"";
                                }

                                return stringValue;
                            }

                            // Data Line 1
                            for (int i = 0; i <= firstDeductionDateIndex; i++)
                            {
                                csvBuilder.Append(FormatValue(reader.GetName(i).ToLower(), reader.GetValue(i)));
                                if (i < firstDeductionDateIndex) csvBuilder.Append("|");
                            }
                            csvBuilder.AppendLine();

                            // Data Line 2
                            csvBuilder.Append(FormatValue(reader.GetName(0).ToLower(), reader.GetValue(0))).Append("|");
                            for (int i = deptIndex; i < reader.FieldCount; i++)
                            {
                                csvBuilder.Append(FormatValue(reader.GetName(i).ToLower(), reader.GetValue(i)));
                                if (i < reader.FieldCount - 1) csvBuilder.Append("|");
                            }
                            csvBuilder.AppendLine();
                        }
                    }
                }
                if (exportedIds.Count > 0)
                {
                    string idList = string.Join(",", exportedIds);

                    string updateSql = $@"UPDATE ApplicationData 
                                  SET Extract_Date = GETDATE() 
                                  WHERE ApplicationID IN ({idList})";

                    using (var updateCommand = new SqlCommand(updateSql, connection))
                    {
                        await updateCommand.ExecuteNonQueryAsync();
                    }
                }
            }

            return System.Text.Encoding.ASCII.GetBytes(csvBuilder.ToString());
        }

        private string FormatWhatsAppMessage(string templateMsg, List<mod_TemplateParameters> parameters)
        {
            if (string.IsNullOrEmpty(templateMsg)) return "";
            string formatted = templateMsg;
            if (parameters != null)
            {
                foreach (var param in parameters)
                {
                    if (param != null && !string.IsNullOrEmpty(param.Id))
                    {
                        formatted = formatted.Replace($"{{{{{param.Id}}}}}", param.Description ?? "");
                    }
                }
            }
            return formatted;
        }

        public async Task<ServiceResponse<string>> SendApplicationNotification(string ApplicationID, string TemplateName, string CellNo, bool Button, string Par1, string? Par2, string? Par3, string? Par4)
        {
            string baseUrl = _configuration["AppSettings:BaseURL"].TrimEnd('/');

            using (var conn = new SqlConnection(_db.ConnectionString()))
            {
                string tempSql = @"SELECT        Name, Subject, EmailMsg, WhatsAppMsg, WordDocName AS WordDoc, FromAddress, PDFName, MetaTemplate, MetaParameters, SMSTemplate, SMSParameters, Signature, FromUserName, FromPassword
FROM            MailingListTemplates WHERE Name = @Name";
                var template = await conn.QueryFirstOrDefaultAsync<MailingList>(tempSql, new { Name = TemplateName });

                string appSQL = @"SELECT        *
FROM            ApplicationData WHERE Name = @ApplicationID";
                var AppData = await GetApplicationDetailsAsync(Convert.ToInt32(ApplicationID));



                if (template == null) return new ServiceResponse<string> { Data = "No Templete Found", Message = "", Success = false }; // Template not found

                string contactNo = "";
                // 3. Determine Phone Number (HomeTel logic: If HomeTel exists use it, else Cell)
                if (Par4 != null)
                {
                    contactNo = CellNo;

                }
                else
                {
                    contactNo = AppData.Phone_cell;
                }

                //contactNo = "27824474251";


                // Sanitize Number for API (Must be 27...)
                if (!string.IsNullOrEmpty(contactNo))
                {
                    contactNo = contactNo.Replace(" ", "").Replace("-", "");
                    if (contactNo.StartsWith("0")) contactNo = "27" + contactNo.Substring(1);
                }
                string shortGuid = Guid.NewGuid().ToString("N").Substring(0, 6);
                string shortGuid2 = "";
                if (Button == true)
                {
                    string AppGuid = "";
                    if (Par4 != null)
                    {

                    }
                    else
                    {
                        var createGuidlink = new
                        {

                            ApplicationId = ApplicationID,
                            expiryDate = DateTime.Now.AddDays(3)

                        };
                        AppGuid = await SendHeroHub("ApplicationAccessTokens", createGuidlink);
                    }





                    string DestURL = "";
                    if (TemplateName == "HUB APP Deal Approved" || TemplateName == "HUB APP Deal Approved Detailed")
                    {
                        DestURL = $"{baseUrl}/my-documents/{AppGuid}";
                    }
                    else if (TemplateName == "HUB APP quick check approved")
                    {
                        DestURL = $"{baseUrl}/accept-installment-Token/{AppGuid}";
                    }
                    else if (TemplateName == "HH Revised Loan Offer")
                    {
                        // Note: I cleaned up your double 'HH Revised Loan Offer' logic here
                        DestURL = $"{baseUrl}/accept-final-installment/Token/{AppGuid}";
                    }
                    else if (TemplateName == "HUB APP remote sign")
                    {
                        DestURL = $"{baseUrl}/loan-application-Additional-Token/{AppGuid}";
                    }
                    else if (TemplateName == "HUB APP Signature received")
                    {
                        DestURL = $"{baseUrl}/my-documents/{AppGuid}";
                    }
                    else if (TemplateName == "HUB APP Create Password")
                    {
                        DestURL = $"{baseUrl}/account/reset-password/{Par4}";
                    }
                    else if (TemplateName == "HUB APP Idle reminder")
                    {
                        DestURL = $"{baseUrl}/Application-notes/Auto/{AppGuid}";
                        string DestURL2 = $"{baseUrl}/cancel-application/{AppGuid}";
                        shortGuid2 = Guid.NewGuid().ToString("N").Substring(0, 6);
                        var crShortLink2 = new
                        {
                            ShortCode = shortGuid2,
                            DestinationUrl = DestURL2
                        };
                        await SendWizardRest("CreateShortLink", crShortLink2);
                    }

                    //if (TemplateName == "DocuSign Agreement")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/FileDownloads/" + AppGuid;
                    //}
                    //if (TemplateName == "HUB APP quick check approved")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/accept-installment-Token/" + AppGuid;
                    //}
                    //else if (TemplateName == "HH Revised Loan Offer")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/accept-final-installment/Token/" + AppGuid;
                    //}
                    //else if (TemplateName == "HH Revised Loan Offer")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/my-documents/" + AppGuid;
                    //}
                    //else if (TemplateName == "HUB APP remote sign")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/loan-application-Additional-Token/" + AppGuid;
                    //}

                    var crShortLink = new
                    {
                        ShortCode = shortGuid,
                        DestinationUrl = DestURL

                    };

                    await SendWizardRest("CreateShortLink", crShortLink);
                }

                // 4. Prepare Message Content (Replace Placeholders)
                string waMsg = template.WhatsAppMsg ?? "";
                if (!string.IsNullOrEmpty(template.MetaTemplate))
                {
                    string metaBodySql = "SELECT Body FROM MetaTemplates WHERE Name = @MetaTemplateName";
                    string metaBody = await conn.QueryFirstOrDefaultAsync<string>(metaBodySql, new { MetaTemplateName = template.MetaTemplate });
                    if (!string.IsNullOrEmpty(metaBody))
                    {
                        waMsg = metaBody;
                    }
                }
                string emailMsg = template.EMailMsg ?? "";
                string emailSubj = template.Subject ?? "";

                // Perform replacements
                //waMsg = ReplacePlaceholders(waMsg, item);
                //emailMsg = ReplacePlaceholders(emailMsg, item);
                //emailSubj = ReplacePlaceholders(emailSubj, item);

                // 5. Send WhatsApp
                if (!string.IsNullOrEmpty(contactNo))
                {
                    // Based on cls_SendBatches logic, check if it's a Meta Template or Text
                    // For simplicity, using the QuickMetaMessage endpoint
                    List<mod_TemplateParameters> _msgPar = new List<mod_TemplateParameters>();
                    if (TemplateName == "HUB APP quick check approved")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.PreApproveSurplus.ToString();
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = ApplicationID;
                        _msgPar.Add(_tpar3);

                    }
                    if (TemplateName == "HUB APP quick check decline")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.Reason;
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = DateTime.Now.AddMonths(3).ToString("dd-MM-yyyy");
                        _msgPar.Add(_tpar3);

                    }
                    else if (TemplateName == "HUB APP Inital Offer Accepted")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.AgreedLoanAmount.ToString();
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = AppData.AgreedTerm.ToString();
                        _msgPar.Add(_tpar3);

                        mod_TemplateParameters _tpar4 = new mod_TemplateParameters();
                        _tpar4.Id = "4";
                        _tpar4.Description = AppData.AgreedInstallment.ToString();
                        _msgPar.Add(_tpar4);
                    }
                    else if (TemplateName == "HH Revised Loan Offer")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);


                    }
                    else if (TemplateName == "HUB APP Employment Verified")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);


                    }
                    else if (TemplateName == "HUB APP Deal Approved" || TemplateName == "HUB APP Deal Approved Detailed")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.FinalLoanAmount.ToString();
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = AppData.FinalTerm.ToString();
                        _msgPar.Add(_tpar3);

                        mod_TemplateParameters _tpar4 = new mod_TemplateParameters();
                        _tpar4.Id = "4";
                        _tpar4.Description = AppData.FinalInstallment.ToString();
                        _msgPar.Add(_tpar4);

                    }
                    else if (TemplateName == "HUB APP Employment Verified")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);
                    }
                    else if (TemplateName == "HUB APP remote sign")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);
                    }
                    else if (TemplateName == "HUB APP Signature received")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);
                    }
                    else if (TemplateName == "HUB APP Revised Offer Accepted")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.FinalLoanAmount.ToString();
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = AppData.FinalTerm.ToString();
                        _msgPar.Add(_tpar3);

                        mod_TemplateParameters _tpar4 = new mod_TemplateParameters();
                        _tpar4.Id = "4";
                        _tpar4.Description = AppData.FinalInstallment.ToString();
                        _msgPar.Add(_tpar4);
                    }
                    else if (TemplateName == "HUB APP Deal Cancelled Idle")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);


                    }
                    else if (TemplateName == "HUB APP Idle reminder")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);


                    }


                    //mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                    //_tpar2.Id = "2";
                    //_tpar2.Description = DateTime.Now.ToString("dd/MM/yyyy");
                    //_msgPar.Add(_tpar2);
                    //mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                    //_tpar3.Id = "3";
                    //_tpar3.Description = Par2;
                    //_msgPar.Add(_tpar3);



                    // Note: If you use variables in your Meta template ({{1}}, {{2}}), you must populate ParameterJson instead of Msg.
                    string formattedMsg = FormatWhatsAppMessage(waMsg, _msgPar);
                    if (!string.IsNullOrEmpty(ApplicationID))
                    {
                        formattedMsg += $" (Application ID: {ApplicationID})";
                    }

                    // Note: If you use variables in your Meta template ({{1}}, {{2}}), you must populate ParameterJson instead of Msg.
                    // I am defaulting to sending the text for now.
                    if (Button == true)
                    {
                        var waPayload = new
                        {
                            CellNo = contactNo,
                            Url = "",
                            TemplateName = template.MetaTemplate, // Assuming the Meta template name matches
                            Type = "Button",
                            SendBy = "NewApplication",
                            ParameterJson = waMsg, // If template params are needed, they go here or in ParameterJson
                            HeaderJson = "[]",
                            FileName = shortGuid,
                            FileName2 = string.IsNullOrEmpty(shortGuid2) ? null : shortGuid2,
                            Json = JsonConvert.SerializeObject(_msgPar,
                                 Newtonsoft.Json.Formatting.None,
                                 new JsonSerializerSettings
                                 {
                                     NullValueHandling = NullValueHandling.Ignore
                                 }), // If your template has params, you need to build this JSON list
                            Msg = formattedMsg
                        };
                        await SendWizardRest("PostMetaButtonTemplate", waPayload);
                    }
                    else
                    {
                        var waPayload = new
                        {
                            ToNumber = contactNo,
                            Template = template.MetaTemplate, // Assuming the Meta template name matches
                            Type = "TEXT",
                            SendBy = "NewApplication",
                            Msg = formattedMsg, // If template params are needed, they go here or in ParameterJson
                            HeaderJson = "[]",
                            FileName = "Test",
                            ParameterJson = JsonConvert.SerializeObject(_msgPar,
                                 Newtonsoft.Json.Formatting.None,
                                 new JsonSerializerSettings
                                 {
                                     NullValueHandling = NullValueHandling.Ignore
                                 }) // If your template has params, you need to build this JSON list
                        };
                        await SendWizardRest("PostQuickMetaMessage", waPayload);
                    }


                    // 6. Send SMS (Fallback/Additional)
                    // Fetch SMS Template content if needed, or use the one from the MailingList logic
                    Templates _smsTemplate = await LoadSelectedTempSMS(template.SMSTemplate);
                    string smsMsg = _smsTemplate.Msg; // Often similar, or query MsgTemplates table using template.SMSTemplate
                    DateTime actionDate = DateTime.Now;
                    if (TemplateName == "HUB APP quick check approved")
                    {
                        smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{LoanAmount}", AppData.PreApproveSurplus.ToString());
                        smsMsg = smsMsg.Replace("{ApplicationNo}", ApplicationID);
                    }
                  
                    if (TemplateName == "HUB APP quick check decline")
                    {

                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{Reason}", AppData.Reason);
                        smsMsg = smsMsg.Replace("{Date}", DateTime.Now.AddMonths(3).ToString("dd-MM-yyyy"));
                    }
                    else if (TemplateName == "HUB APP Inital Offer Accepted")
                    {
                        smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{LoanAmount}", AppData.AgreedLoanAmount.ToString());
                        smsMsg = smsMsg.Replace("{Term}", AppData.AgreedTerm.ToString());
                        smsMsg = smsMsg.Replace("{Instalment}", AppData.AgreedInstallment.ToString());
                        smsMsg = smsMsg.Replace("{ApplicationNo}", ApplicationID);
                    }
                    else if (TemplateName == "HUB APP Revised Offer Accepted")
                    {
                        smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{LoanAmount}", AppData.FinalLoanAmount.ToString());
                        smsMsg = smsMsg.Replace("{Term}", AppData.FinalTerm.ToString());
                        smsMsg = smsMsg.Replace("{Instalment}", AppData.FinalInstallment.ToString());
                        smsMsg = smsMsg.Replace("{ApplicationNo}", ApplicationID);
                    }
                    else if (TemplateName == "HH Revised Loan Offer")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Deal Declined consultant")
                    {
                        smsMsg = smsMsg.Replace("{{2}}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{3}}", AppData.Phone_cell);
                        smsMsg = smsMsg.Replace("{Reason}", AppData.Reason);
                        smsMsg = smsMsg.Replace("{{1}}", ApplicationID);
                    }
                    else if (TemplateName == "HUB APP Employment Verified")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Deal Approved" || TemplateName == "HUB APP Deal Approved Detailed")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{{2}}", AppData.FinalLoanAmount.ToString());
                        smsMsg = smsMsg.Replace("{{3}}", AppData.FinalTerm.ToString());
                        smsMsg = smsMsg.Replace("{{4}}", AppData.FinalInstallment.ToString());
                        smsMsg = smsMsg.Replace("{LoanAmount}", AppData.PreApproveSurplus.ToString());
                        smsMsg = smsMsg.Replace("{ApplicationNo}", ApplicationID);
                    }
                    else if (TemplateName == "HUB APP Employment Verified")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }

                    else if (TemplateName == "HUB APP remote sign")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Create Password")
                    {
                        smsMsg = smsMsg.Replace("{Name}", Par1);
                        smsMsg = smsMsg.Replace("{Cell No}", CellNo);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }

                    else if (TemplateName == "HUB APP Signature received")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Deal Cancelled Idle")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Idle reminder")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{{2}}", shortGuid2);
                    }


                    var smsPayload = new
                    {
                        to = contactNo,
                        body = smsMsg,
                        SendBy = "NewApplication",
                        ConversationID = "",
                        MsgType = "text",
                        SendAsSMS = "True",
                        Pc = "Yes"
                    };
                    await SendWizardRest("PostQuickMessage", smsPayload);
                }
            }

            return new ServiceResponse<string> { Data = "Notifications Sent", Message = "", Success = true };
        }

        public async Task<ServiceResponse<string>> SendApplicationNotificationConsultent(string ApplicationID, string TemplateName, string CellNo, bool Button, string Par1, string? Par2, string? Par3, string? Par4)
        {
            string baseUrl = _configuration["AppSettings:BaseURL"].TrimEnd('/');

            using (var conn = new SqlConnection(_db.ConnectionString()))
            {
                string tempSql = @"SELECT        Name, Subject, EmailMsg, WhatsAppMsg, WordDocName AS WordDoc, FromAddress, PDFName, MetaTemplate, MetaParameters, SMSTemplate, SMSParameters, Signature, FromUserName, FromPassword
FROM            MailingListTemplates WHERE Name = @TemplateName";
                var template = await conn.QueryFirstOrDefaultAsync<MailingList>(tempSql, new { TemplateName = TemplateName });

                string appSQL = @"SELECT        *
FROM            ApplicationData WHERE Name = @ApplicationID";
                var AppData = await GetApplicationDetailsAsync(Convert.ToInt32(ApplicationID));

                string ConsultentSQL = @"SELECT   PWords.PName, PWords.CellNo
FROM            ApplicationData INNER JOIN
                         PWords ON ApplicationData.CreatedByUserID = PWords.ID
                         where ApplicationID = @ApplicationID";
                var ConsultentData = await conn.QueryFirstOrDefaultAsync<ConsultentDetails_DTO>(ConsultentSQL, new { ApplicationID = ApplicationID });

                string UserSQL = @"SELECT        ID, PName, CellNo
FROM            PWords
WHERE        (CellNo = @CellNo)";
                var UserData = await conn.QueryFirstOrDefaultAsync<User_DTO>(UserSQL, new { CellNo = CellNo });

                if (template == null) return new ServiceResponse<string> { Data = "No Templete Found", Message = "", Success = false }; // Template not found

                string contactNo = "";
                // 3. Determine Phone Number (HomeTel logic: If HomeTel exists use it, else Cell)
                if (Par4 != null)
                {
                    contactNo = CellNo;

                }
                else
                {
                    contactNo = ConsultentData.CellNo;
                }

                //contactNo = "27824474251";


                // Sanitize Number for API (Must be 27...)
                if (!string.IsNullOrEmpty(contactNo))
                {
                    contactNo = contactNo.Replace(" ", "").Replace("-", "");
                    if (contactNo.StartsWith("0")) contactNo = "27" + contactNo.Substring(1);
                }
                string shortGuid = Guid.NewGuid().ToString("N").Substring(0, 6);
                string shortGuid2 = "";
                if (Button == true)
                {
                    string AppGuid = "";
                    if (Par4 != null)
                    {

                    }
                    else
                    {
                        var createGuidlink = new
                        {

                            ApplicationId = ApplicationID,
                            expiryDate = DateTime.Now.AddDays(3)

                        };
                        AppGuid = await SendHeroHub("ApplicationAccessTokens", createGuidlink);
                    }





                    string DestURL = "";
                    if (TemplateName == "HUB APP Deal Approved" || TemplateName == "HUB APP Deal Approved Detailed")
                    {
                        DestURL = $"{baseUrl}/my-documents/{AppGuid}";
                    }
                    else if (TemplateName == "HUB APP quick check approved")
                    {
                        DestURL = $"{baseUrl}/accept-installment-Token/{AppGuid}";
                    }
                    else if (TemplateName == "HH Revised Loan Offer")
                    {
                        // Note: I cleaned up your double 'HH Revised Loan Offer' logic here
                        DestURL = $"{baseUrl}/accept-final-installment/Token/{AppGuid}";
                    }
                    else if (TemplateName == "HUB APP remote sign" || TemplateName == "HUB APP tuti sign" || TemplateName == "HUB APP Idle reminder")
                    {
                        DestURL = $"{baseUrl}/loan-application-Additional-Token/{AppGuid}";
                        if (TemplateName == "HUB APP Idle reminder")
                        {
                            DestURL = $"{baseUrl}/Application-notes/Auto/{AppGuid}";
                            string DestURL2 = $"{baseUrl}/cancel-application/{AppGuid}";
                            shortGuid2 = Guid.NewGuid().ToString("N").Substring(0, 6);
                            var crShortLink2 = new
                            {
                                ShortCode = shortGuid2,
                                DestinationUrl = DestURL2
                            };
                            await SendWizardRest("CreateShortLink", crShortLink2);
                        }
                    }
                    else if (TemplateName == "HUB APP Signature received")
                    {
                        DestURL = $"{baseUrl}/my-documents/{AppGuid}";
                    }
                    else if (TemplateName == "HUB APP Create Password")
                    {
                        DestURL = $"{baseUrl}/account/reset-password/{Par4}";
                    }

                    //if (TemplateName == "DocuSign Agreement")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/FileDownloads/" + AppGuid;
                    //}
                    //if (TemplateName == "HUB APP quick check approved")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/accept-installment-Token/" + AppGuid;
                    //}
                    //else if (TemplateName == "HH Revised Loan Offer")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/accept-final-installment/Token/" + AppGuid;
                    //}
                    //else if (TemplateName == "HH Revised Loan Offer")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/my-documents/" + AppGuid;
                    //}
                    //else if (TemplateName == "HUB APP remote sign")
                    //{
                    //    DestURL = @"https://herohub.challenorfinance.co.za/loan-application-Additional-Token/" + AppGuid;
                    //}

                    var crShortLink = new
                    {
                        ShortCode = shortGuid,
                        DestinationUrl = DestURL

                    };

                    await SendWizardRest("CreateShortLink", crShortLink);
                }

                // 4. Prepare Message Content (Replace Placeholders)
                string waMsg = template.WhatsAppMsg ?? "";
                if (!string.IsNullOrEmpty(template.MetaTemplate))
                {
                    string metaBodySql = "SELECT Body FROM MetaTemplates WHERE Name = @MetaTemplateName";
                    string metaBody = await conn.QueryFirstOrDefaultAsync<string>(metaBodySql, new { MetaTemplateName = template.MetaTemplate });
                    if (!string.IsNullOrEmpty(metaBody))
                    {
                        waMsg = metaBody;
                    }
                }
                string emailMsg = template.EMailMsg ?? "";
                string emailSubj = template.Subject ?? "";

                // Perform replacements
                //waMsg = ReplacePlaceholders(waMsg, item);
                //emailMsg = ReplacePlaceholders(emailMsg, item);
                //emailSubj = ReplacePlaceholders(emailSubj, item);

                // 5. Send WhatsApp
                if (!string.IsNullOrEmpty(contactNo))
                {
                    // Based on cls_SendBatches logic, check if it's a Meta Template or Text
                    // For simplicity, using the QuickMetaMessage endpoint
                    List<mod_TemplateParameters> _msgPar = new List<mod_TemplateParameters>();
                    if (TemplateName == "HUB APP quick check approved" || TemplateName == "HUB APP tuti sign")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.PreApproveSurplus.ToString();
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = ApplicationID;
                        _msgPar.Add(_tpar3);

                    }
                    if (TemplateName == "HUB APP quick check decline")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.Reason;
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = DateTime.Now.AddMonths(3).ToString("dd-MM-yyyy");
                        _msgPar.Add(_tpar3);

                    }
                    else if (TemplateName == "HUB APP Inital Offer Accepted")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.AgreedLoanAmount.ToString();
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = AppData.AgreedTerm.ToString();
                        _msgPar.Add(_tpar3);

                        mod_TemplateParameters _tpar4 = new mod_TemplateParameters();
                        _tpar4.Id = "4";
                        _tpar4.Description = AppData.AgreedInstallment.ToString();
                        _msgPar.Add(_tpar4);
                    }
                    else if (TemplateName == "HH Revised Loan Offer")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);


                    }
                    else if (TemplateName == "HUB APP Employment Verified")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);


                    }
                    else if (TemplateName == "HUB APP Deal Approved" || TemplateName == "HUB APP Deal Approved Detailed")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);
                    }
                    else if (TemplateName == "HUB APP Employment Verified")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);
                    }
                    else if (TemplateName == "HUB APP remote sign")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);
                    }
                    else if (TemplateName == "HUB APP Signature received")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);
                    }
                    else if (TemplateName == "HUB APP Deal Declined consultant")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = ConsultentData.PName;
                        _msgPar.Add(_tpar1);
                    }
                    else if (TemplateName == "HUB APP Revised Offer Accepted")
                    {
                        mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                        _tpar1.Id = "1";
                        _tpar1.Description = AppData.Firstname1;
                        _msgPar.Add(_tpar1);

                        mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                        _tpar2.Id = "2";
                        _tpar2.Description = AppData.FinalLoanAmount.ToString();
                        _msgPar.Add(_tpar2);

                        mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                        _tpar3.Id = "3";
                        _tpar3.Description = AppData.FinalTerm.ToString();
                        _msgPar.Add(_tpar3);

                        mod_TemplateParameters _tpar4 = new mod_TemplateParameters();
                        _tpar4.Id = "4";
                        _tpar4.Description = AppData.FinalInstallment.ToString();
                        _msgPar.Add(_tpar4);
                    }


                    //mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                    //_tpar2.Id = "2";
                    //_tpar2.Description = DateTime.Now.ToString("dd/MM/yyyy");
                    //_msgPar.Add(_tpar2);
                    //mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                    //_tpar3.Id = "3";
                    //_tpar3.Description = Par2;
                    //_msgPar.Add(_tpar3);



                    // Note: If you use variables in your Meta template ({{1}}, {{2}}), you must populate ParameterJson instead of Msg.
                    string formattedMsg = FormatWhatsAppMessage(waMsg, _msgPar);
                    if (!string.IsNullOrEmpty(ApplicationID))
                    {
                        formattedMsg += $" (Application ID: {ApplicationID})";
                    }

                    // Note: If you use variables in your Meta template ({{1}}, {{2}}), you must populate ParameterJson instead of Msg.
                    // I am defaulting to sending the text for now.
                    if (Button == true)
                    {
                        var waPayload = new
                        {
                            CellNo = contactNo,
                            Url = "",
                            TemplateName = template.MetaTemplate, // Assuming the Meta template name matches
                            Type = "Button",
                            SendBy = "NewApplication",
                            ParameterJson = waMsg, // If template params are needed, they go here or in ParameterJson
                            HeaderJson = "[]",
                            FileName = shortGuid,
                            FileName2 = string.IsNullOrEmpty(shortGuid2) ? null : shortGuid2,
                            Json = JsonConvert.SerializeObject(_msgPar,
                                 Newtonsoft.Json.Formatting.None,
                                 new JsonSerializerSettings
                                 {
                                     NullValueHandling = NullValueHandling.Ignore
                                 }), // If your template has params, you need to build this JSON list
                            Msg = formattedMsg
                        };
                        await SendWizardRest("PostMetaButtonTemplate", waPayload);
                    }
                    else
                    {
                        var waPayload = new
                        {
                            ToNumber = contactNo,
                            Template = template.MetaTemplate, // Assuming the Meta template name matches
                            Type = "TEXT",
                            SendBy = "NewApplication",
                            Msg = formattedMsg, // If template params are needed, they go here or in ParameterJson
                            HeaderJson = "[]",
                            FileName = "Test",
                            ParameterJson = JsonConvert.SerializeObject(_msgPar,
                                 Newtonsoft.Json.Formatting.None,
                                 new JsonSerializerSettings
                                 {
                                     NullValueHandling = NullValueHandling.Ignore
                                 }) // If your template has params, you need to build this JSON list
                        };
                        await SendWizardRest("PostQuickMetaMessage", waPayload);
                    }


                    // 6. Send SMS (Fallback/Additional)
                    // Fetch SMS Template content if needed, or use the one from the MailingList logic
                    Templates _smsTemplate = await LoadSelectedTempSMS(template.SMSTemplate);
                    string smsMsg = _smsTemplate.Msg; // Often similar, or query MsgTemplates table using template.SMSTemplate
                    DateTime actionDate = DateTime.Now;
                    if (TemplateName == "HUB APP quick check approved" || TemplateName == "HUB APP tuti sign")
                    {
                        smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{LoanAmount}", AppData.PreApproveSurplus.ToString());
                        smsMsg = smsMsg.Replace("{ApplicationNo}", ApplicationID);
                        smsMsg = smsMsg.Replace("{Application No}", ApplicationID);
                        smsMsg = smsMsg.Replace("{Account ID}", ApplicationID);
                    }
                    if (TemplateName == "HUB APP quick check decline")
                    {

                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{Reason}", AppData.Reason);
                        smsMsg = smsMsg.Replace("{Date}", DateTime.Now.AddMonths(3).ToString("dd-MM-yyyy"));
                    }
                    else if (TemplateName == "HUB APP Inital Offer Accepted")
                    {
                        smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{LoanAmount}", AppData.AgreedLoanAmount.ToString());
                        smsMsg = smsMsg.Replace("{Term}", AppData.AgreedTerm.ToString());
                        smsMsg = smsMsg.Replace("{Instalment}", AppData.AgreedInstallment.ToString());
                        smsMsg = smsMsg.Replace("{ApplicationNo}", ApplicationID);
                    }
                    else if (TemplateName == "HUB APP Revised Offer Accepted")
                    {
                        smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{LoanAmount}", AppData.FinalLoanAmount.ToString());
                        smsMsg = smsMsg.Replace("{Term}", AppData.FinalTerm.ToString());
                        smsMsg = smsMsg.Replace("{Instalment}", AppData.FinalInstallment.ToString());
                        smsMsg = smsMsg.Replace("{ApplicationNo}", ApplicationID);
                    }
                    else if (TemplateName == "HH Revised Loan Offer")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Employment Verified")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Deal Approved" || TemplateName == "HUB APP Deal Approved Detailed")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Employment Verified")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }

                    else if (TemplateName == "HUB APP remote sign")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Create Password")
                    {
                        smsMsg = smsMsg.Replace("{Name}", Par1);
                        smsMsg = smsMsg.Replace("{Cell No}", CellNo);
                        smsMsg = smsMsg.Replace("{Account ID}", UserData.ID);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }

                    else if (TemplateName == "HUB APP Signature received")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", shortGuid);
                    }
                    else if (TemplateName == "HUB APP Deal Declined consultant")
                    {
                        smsMsg = smsMsg.Replace("{First Name}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{1}}", ApplicationID);
                        smsMsg = smsMsg.Replace("{{2}}", AppData.Firstname1);
                        smsMsg = smsMsg.Replace("{{3}}", AppData.Phone_cell);
                        smsMsg = smsMsg.Replace("{{Reason}}", AppData.Reason);
                    }


                    var smsPayload = new
                    {
                        to = contactNo,
                        body = smsMsg,
                        SendBy = "NewApplication",
                        ConversationID = "",
                        MsgType = "text",
                        SendAsSMS = "True",
                        Pc = "Yes"
                    };
                    await SendWizardRest("PostQuickMessage", smsPayload);
                }
            }

            return new ServiceResponse<string> { Data = "Notifications Sent", Message = "", Success = true };
        }

        private async Task<Templates> LoadSelectedTempSMS(string Selectedtemplate)
        {


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
SELECT        Name, msg
FROM            MsgTemplates
WHERE        (Name = '" + Selectedtemplate + @"')


";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }



            List<Templates> userList = new List<Templates>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Templates users = new Templates();
                users.Name = dt.Rows[i]["Name"].ToString();
                users.Msg = dt.Rows[i]["Msg"].ToString();

                userList.Add(users);


            }
            return userList[0];

        }


        private async Task<bool> SendWizardRest(string endpoint, object payload)
        {

            try
            {
                string output = JsonConvert.SerializeObject(payload,
                    Newtonsoft.Json.Formatting.None,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                var options = new RestClientOptions($"https://smswizardrest.challenorfinance.co.za/{endpoint}");
                var client = new RestClient(options);
                var request = new RestRequest("", Method.Post);
                request.AddHeader("accept", "application/json");
                request.AddJsonBody(output, false);

                var response = await client.ExecuteAsync(request);
                return response.IsSuccessful;
            }
            catch
            {
                return false;
            }
        }

        private async Task<string> SendHeroHub(string endpoint, object payload)
        {
            try
            {
                string baseUrl = _configuration["AppSettings:BaseRestURL"].TrimEnd('/');
                string output = JsonConvert.SerializeObject(payload,
                    Newtonsoft.Json.Formatting.None,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                var options = new RestClientOptions($"{baseUrl}/{endpoint}");
                var client = new RestClient(options);
                var request = new RestRequest("", Method.Post);
                request.AddHeader("accept", "application/json");

                request.AddJsonBody(output, false);

                var response = await client.ExecuteAsync(request);
                var result = JsonConvert.DeserializeObject<ApplicationAccessToken>(response.Content);
                return result.Token.ToString();
            }
            catch
            {
                return "";
            }
        }

        public async Task<ServiceResponse<bool>> UpdateCustomerConfirmationFinalsAsync(AdditionalInfoFormDto applicationDetails)
        {
            decimal interestRate = 0m;
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                interestRate = await connection.QueryFirstOrDefaultAsync<decimal>(
                    "SELECT ISNULL(IntrestRate, 0) FROM dbo.ApplicationData WHERE ApplicationID = @ApplicationID",
                    new { ApplicationID = applicationDetails.ApplicationID }
                );
            }

            decimal dealTotalValue = SharedModels.Classes.LoanCalculator.GetDealTotalValue(
                applicationDetails.FinalLoanAmount.GetValueOrDefault(),
                interestRate,
                Convert.ToInt32(applicationDetails.FinalTerm.GetValueOrDefault()),
                applicationDetails.FinalInstallment.GetValueOrDefault()
            );

            // 5. Logic to save new Finals and move old ones to CC columns
            string sql = @"UPDATE [dbo].[ApplicationData] SET 
                    CCFinalInstallment = FinalInstallment, 
                    CCFinalTerms = FinalTerm, 
                    CCFinalAmount = FinalLoanAmount,
                    FinalInstallment = @FinalInstallment,
                    FinalTerm = @FinalTerm,
                    FinalLoanAmount = @FinalLoanAmount,
                    DealTotalValue = @DealTotalValue
                    WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                var parameters = new
                {
                    ApplicationID = applicationDetails.ApplicationID,
                    FinalInstallment = applicationDetails.FinalInstallment,
                    FinalTerm = applicationDetails.FinalTerm,
                    FinalLoanAmount = applicationDetails.FinalLoanAmount,
                    DealTotalValue = dealTotalValue
                };

                await connection.OpenAsync();
                int rowsAffected = await connection.ExecuteAsync(sql, parameters);

                if (rowsAffected > 0)
                {
                    SharedModels.Classes.SystemEventLogger.Log(
                        "APP_CUSTOMER_CONFIRMED",
                        "Customer Confirmation Finals Updated",
                        "HeroHubRest",
                        applicationDetails.ApplicationID,
                        user: "Customer",
                        details: Newtonsoft.Json.JsonConvert.SerializeObject(new { applicationDetails.FinalLoanAmount, applicationDetails.FinalInstallment, applicationDetails.FinalTerm }));
                }

                return new ServiceResponse<bool>
                {
                    Data = rowsAffected > 0,
                    Success = rowsAffected > 0,
                    Message = rowsAffected > 0 ? "Finals updated and archived successfully." : "Update failed."
                };
            }
        }

        public async Task<ServiceResponse<bool>> ReinstateApplicationAsync(int applicationId, decimal additionalIncome, string notes, string? userId = null)
        {
            var response = new ServiceResponse<bool>();

            // 1. Update the application record to reset status and update income. ApprovedDatetime is reset to NULL.
            const string sql = @"
        UPDATE [dbo].[ApplicationData]
        SET Appr_Decl = NULL, 
            Reason = NULL,
            AdditionalIncome = @AdditionalIncome,
            EmploymentNotes = ISNULL(EmploymentNotes, '') + @Notes,
            MonthEnd = NULL,
            ApprovedDatetime = NULL,
            ReinstatedDatetime = GETDATE()
        WHERE ApplicationID = @ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    int rowsAffected = await connection.ExecuteAsync(sql, new
                    {
                        ApplicationID = applicationId,
                        AdditionalIncome = additionalIncome,
                        Notes = $"\n[Reinstate {DateTime.Now}]: {notes}"
                    });

                    if (rowsAffected > 0)
                    {
                        // 2. Log the reinstatement in the progress log
                        ApplicationProgressLogDto logEntry = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationId,
                            StepName = "Application Reinstated",
                            StartDate = DateTime.Now,
                            Status = "Inprogress",
                            Notes = $"Reinstated with R{additionalIncome} additional income. {notes}",
                            UserID = userId
                        };
                        await CreateProgressLogEntryAsync(logEntry);

                        response.Success = true;
                        response.Data = true;
                        response.Message = "Application reinstated successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Application not found.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error during reinstatement: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> AutomateReinstateApplicationAsync(int applicationId, decimal additionalIncome, string notes, string? userId = null)
        {
            var response = new ServiceResponse<bool>();
            var _ruleService = _serviceProvider.GetRequiredService<IRulesDataService>();

            string? previousDeclineReason = await GetPreviousDeclineReasonAsync(applicationId);

            var reinstateInit = await ReinstateApplicationAsync(applicationId, additionalIncome, notes, userId);
            if (!reinstateInit.Success)
            {
                response.Success = false;
                response.Message = "Failed to initialize reinstatement: " + reinstateInit.Message;
                return response;
            }

            try
            {
                var preCheckResult = await _ruleService.ProcessApplicationAsync(applicationId, "Pre-Credit Check");
                if (preCheckResult.Outcome == "Decline")
                {
                    response.Success = false;
                    response.Message = preCheckResult.Reason;
                    return response;
                }

                DateTime? latestReportDate = null;
                const string reportSql = @"
                    SELECT TOP 1 DateCreated 
                    FROM CreditReport 
                    WHERE ApplicationID = @ApplicationID 
                    ORDER BY DateCreated DESC";

                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    latestReportDate = await connection.QueryFirstOrDefaultAsync<DateTime?>(reportSql, new { ApplicationID = applicationId });
                }

                bool isReportValid = latestReportDate.HasValue && (DateTime.Now - latestReportDate.Value).TotalDays < 7;
                
                await CreateProgressLogEntryAsync(new ApplicationProgressLogDto
                {
                    ApplicationID = applicationId,
                    StepName = "Credit Report Check",
                    StartDate = DateTime.Now,
                    Status = "Inprogress",
                    Notes = isReportValid 
                        ? $"Reused existing credit report from {latestReportDate.Value:yyyy/MM/dd HH:mm} (under 7 days old)."
                        : "Latest credit report was outdated or missing. Pulling a new credit report."
                });

                if (!isReportValid)
                {
                    var pullResult = await RequestNewCreditReport(applicationId.ToString(), userId);
                    if (pullResult == null || !pullResult.Success)
                    {
                        response.Success = false;
                        response.Message = "Failed to pull new credit report: " + (pullResult?.Message ?? "Unknown error");
                        return response;
                    }
                }

                var scorecardResult = await _ruleService.ProcessApplicationAsync(applicationId, "Scorecard Lookup");
                if (scorecardResult.Outcome == "Decline")
                {
                    response.Success = false;
                    response.Message = scorecardResult.Reason;
                    return response;
                }

                var finalRuleResult = await _ruleService.ProcessApplicationAsync(applicationId, "Credit Bureau (Full)");
                if (finalRuleResult.Outcome == "Decline")
                {
                    response.Success = false;
                    response.Message = finalRuleResult.Reason;
                    return response;
                }

                AdditionalInfoFormDto appDetails = await GetApplicationDetailsAsync(applicationId);
                
                CreditCheckRequest _creditCheck = new CreditCheckRequest
                {
                    ApplicationID = applicationId.ToString(),
                    EmploymentType = appDetails.Permanent_contract,
                    NetIncome = Convert.ToDecimal(appDetails.Nettsalary ?? 0) + Convert.ToDecimal(appDetails.AdditionalIncome ?? "0"),
                    Rent = Convert.ToDecimal(appDetails.RentAmount ?? 0),
                    ExistingDebtInstalments = await GetAllExperianExpensysAsync(applicationId.ToString()),
                    LivingExpenses = CalculateAffordability(Convert.ToDecimal(appDetails.Nettsalary ?? 0) + Convert.ToDecimal(appDetails.AdditionalIncome ?? "0")),
                    CreditScore = await GetCreditScoreAsync(applicationId.ToString()),
                    RequestType = "PreCheck"
                };

                ServiceResponse<CreditCheckResponse> creditCheckResult = await _creditCalculationInterface.CalculateCreditLimitAsync(_creditCheck);
                
                bool isCalculatorZeroOrUnqualified = creditCheckResult == null 
                                                    || creditCheckResult.Data == null 
                                                    || !creditCheckResult.Data.IsQualified 
                                                    || creditCheckResult.Data.MaxLoanAmountCap <= 0;

                if (isCalculatorZeroOrUnqualified)
                {
                    string declineReason = "Over Commited";
                    await DeclineApplicationAsync(applicationId, declineReason, userId);
                    response.Success = false;
                    response.Message = declineReason;
                    return response;
                }

                await CreateProgressLogEntryAsync(new ApplicationProgressLogDto
                {
                    ApplicationID = applicationId,
                    StepName = "Automated Reinstatement Completed",
                    StartDate = DateTime.Now,
                    Status = "Completed",
                    Notes = "Application successfully reinstated and cleared all automated checks."
                });

                response.Success = true;
                response.Data = true;
                response.Message = "Application reinstated and approved successfully.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = "Error during automated reinstatement: " + ex.Message;
            }

            return response;
        }

        private async Task<string?> GetPreviousDeclineReasonAsync(int applicationId)
        {
            string sqlLog = @"
                SELECT TOP 1 Notes 
                FROM ApplicationProgressLog 
                WHERE ApplicationID = @ApplicationID 
                  AND (Status = 'Declined' OR Status = 'Decline' OR StepName = 'Application Declined')
                  AND StartDate < (
                      SELECT ISNULL(MAX(StartDate), '1900-01-01') 
                      FROM ApplicationProgressLog 
                      WHERE ApplicationID = @ApplicationID 
                        AND StepName = 'Application Reinstated'
                  )
                ORDER BY StartDate DESC";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                string? logReason = await connection.QueryFirstOrDefaultAsync<string>(sqlLog, new { ApplicationID = applicationId });
                
                if (!string.IsNullOrEmpty(logReason))
                {
                    return logReason;
                }

                string sqlCurrent = "SELECT Appr_Decl, Reason FROM ApplicationData WHERE ApplicationID = @ApplicationID";
                var current = await connection.QueryFirstOrDefaultAsync(sqlCurrent, new { ApplicationID = applicationId });
                if (current != null && current.Appr_Decl == "D" && !string.IsNullOrEmpty(current.Reason))
                {
                    return current.Reason;
                }
            }
            return null;
        }

        private bool IsSameDeclineReason(string previousReason, string newReason)
        {
            if (string.IsNullOrEmpty(previousReason) || string.IsNullOrEmpty(newReason))
                return false;

            string cleanPrev = previousReason.Trim().ToLowerInvariant();
            string cleanNew = newReason.Trim().ToLowerInvariant();

            if (cleanPrev == cleanNew)
                return true;

            if (cleanPrev.Contains(cleanNew) || cleanNew.Contains(cleanPrev))
                return true;

            string Normalize(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            return Normalize(cleanPrev) == Normalize(cleanNew);
        }

        public async Task<ServiceResponse<bool>> ChangeDealerCodeAsync(int applicationId, string NewDealerCode)
        {
            var response = new ServiceResponse<bool>();

            // 1. Update the application record to reset status and update income
            const string sql = @"UPDATE [dbo].[ApplicationData]
        SET Dealer_code = @DealerCode
        WHERE ApplicationID = @ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    int rowsAffected = await connection.ExecuteAsync(sql, new
                    {
                        ApplicationID = applicationId,
                        DealerCode = NewDealerCode
                    });

                    if (rowsAffected > 0)
                    {
                        // 2. Log the reinstatement in the progress log
                        ApplicationProgressLogDto logEntry = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationId,
                            StepName = "Application Dealer Code Changed",
                            StartDate = DateTime.Now,
                            Status = "Inprogress",
                            Notes = $"Dealer Code Changed"
                        };
                        await CreateProgressLogEntryAsync(logEntry);

                        response.Success = true;
                        response.Data = true;
                        response.Message = "Application Dealer Code Changed successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Application not found.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error during Dealer Code Change: {ex.Message}";
                return response;
            }
        }
        public async Task<ServiceResponse<bool>> SubmitRegistrationRequestAsync(NewUserProfileDto request)
        {
            var response = new ServiceResponse<bool>();
            try
            {
                // 1. Format the email body for the office staff
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("<h2>New HeroHub Registration Request</h2>");
                sb.AppendLine("<p>A user has submitted a request to register an account. Please verify the details below:</p>");
                sb.AppendLine("<hr/>");
                sb.AppendLine($"<p><b>Name:</b> {request.PName}</p>");
                sb.AppendLine($"<p><b>Email:</b> {request.Email}</p>");
                sb.AppendLine($"<p><b>Cell No:</b> {request.CellNo}</p>");
                sb.AppendLine("<br/>");
                sb.AppendLine("<h3>Affiliation IDs provided:</h3>");
                sb.AppendLine($"<p><b>Rep ID:</b> {(!string.IsNullOrEmpty(request.RepID) ? request.RepID : "N/A")}</p>");
                sb.AppendLine($"<p><b>Dealer ID:</b> {(!string.IsNullOrEmpty(request.DealerID) ? request.DealerID : "N/A")}</p>");
                sb.AppendLine($"<p><b>Consultant ID:</b> {(!string.IsNullOrEmpty(request.ConsultentID) ? request.ConsultentID : "N/A")}</p>");
                sb.AppendLine("<hr/>");
                sb.AppendLine("<p><i>This is an automated request from the HeroHub Registration Portal.</i></p>");
                sb.AppendLine("<img src=\"\"cid:image1\"\"/>");

                // 2. Send the Email
                // Note: Using hardcoded office details or pulling from configuration
                EMail emailSvc = new EMail();
                string officeEmail = "debbiet@challenorfinance.co.za"; // Update to your actual office email

                await emailSvc.SendMailAsync(
                    To: officeEmail,
                    Subject: $"Registration Request: {request.PName}",
                    MSG: sb.ToString(),
                    Fromaddress: "applications@challenorfinance.co.za",
                    FromUsername: "applications@challenorfinance.co.za", // Use your SMTP credentials
                    FromPassword: "W0rd4@pp$2day"
                );
                officeEmail = "gharvey@challenorfinance.co.za";
                //officeEmail = "carel@evolve-ss.co.za";
                await emailSvc.SendMailAsync(
                   To: officeEmail,
                   Subject: $"Registration Request: {request.PName}",
                   MSG: sb.ToString(),
                   Fromaddress: "billing@challenorfinance.co.za",
                   FromUsername: "billing@challenorfinance.co.za", // Use your SMTP credentials
                   FromPassword: "B!lling1"
               );

                response.Success = true;
                response.Data = true;
                response.Message = "Registration request sent successfully.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Failed to send registration request: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> ResetApplicationSignaturesAsync(int applicationId)
        {
            var response = new ServiceResponse<bool>();

            // The specific query requested to clear both Customer and Spouse signatures
            const string sql = @"
        UPDATE [dbo].[ApplicationData]
        SET CustomerSig = NULL, 
            SpouseSig = NULL, 
            CustomerSigDate = NULL, 
            SpouseSigDate = NULL
        WHERE ApplicationID = @ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    int rowsAffected = await connection.ExecuteAsync(sql, new { ApplicationID = applicationId });

                    if (rowsAffected > 0)
                    {
                        // Optional: Log this action in the progress log
                        await CreateLogTx(applicationId, "Signatures Reset", "Inprogress", "Signatures cleared by user request", null, connection, null);

                        SharedModels.Classes.SystemEventLogger.Log(
                            "APP_SIGNATURES_RESET",
                            "Signatures Reset",
                            "HeroHubRest",
                            applicationId);

                        response.Success = true;
                        response.Data = true;
                        response.Message = "Signatures reset successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Application not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error resetting signatures: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> IncludeSpouseAsync(int applicationId)
        {
            var response = new ServiceResponse<bool>();

            const string sql = @"
        UPDATE [dbo].[ApplicationData]
        SET includeSpouse = 1, 
            DataCapturedDate = NULL
        WHERE ApplicationID = @ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    int rowsAffected = await connection.ExecuteAsync(sql, new { ApplicationID = applicationId });

                    if (rowsAffected > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Spouse included and data captured date cleared successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Application not found or no changes made.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error including spouse: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> IsRepeatCustomerAsync(int applicationId)
        {
            var response = new ServiceResponse<bool>();

            // Logic: Check if the ID_number from the current application exists in the legacy 'data' table
            const string sql = @"
        SELECT CASE WHEN MAX(data.Acc) IS NULL THEN 0 ELSE 1 END AS IsRepeat
        FROM ApplicationData 
        LEFT OUTER JOIN data ON ApplicationData.Id_number = data.ID_No
        WHERE ApplicationData.ApplicationID = @ApplicationId
        GROUP BY ApplicationData.ApplicationID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    // ExecuteScalar is efficient here as we only need the single bit/int result
                    var result = await connection.ExecuteScalarAsync<int>(sql, new { ApplicationId = applicationId });

                    response.Data = result == 1;
                    response.Success = true;
                    response.Message = response.Data ? "Repeat customer identified." : "New customer.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error checking repeat status: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> PostLoanAgreementAuditAsync(LoanAgreementAuditDto auditDto)
        {
            var response = new ServiceResponse<bool>();

            const string checkSql = @"
                SELECT TOP 1 [Amount], [Term], [Installment], [UpdateType], [UserID], [ClientGuid]
                FROM [dbo].[LoanAgreementAudit]
                WHERE [ApplicationID] = @ApplicationId
                ORDER BY [UpdateDateTime] DESC, [AuditID] DESC";

            const string insertSql = @"
                INSERT INTO [dbo].[LoanAgreementAudit] 
                ([ApplicationID], [Amount], [Term], [Installment], [UpdateType], [UpdateDateTime], [UserID], [ClientGuid])
                VALUES 
                (@ApplicationId, @Amount, @Term, @Installment, @UpdateType, GETDATE(), @UserID, @ClientGuid)";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    var lastRecord = await connection.QueryFirstOrDefaultAsync<LoanAgreementAuditDto>(checkSql, new { ApplicationId = auditDto.ApplicationId });

                    if (lastRecord != null)
                    {
                        bool isDuplicate = 
                            lastRecord.Amount == auditDto.Amount &&
                            lastRecord.Term == auditDto.Term &&
                            lastRecord.Installment == auditDto.Installment &&
                            lastRecord.UpdateType == auditDto.UpdateType &&
                            lastRecord.UserID == auditDto.UserID &&
                            lastRecord.ClientGuid == auditDto.ClientGuid;

                        if (isDuplicate)
                        {
                            response.Success = true;
                            response.Data = true;
                            response.Message = "Duplicate audit log ignored.";
                            return response;
                        }
                    }

                    int rowsAffected = await connection.ExecuteAsync(insertSql, auditDto);
                    response.Success = rowsAffected > 0;
                    response.Data = response.Success;
                    response.Message = response.Success ? "Audit log created successfully." : "Failed to create audit log.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating audit log: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<List<LoanAgreementAuditDto>>> GetLoanAgreementAuditsAsync(int applicationId)
        {
            var response = new ServiceResponse<List<LoanAgreementAuditDto>>();
            const string sql = @"
                SELECT [AuditID], [ApplicationID] as ApplicationId, [Amount], [Term], [Installment], [UpdateType], [UpdateDateTime], [UserID], [ClientGuid]
                FROM [dbo].[LoanAgreementAudit]
                WHERE [ApplicationID] = @ApplicationId
                ORDER BY [UpdateDateTime] DESC, [AuditID] DESC";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var audits = await connection.QueryAsync<LoanAgreementAuditDto>(sql, new { ApplicationId = applicationId });
                    response.Data = audits.ToList();
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving loan agreement audits: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> CreateDebiCheckMandateAuditLogAsync(int applicationId, string? userId)
        {
            var response = new ServiceResponse<bool>();

            const string sqlApp = @"
                SELECT TOP 1 FinalLoanAmount, FinalTerm, FinalInstallment, AgreedLoanAmount, AgreedTerm, AgreedInstallment 
                FROM [dbo].[ApplicationData] 
                WHERE ApplicationID = @AppID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var app = await connection.QueryFirstOrDefaultAsync<dynamic>(sqlApp, new { AppID = applicationId });

                    if (app == null)
                    {
                        return new ServiceResponse<bool> { Success = false, Message = "Application not found." };
                    }

                    decimal? amount = app.FinalLoanAmount ?? app.AgreedLoanAmount;
                    int? term = app.FinalTerm ?? app.AgreedTerm;
                    decimal? installment = app.FinalInstallment ?? app.AgreedInstallment;

                    var auditDto = new LoanAgreementAuditDto
                    {
                        ApplicationId = applicationId,
                        Amount = amount,
                        Term = term,
                        Installment = installment ?? 0,
                        UpdateType = "Debicheck mandate",
                        UserID = userId ?? "System"
                    };

                    return await PostLoanAgreementAuditAsync(auditDto);
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating debicheck audit log: {ex.Message}";
            }

            return response;
        }

        private async Task CreateFinalApprovalAuditLogAsync(int applicationId, IDbConnection connection)
        {
            // 1. Fetch current loan details from ApplicationData
            string appSql = "SELECT FinalLoanAmount, FinalTerm, FinalInstallment, AgreedLoanAmount, AgreedInstallment, AgreedTerm FROM ApplicationData WHERE ApplicationID = @AppID";
            var app = await connection.QueryFirstOrDefaultAsync<dynamic>(appSql, new { AppID = applicationId });
            if (app == null) return;

            decimal amount = app.FinalLoanAmount ?? app.AgreedLoanAmount ?? 0m;
            int term = app.FinalTerm ?? app.AgreedTerm ?? 0;
            decimal installment = app.FinalInstallment ?? app.AgreedInstallment ?? 0m;

            // 2. Fetch list of approver names
            string approversSql = @"
                SELECT DISTINCT pw.PName 
                FROM ApplicationApprovals aa 
                INNER JOIN PWords pw ON aa.UserID = pw.ID 
                WHERE aa.ApplicationID = @AppID";
            var approvers = await connection.QueryAsync<string>(approversSql, new { AppID = applicationId });
            string approverNames = string.Join(", ", approvers);

            // 3. Create LoanAgreementAudit record
            var auditDto = new LoanAgreementAuditDto
            {
                ApplicationId = applicationId,
                Amount = amount,
                Term = term,
                Installment = installment,
                UpdateType = "Final APPROVED deal",
                UserID = string.IsNullOrEmpty(approverNames) ? "System" : approverNames
            };

            await PostLoanAgreementAuditAsync(auditDto);
        }

        public async Task<IEnumerable<HeroHubApplicationGridDto>> GetReassignableApplicationsAsync(string userId)
        {
            const string sql = @"WITH NormalizedPWords AS (
    SELECT 
        ID, 
        PName, 
        CellNo,
        Contact,
        Role,
        ConsultentID, 
        DealerID,      
        RepID,         
        ISNULL(IsSubRep, 0) AS IsSubRep,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode
    FROM dbo.PWords
),

-- 2. Recursive check for security (Find all children of the logged-in user)
RecursiveUserHierarchy AS (
    SELECT ID AS UserID, Role, 1 AS Level
    FROM NormalizedPWords
    WHERE ID = @UserID

    UNION ALL

    SELECT uh.ChildID, child.Role, ruh.Level + 1
    FROM dbo.UserHierarchy uh
    INNER JOIN RecursiveUserHierarchy ruh ON uh.ParentID = ruh.UserID
    INNER JOIN NormalizedPWords child ON uh.ChildID = child.ID
),

-- 3. Build the upward path (To find Managers/Reps for every user)
UserHierarchyPaths AS (
    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, ISNULL(IsSubRep, 0) AS IsSubRep, 0 AS Level
    FROM NormalizedPWords
    
    UNION ALL
    
    SELECT uhp.StartUserID, parent.ID, parent.Role, ISNULL(parent.IsSubRep, 0), uhp.Level + 1
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),

-- 4. Flatten the hierarchy map
HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS FoundRepID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS FoundDealerID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
),

-- 5. Sub-aggregates for performance
UnreadNotificationCounts AS (
    SELECT n.ApplicationId, COUNT(n.NotificationId) AS UnreadCount
    FROM Notifications n
    WHERE n.IsRead = 0 AND [Platform] = 'Wizard'
    GROUP BY n.ApplicationId
),

-- NEW CTE: Get only the most recent mandate per application
LatestMandate AS (
    SELECT 
        ApplicationID, 
        AuthenticationStatus, 
        DateCreated,
        ROW_NUMBER() OVER (PARTITION BY ApplicationID ORDER BY CASE WHEN AuthenticationStatus IN ('Authenticated', 'AUTHENTICATED') THEN 1 ELSE 2 END, DateCreated DESC) as rn
    FROM Amplifin_Mandates
)

-- MAIN SELECT
SELECT 
    ad.ApplicationID,
    ad.AuthNo as Authno,
    ad.Dealer_code AS ConsultantID,

    -- Creator Info
    ad.Dealer_code AS CreatorCode,
    startingUser.PName AS CreatorName,
    startingUser.CellNo AS CreatorPhone,
    startingUser.Contact AS CreatorContact,

    -- Hierarchical Manager Info
    hm.FoundRepID AS SalesRepID, 
    repInfo.PName AS RepName,
    repInfo.CellNo AS RepPhone,
    repInfo.RepID,

    hm.FoundDealerID AS DealerID,
    dealerInfo.PName AS DealerName,
    dealerInfo.CellNo AS DealerPhone,
    dealerInfo.DealerID,

    -- Application Details
    ad.Firstname1 + ' ' + ad.Surname AS ClientName,
    ad.DateApplyed,
    ad.DealTotalValue,
    ad.Appr_Decl,
    ad.AgreedInstallment,
    ad.FinalInstallment,
    CASE WHEN ad.CustomerSig IS NULL OR ad.CustomerSigDate IS NULL THEN 'False' ELSE 'True' END AS CustomerSig,
    
    ISNULL(unc.UnreadCount, 0) AS UnreadNotificationCount,
    CAST(ISNULL(fe.Error, 0) AS BIT) AS UploadedDocsError,
    fe.ErrorMessage AS UploadedDocsErrorNote,
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,

    CASE WHEN ad.DataCapturedDate IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ar.Status AS AffordabilityStatus,
    ad.EmploymentConfirmed, 
    ad.ClientConfirmed, 
    -- Logic for newest mandate status
    af.AuthenticationStatus, 
    ad.Permanent_contract,
    ad.Id_number,
    ad.DataCapturedDate,
    ad.AgreedDateTime,
    ad.EmplymentconfirmedDateTime,
    ad.ClientconfirmedDateTime,
    ad.ApprovedDatetime,
    ar.VettingDateTime AS AffordabilityReportDate,
    af.DateCreated AS DebiCheckDate,
    ad.Reason,
    ad.DeclineBy,
    ad.EmploymentNotes,
    ad.AuthForm,
    ad.AgreedLoanAmount,
    ad.PreApproveSurplus,
    COALESCE(ad.FinalLoanAmount, ar.VettedAmount, ad.ROFinalAmount, ad.CCFinalAmount) AS FinalLoanAmount

FROM [dbo].[ApplicationData] ad
LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
LEFT JOIN NormalizedPWords repInfo ON hm.FoundRepID = repInfo.ID
LEFT JOIN NormalizedPWords dealerInfo ON hm.FoundDealerID = dealerInfo.ID
LEFT JOIN UnreadNotificationCounts unc ON ad.ApplicationID = unc.ApplicationId
LEFT JOIN [dbo].[ApplicationUpdates] au ON ad.ApplicationID = au.ApplicationID
LEFT JOIN [dbo].[AffordabilityReport] ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1

-- Updated JOIN: Only join to the most recent record
LEFT JOIN LatestMandate af ON ad.ApplicationID = af.ApplicationID AND af.rn = 1

OUTER APPLY (
    SELECT TOP 1 Error, ErrorMessage 
    FROM ApplicationFiles 
    WHERE ApplicationID = ad.ApplicationID AND IsDeleted = 0 AND Error = 1 
    ORDER BY ID DESC
) fe
CROSS JOIN (SELECT TOP 1 Role FROM dbo.PWords WHERE ID = @UserID) viewer

WHERE 
    ad.Firstname1 <> 'Test' 
    AND ad.MonthEnd IS NULL
    AND (ad.isStaffLoan IS NULL OR ad.isStaffLoan = 0)
    AND (
        viewer.Role IN ('Admin', 'Support')
        OR EXISTS (
            -- We ONLY care if the current 'Owner' of the deal is in your team
            SELECT 1 FROM RecursiveUserHierarchy ruh 
            WHERE ruh.UserID = startingUser.ID
        )
    )

ORDER BY ad.DateApplyed DESC;";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var applications = await connection.QueryAsync<HeroHubApplicationGridDto>(sql, new { UserID = userId });

                foreach (var app in applications)
                {
                    CalculateHeroHubWorkflow(app);
                }

                return applications;
            }
        }

        public async Task<ServiceResponse<int>> ProcessAllInProgressApplicationsAsync()
        {
            string sql = "SELECT ApplicationID FROM ApplicationData WHERE (ISNULL(Appr_Decl, '') NOT IN ('A', 'D', 'C')) AND DataCapturedDate IS NULL";
            int count = 0;
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                var applicationIds = await connection.QueryAsync<int>(sql);
                foreach (var appId in applicationIds)
                {
                    await CheckAndSetDataCapturedAsync(appId.ToString());
                    count++;
                }
            }
            return new ServiceResponse<int> { Success = true, Data = count, Message = $"Processed {count} applications." };
        }
        public async Task<dto_ApplicationMonthEndReportData> GetApplicationMonthEndReportDataAsync()
        {
            const string sql = @"
                SELECT 
                    MonthEnd,
                    COUNT(ApplicationID) AS TotalApplications,
                    SUM(CASE WHEN Appr_Decl = 'A' THEN 1 ELSE 0 END) AS TotalApproved,
                    SUM(CASE WHEN Appr_Decl = 'A' THEN ISNULL(FinalLoanAmount, 0) ELSE 0 END) AS TotalApprovedValue,
                    COUNT(DISTINCT Dealer_code) AS StoresSubmitting,
                    COUNT(DISTINCT CASE WHEN Appr_Decl = 'A' THEN Dealer_code END) AS ActiveStores
                FROM dbo.ApplicationData
                WHERE (Firstname1 <> 'Test') AND MonthEnd IS NOT NULL
                GROUP BY MonthEnd";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var summaries = await connection.QueryAsync<dto_MonthEndSummary>(sql);

                // Sort by date (parsing MM-yyyy)
                var sortedSummaries = summaries
                    .Select(s =>
                    {
                        DateTime date;
                        bool parsed = DateTime.TryParseExact(s.MonthEnd, "MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
                        return new { Summary = s, Date = date, Parsed = parsed };
                    })
                    .Where(x => x.Parsed)
                    .OrderByDescending(x => x.Date)
                    .Take(4)
                    .OrderBy(x => x.Date) // Oldest first for the columns (Month1 is oldest, Month4 is newest)
                    .ToList();

                var resultData = new dto_ApplicationMonthEndReportData();
                if (sortedSummaries.Count == 0) return resultData;

                resultData.MonthLabels = sortedSummaries.Select(x => x.Date.ToString("MMM-yy")).ToList();

                // Row 1: Total Rand value paid out to all stores
                resultData.Rows.Add(new dto_ApplicationMonthEndReportRow
                {
                    Metric = "Total Rand value paid out to all stores",
                    Month1 = GetVal(sortedSummaries, 0, s => s.Summary.TotalApprovedValue.ToString("N0")),
                    Month2 = GetVal(sortedSummaries, 1, s => s.Summary.TotalApprovedValue.ToString("N0")),
                    Month3 = GetVal(sortedSummaries, 2, s => s.Summary.TotalApprovedValue.ToString("N0")),
                    Month4 = GetVal(sortedSummaries, 3, s => s.Summary.TotalApprovedValue.ToString("N0"))
                });

                // Row 2: Number of applications captured
                resultData.Rows.Add(new dto_ApplicationMonthEndReportRow
                {
                    Metric = "Number of applications captured",
                    Month1 = GetVal(sortedSummaries, 0, s => s.Summary.TotalApplications.ToString("N0")),
                    Month2 = GetVal(sortedSummaries, 1, s => s.Summary.TotalApplications.ToString("N0")),
                    Month3 = GetVal(sortedSummaries, 2, s => s.Summary.TotalApplications.ToString("N0")),
                    Month4 = GetVal(sortedSummaries, 3, s => s.Summary.TotalApplications.ToString("N0"))
                });

                // Row 3: No. of Stores submitting Applications
                resultData.Rows.Add(new dto_ApplicationMonthEndReportRow
                {
                    Metric = "No. of Stores submitting Applications",
                    Month1 = GetVal(sortedSummaries, 0, s => s.Summary.StoresSubmitting.ToString("N0")),
                    Month2 = GetVal(sortedSummaries, 1, s => s.Summary.StoresSubmitting.ToString("N0")),
                    Month3 = GetVal(sortedSummaries, 2, s => s.Summary.StoresSubmitting.ToString("N0")),
                    Month4 = GetVal(sortedSummaries, 3, s => s.Summary.StoresSubmitting.ToString("N0"))
                });

                // Row 4: Number of applications paid out
                resultData.Rows.Add(new dto_ApplicationMonthEndReportRow
                {
                    Metric = "Number of applications paid out",
                    Month1 = GetVal(sortedSummaries, 0, s => s.Summary.TotalApproved.ToString("N0")),
                    Month2 = GetVal(sortedSummaries, 1, s => s.Summary.TotalApproved.ToString("N0")),
                    Month3 = GetVal(sortedSummaries, 2, s => s.Summary.TotalApproved.ToString("N0")),
                    Month4 = GetVal(sortedSummaries, 3, s => s.Summary.TotalApproved.ToString("N0"))
                });

                // Row 5: Number of active stores *
                resultData.Rows.Add(new dto_ApplicationMonthEndReportRow
                {
                    Metric = "Number of active stores *",
                    Month1 = GetVal(sortedSummaries, 0, s => s.Summary.ActiveStores.ToString("N0")),
                    Month2 = GetVal(sortedSummaries, 1, s => s.Summary.ActiveStores.ToString("N0")),
                    Month3 = GetVal(sortedSummaries, 2, s => s.Summary.ActiveStores.ToString("N0")),
                    Month4 = GetVal(sortedSummaries, 3, s => s.Summary.ActiveStores.ToString("N0"))
                });

                return resultData;
            }
        }

        private string GetVal<T>(List<T> list, int index, Func<T, string> selector)
        {
            if (index < list.Count) return selector(list[index]);
            return "";
        }
        public async Task<ServiceResponse<bool>> OverrideFileErrorAsync(long fileId, string? userId = null)
        {
            var response = new ServiceResponse<bool>();
            const string sql = @"
                UPDATE ApplicationFiles 
                SET Error = 0, 
                    AIMessage = ErrorMessage, 
                    ErrorMessage = NULL 
                WHERE ID = @FileID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    // Step 1: Get the ApplicationID and DocumentType for this file
                    string getFileInfoSql = "SELECT ApplicationID, DocumentType FROM ApplicationFiles WHERE ID = @ID";
                    var fileInfo = await connection.QueryFirstOrDefaultAsync(getFileInfoSql, new { ID = fileId });

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.Add("@FileID", SqlDbType.BigInt).Value = fileId;
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? "Error overridden successfully." : "File not found or already updated.";
                    }

                    // Step 2: Log the override if it's a Bank Statement
                    if (response.Success && fileInfo != null)
                    {
                        decimal applicationId = Convert.ToDecimal(fileInfo.ApplicationID);
                        string documentType = fileInfo.DocumentType ?? "";
                        if (documentType.Contains("Bank", StringComparison.OrdinalIgnoreCase))
                        {
                            var overrideLog = new ApplicationProgressLogDto
                            {
                                ApplicationID = applicationId,
                                StepName = "Bank Statement Override",
                                StartDate = DateTime.Now,
                                Status = "Override",
                                Notes = $"Bank Statement '{documentType}' error overridden.",
                                UserID = userId
                            };
                            await CreateProgressLogEntryAsync(overrideLog);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> ResubmitApplicationFileAsync(long fileId)
        {
            var response = new ServiceResponse<bool>();

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                // Use a transaction so if one update fails, everything rolls back
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Step 1: Get the ApplicationID and DocumentType for this file
                        string getFileInfoSql = "SELECT ApplicationID, DocumentType FROM ApplicationFiles WHERE ID = @ID";
                        var fileInfo = await connection.QueryFirstOrDefaultAsync(getFileInfoSql, new { ID = fileId }, transaction: transaction);

                        if (fileInfo == null)
                        {
                            transaction.Rollback();
                            response.Success = false;
                            response.Message = "File not found.";
                            return response;
                        }

                        decimal applicationId = fileInfo.ApplicationID;
                        string documentType = fileInfo.DocumentType;

                        // Step 2: Soft Delete the File (Mark IsDeleted and isOCR as true)
                        // We mark isOCR = 1 so the background service doesn't try to re-scan it.
                        string updateFileSql = @"
                    UPDATE ApplicationFiles 
                    SET  
                        isOCR = 0,
                        Error = NULL,
                        OCRAttempts  = 0,
                        ResetCounter = 0,
                        AIMessage  = NULL,
                        ErrorMessage   = NULL,
                        IsProcessing = 0,
                        GeminiJson = NULL
                    WHERE ID = @ID";

                        await connection.ExecuteAsync(updateFileSql, new { ID = fileId }, transaction: transaction);

                        // Step 3: Conditionally update AffordabilityReport to inactive if it's a bank statement
                        if (documentType == "Bank Statements")
                        {
                            // Mark Affordability Report as inactive (Active = 0)
                            string updateAffReportSql = "UPDATE AffordabilityReport SET Active = 0 WHERE ApplicationId = @ApplicationID AND Active = 1";
                            await connection.ExecuteAsync(updateAffReportSql, new { ApplicationID = applicationId }, transaction: transaction);
                        }

                        // Step 4: Delete page rotations (as they are tied specifically to this file session upload)
                        string deletepageRotationsSql = @"
                    DELETE FROM pageRotations 
                    WHERE FileID = @FileID";
                        await connection.ExecuteAsync(deletepageRotationsSql, new { FileID = fileId }, transaction: transaction);

                        // Commit the transaction
                        transaction.Commit();

                        response.Success = true;
                        response.Data = true;
                        response.Message = "File Resubmit for OCR";

                        ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationId,
                            StepName = "OCR Resubmission",
                            StartDate = DateTime.Now,
                            Status = "Inprogress",
                            Notes = $"User Set the File for resending to OCR"
                        };

                        await CreateProgressLogEntryAsync(progressLogDto);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        response.Success = false;
                        response.Data = false;
                        response.Message = $"Error resubmitting file: {ex.Message}";
                    }
                }
            }
            return response;
        }

        public async Task<IEnumerable<ApplicationHistoryDto>> GetApplicationsHistoryAsync()
        {
            string sql = @"
                SELECT 
                    ApplicationID AS ApplicationId, 
                    Dealer_code AS DealerCode, 
                    Id_number,
                    Authno,
                    ISNULL(Firstname1, '') + ' ' + ISNULL(Surname, '') AS ClientName,
                    CASE 
                        WHEN Appr_Decl = 'A' THEN 'Approved' 
                        WHEN Appr_Decl = 'D' THEN 'Declined' 
                        WHEN Appr_Decl = 'C' THEN 'Cancelled' 
                        ELSE 'In Progress' 
                    END AS Status, 
                    Reason 
                FROM dbo.ApplicationData
                WHERE (isStaffLoan IS NULL OR isStaffLoan = 0)
                ORDER BY ApplicationID DESC";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                return await connection.QueryAsync<ApplicationHistoryDto>(sql);
            }
        }

        public async Task<IEnumerable<ApplicationGridDto>> GetStaffLoanApplicationsAsync()
        {
            string sql = @"-- 1. Pre-calculate the link code for PWords to ensure fast JOINs
WITH NormalizedPWords AS (
    SELECT 
        ID, 
        PName, 
        CellNo,
        Contact,
        Role,
        ConsultentID, 
        DealerID,      
        RepID,         
        ISNULL(IsSubRep, 0) AS IsSubRep,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode
    FROM dbo.PWords
),

UserHierarchyPaths AS (
    SELECT ID AS StartUserID, ID AS CurrentUserID, Role AS CurrentRole, ISNULL(IsSubRep, 0) AS IsSubRep, 0 AS Level
    FROM NormalizedPWords
    
    UNION ALL
    
    SELECT uhp.StartUserID, parent.ID, parent.Role, ISNULL(parent.IsSubRep, 0), uhp.Level + 1
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),

HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS FoundRepID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS FoundDealerID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
),

UnreadNotificationCounts AS (
    SELECT n.ApplicationId, COUNT(n.NotificationId) AS UnreadCount
    FROM Notifications n
    WHERE n.IsRead = 0 AND [Platform] = 'Wizard'
    GROUP BY n.ApplicationId
),

LatestMandate AS (
    SELECT 
        ApplicationID, 
        AuthenticationStatus, 
        DateCreated,
        ROW_NUMBER() OVER (PARTITION BY ApplicationID ORDER BY CASE WHEN AuthenticationStatus IN ('Authenticated', 'AUTHENTICATED') THEN 1 ELSE 2 END, DateCreated DESC) as rn
    FROM Amplifin_Mandates
)

-- MAIN SELECT
SELECT 
    ad.ApplicationID,
    ad.AuthNo as Authno,
    ad.Dealer_code AS ConsultantID,

    -- Creator Info
    ad.Dealer_code AS CreatorCode,
    startingUser.PName AS CreatorName,
    startingUser.CellNo AS CreatorPhone,
    startingUser.Contact AS CreatorContact,

    -- Hierarchical Manager Info
    hm.FoundRepID AS SalesRepID, 
    repInfo.PName AS RepName,
    repInfo.CellNo AS RepPhone,
    repInfo.RepID,

    hm.FoundDealerID AS DealerID,
    dealerInfo.PName AS DealerName,
    dealerInfo.CellNo AS DealerPhone,
    dealerInfo.DealerID,

    -- Application Details
    ad.Firstname1 + ' ' + ad.Surname AS ClientName,
    ad.DateApplyed,
    ad.DealTotalValue,
    ad.Appr_Decl,
    ad.AgreedInstallment,
    ad.FinalInstallment,
    CASE WHEN ad.CustomerSig IS NULL OR ad.CustomerSigDate IS NULL THEN 'False' ELSE 'True' END AS CustomerSig,
    
    ISNULL(unc.UnreadCount, 0) AS UnreadNotificationCount,
    CAST(ISNULL(fe.Error, 0) AS BIT) AS UploadedDocsError,
    fe.ErrorMessage AS UploadedDocsErrorNote,
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,

    CASE WHEN ad.DataCapturedDate IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ar.Status AS AffordabilityStatus,
    ad.EmploymentConfirmed, 
    ad.ClientConfirmed, 
    af.AuthenticationStatus, 
    ad.Permanent_contract,
    ad.Id_number,
    ad.DataCapturedDate,
    ad.AgreedDateTime,
    ad.EmplymentconfirmedDateTime,
    ad.ClientconfirmedDateTime,
    ad.ApprovedDatetime,
    ar.VettingDateTime AS AffordabilityReportDate,
    af.DateCreated AS DebiCheckDate,
    ad.Reason,
    ad.DeclineBy,
    ad.EmploymentNotes,
    ad.AuthForm,
    ad.AgreedLoanAmount,
    COALESCE(ad.FinalLoanAmount, ar.VettedAmount, ad.ROFinalAmount, ad.CCFinalAmount) AS FinalLoanAmount,
    ad.ApplicationSource,
    CASE WHEN 
         (ad.Permanent_contract = 'SASSA' OR (ad.EmployerName IS NOT NULL AND ad.Phone_work_number IS NOT NULL AND ad.EmployerOcupation IS NOT NULL))
     AND ad.RelitiveName1 IS NOT NULL
     AND ad.RelitiveName2 IS NOT NULL
     AND ad.NumberofDependents IS NOT NULL
    THEN 1 ELSE 0 END AS FieldsCaptured,
    ISNULL(docs.BankStatementsCount, 0) AS BankStatementsCount,
    ISNULL(docs.IDDocumentCount, 0) AS IDDocumentCount,
    ISNULL(docs.PayslipCount, 0) AS PayslipCount,
    ISNULL(docs.BusinessBankStatementsCount, 0) AS BusinessBankStatementsCount,
    ISNULL(docs.CompanyRegCount, 0) AS CompanyRegCount,
    ISNULL(docs.LetterOfDrawingsCount, 0) AS LetterOfDrawingsCount,
    ISNULL(docs.SASSALetterCount, 0) AS SASSALetterCount,
    ISNULL(docs.OtherDocsCount, 0) AS OtherDocsCount

FROM [dbo].[ApplicationData] ad
LEFT JOIN NormalizedPWords startingUser ON CAST(ad.Dealer_code AS VARCHAR(50)) = startingUser.ActiveCode
LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID
LEFT JOIN NormalizedPWords repInfo ON hm.FoundRepID = repInfo.ID
LEFT JOIN NormalizedPWords dealerInfo ON hm.FoundDealerID = dealerInfo.ID
LEFT JOIN UnreadNotificationCounts unc ON ad.ApplicationID = unc.ApplicationId
LEFT JOIN [dbo].[ApplicationUpdates] au ON ad.ApplicationID = au.ApplicationID
LEFT JOIN [dbo].[AffordabilityReport] ar ON ad.ApplicationID = ar.ApplicationId AND ar.Active = 1
LEFT JOIN LatestMandate af ON ad.ApplicationID = af.ApplicationID AND af.rn = 1

OUTER APPLY (
    SELECT 
        COUNT(DISTINCT CASE WHEN DocumentType = 'Bank Statements' THEN DocumentType END) AS BankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'ID Document' THEN DocumentType END) AS IDDocumentCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Pay Slips / Letter from employer' THEN DocumentType END) AS PayslipCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Business Bank Statements' THEN DocumentType END) AS BusinessBankStatementsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Company Registration Document' THEN DocumentType END) AS CompanyRegCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Letter of Drawings from Accounting Officer' THEN DocumentType END) AS LetterOfDrawingsCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'SASSA Letter' THEN DocumentType END) AS SASSALetterCount,
        COUNT(DISTINCT CASE WHEN DocumentType = 'Other' THEN DocumentType END) AS OtherDocsCount
    FROM ApplicationFiles fileTable
    WHERE fileTable.ApplicationID = ad.ApplicationID AND fileTable.IsDeleted = 0 AND (fileTable.Error = 'False' or fileTable.Error is null)
) docs

OUTER APPLY (
    SELECT TOP 1 Error, ErrorMessage 
    FROM ApplicationFiles 
    WHERE ApplicationID = ad.ApplicationID AND IsDeleted = 0 AND Error = 1 
    ORDER BY ID DESC
) fe

WHERE 
    ad.Firstname1 <> 'Test' 
    AND ad.MonthEnd IS NULL
    AND ad.isStaffLoan = 1

ORDER BY ad.DateApplyed DESC;";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                return await connection.QueryAsync<ApplicationGridDto>(sql);
            }
        }

        public async Task<ServiceResponse<bool>> SaveStaffLoanAffordabilityReportAsync(AffordabilityReportDto reportDto)
        {
            var response = new ServiceResponse<bool>();
            try
            {
                reportDto.FinalSurplus = reportDto.VettedFinalSalary + reportDto.VettedFinalAdditionalIncome -
                                         reportDto.VettedFinalExpenses - reportDto.VettedFinalDebitOrders -
                                         reportDto.LivingExpenses;

                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    string checkSql = "SELECT AffordabilityReportId FROM AffordabilityReport WHERE ApplicationId = @ApplicationId AND Active = 1";
                    int? existingReportId = await connection.QueryFirstOrDefaultAsync<int?>(checkSql, new { ApplicationId = reportDto.ApplicationId });

                    if (existingReportId.HasValue)
                    {
                        string updateSql = @"
                            UPDATE AffordabilityReport SET
                                VettedFinalSalary = @VettedFinalSalary,
                                VettedFinalAdditionalIncome = @VettedFinalAdditionalIncome,
                                VettedFinalExpenses = @VettedFinalExpenses,
                                VettedFinalDebitOrders = @VettedFinalDebitOrders,
                                LivingExpenses = @LivingExpenses,
                                FinalSurplus = @FinalSurplus,
                                FinalMaxInstallment = @FinalMaxInstallment,
                                VettedByUserId = @VettedByUserId,
                                VettingNotes = @VettingNotes,
                                Status = @Status,
                                VettingDateTime = GETDATE(),
                                VettedAmount = @VettedAmount,
                                VettedInstallment = @VettedInstallment,
                                VettedTerm = @VettedTerm
                            WHERE AffordabilityReportId = @AffordabilityReportId";

                        await connection.ExecuteAsync(updateSql, new
                        {
                            reportDto.VettedFinalSalary,
                            reportDto.VettedFinalAdditionalIncome,
                            reportDto.VettedFinalExpenses,
                            reportDto.VettedFinalDebitOrders,
                            reportDto.LivingExpenses,
                            reportDto.FinalSurplus,
                            reportDto.FinalMaxInstallment,
                            reportDto.VettedByUserId,
                            reportDto.VettingNotes,
                            reportDto.Status,
                            reportDto.VettedAmount,
                            reportDto.VettedInstallment,
                            reportDto.VettedTerm,
                            AffordabilityReportId = existingReportId.Value
                        });
                    }
                    else
                    {
                        string newReportIdStr = _clsDatabase.Get_NextNo("AfordabilityR", "", 0);
                        int newReportId = Convert.ToInt32(newReportIdStr);

                        string insertSql = @"
                            INSERT INTO AffordabilityReport
                            (AffordabilityReportId, ApplicationId, ReportDate, Status, Active, 
                             VettedFinalSalary, VettedFinalAdditionalIncome, VettedFinalExpenses, VettedFinalDebitOrders, 
                             LivingExpenses, FinalSurplus, FinalMaxInstallment, VettedByUserId, VettingNotes, VettingDateTime,
                             VettedAmount, VettedInstallment, VettedTerm)
                            VALUES
                            (@AffordabilityReportId, @ApplicationId, GETDATE(), @Status, 1,
                             @VettedFinalSalary, @VettedFinalAdditionalIncome, @VettedFinalExpenses, @VettedFinalDebitOrders,
                             @LivingExpenses, @FinalSurplus, @FinalMaxInstallment, @VettedByUserId, @VettingNotes, GETDATE(),
                             @VettedAmount, @VettedInstallment, @VettedTerm)";

                        await connection.ExecuteAsync(insertSql, new
                        {
                            AffordabilityReportId = newReportId,
                            reportDto.ApplicationId,
                            reportDto.Status,
                            reportDto.VettedFinalSalary,
                            reportDto.VettedFinalAdditionalIncome,
                            reportDto.VettedFinalExpenses,
                            reportDto.VettedFinalDebitOrders,
                            reportDto.LivingExpenses,
                            reportDto.FinalSurplus,
                            reportDto.FinalMaxInstallment,
                            reportDto.VettedByUserId,
                            reportDto.VettingNotes,
                            reportDto.VettedAmount,
                            reportDto.VettedInstallment,
                            reportDto.VettedTerm
                        });
                    }
                }

                response.Success = true;
                response.Data = true;
                response.Message = "Affordability report saved successfully.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"Failed to save affordability report: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<int>> ProcessStaffLoanWorkflowAsync(SubmitApplicationRequestDto request)
        {
            var response = new ServiceResponse<int>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    request.ApplicationData.isStaffLoan = true;
                    request.ApplicationData.DealerCode = "899";
                    
                    int appId = await InsertApplicationDataTx(request.ApplicationData, request.UserID, "899", connection, null);
                    await CreateLogTx(appId, "Application Created", "Completed", "New Staff Loan Application Created", request.UserID, connection, null);

                    string newReportIdStr = _clsDatabase.Get_NextNo("AfordabilityR", "", 0);
                    int newReportId = Convert.ToInt32(newReportIdStr);

                    string insertSql = @"
                        INSERT INTO AffordabilityReport
                        (AffordabilityReportId, ApplicationId, ReportDate, Status, Active, 
                         VettedFinalSalary, VettedFinalAdditionalIncome, VettedFinalExpenses, VettedFinalDebitOrders, 
                         LivingExpenses, FinalSurplus, FinalMaxInstallment, VettingDateTime)
                        VALUES
                        (@AffordabilityReportId, @ApplicationId, GETDATE(), 'Pending', 1,
                         0, 0, 0, 0, 0, 0, 0, GETDATE())";

                    await connection.ExecuteAsync(insertSql, new
                    {
                        AffordabilityReportId = newReportId,
                        ApplicationId = appId
                    });

                    response.Success = true;
                    response.Data = appId;
                    response.Message = "Staff Loan Application Submitted Successfully.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error submitting staff loan: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<DeclineOvercommittedResultDto>> DeclineOvercommittedApplicationsAsync()
        {
            var resultDto = new DeclineOvercommittedResultDto();
            var response = new ServiceResponse<DeclineOvercommittedResultDto>();
            string sql = @"
                SELECT 
                    ApplicationID, 
                    ISNULL(TRY_CAST(Nettsalary AS DECIMAL(18,2)), 0) AS NetSalary, 
                    ISNULL(TRY_CAST(AdditionalIncome AS DECIMAL(18,2)), 0) AS AdditionalIncome 
                FROM dbo.ApplicationData 
                WHERE (ISNULL(Appr_Decl, '') NOT IN ('A', 'D', 'C'))";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var applications = (await connection.QueryAsync<dynamic>(sql)).ToList();
                    resultDto.TotalProcessed = applications.Count;

                    foreach (var app in applications)
                    {
                        string appId = Convert.ToString(app.ApplicationID);
                        decimal netSalary = (decimal)app.NetSalary;
                        decimal additionalIncome = (decimal)app.AdditionalIncome;

                        // Retrieve the total credit installments using the existing helper method
                        decimal expenses = await GetAllExperianExpensysAsync(appId);

                        decimal remaining = netSalary + additionalIncome - expenses;

                        if (remaining < 800)
                        {
                            if (int.TryParse(appId, out int numericAppId))
                            {
                                var declineRes = await DeclineApplicationAsync(numericAppId, "Over Commited", "System", "System");
                                if (declineRes.Success && declineRes.Data)
                                {
                                    resultDto.TotalDeclined++;
                                    resultDto.DeclinedApplicationIds.Add(appId);
                                }
                            }
                        }
                    }

                    response.Success = true;
                    response.Data = resultDto;
                    response.Message = $"Processed {resultDto.TotalProcessed} in-progress applications. Declined {resultDto.TotalDeclined} overcommitted applications.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred during bulk decline process: {ex.Message}";
            }
            return response;
        }
    }
}



