using Dapper;
using DataBase;
using DevExpress.ReportServer.ServiceModel.DataContracts;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.Data.SqlClient;
using RestSharp;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces;
using SMSWizardREST.Model;
using System;
using System.Data;
using System.Globalization;

namespace SMSWizardREST.Services
{
    public class ApplicationsService : IApplicationsInterface
    {
        private readonly IConfiguration _configuration;
        private readonly IServiceProvider _serviceProvider;

        public ApplicationsService(IConfiguration configuration, IServiceProvider serviceProvider)
        {
            _configuration = configuration;
            _serviceProvider = serviceProvider;
        }

        public async Task<IEnumerable<dto_MonthEndSummary>> GetMonthEndSummariesAsync()
        {
            clsDatabase _db = new clsDatabase();
            const string sql = @"
                SELECT 
                    ISNULL(MonthEnd, 'Current') AS MonthEnd,
                    COUNT(ApplicationID) AS TotalApplications,
                    SUM(CASE WHEN Appr_Decl = 'A' THEN 1 ELSE 0 END) AS TotalApproved,
                    SUM(CASE WHEN Appr_Decl = 'D' THEN 1 ELSE 0 END) AS TotalDeclined,
                    SUM(CASE WHEN Appr_Decl = 'C' THEN 1 ELSE 0 END) AS TotalCancelled,
                    SUM(CASE WHEN Appr_Decl = 'A' THEN ISNULL(FinalLoanAmount, 0) ELSE 0 END) AS TotalApprovedValue
                FROM dbo.ApplicationData
                WHERE (Firstname1 <> 'Test')
                GROUP BY MonthEnd
                ORDER BY CASE WHEN MonthEnd IS NULL THEN 0 ELSE 1 END, MonthEnd DESC";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                return await connection.QueryAsync<dto_MonthEndSummary>(sql);
            }
        }

        public async Task<ServiceResponse<bool>> PerformMonthEndClosureAsync(string monthEnd, IEnumerable<int> excludedIds)
        {
            // Best practice: Use dependency injection for your connection string, 
            // but keeping your clsDatabase inline for compatibility with your current setup.
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // 1. Build the base query using TOP (5000) to batch the updates
            string sql = @"
        UPDATE TOP (5000) dbo.ApplicationData 
        SET MonthEnd = @MonthEnd 
        WHERE MonthEnd IS NULL 
          AND Firstname1 <> 'Test'
          AND Appr_Decl IN ('A', 'D', 'C')";

            // 2. Fix: Added mandatory parentheses around the Dapper list parameter
            if (excludedIds != null && excludedIds.Any())
            {
                sql += " AND ApplicationID NOT IN @ExcludedIds"; // Let Dapper handle the brackets!
            }

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    int totalAffectedRows = 0;
                    int currentBatchRows = 1;

                    // 3. Loop to process in bite-sized pieces until 0 rows match
                    while (currentBatchRows > 0)
                    {
                        // Set a generous commandTimeout (e.g., 600 seconds) just in case,
                        // though 5,000 rows should finish in milliseconds.
                        currentBatchRows = await connection.ExecuteAsync(
                            sql,
                            new { MonthEnd = monthEnd, ExcludedIds = excludedIds },
                            commandTimeout: 600
                        );

                        totalAffectedRows += currentBatchRows;

                        // Optional: yield control briefly to let the database breathe between batches
                        await Task.Delay(50);
                    }

                    response.Success = true;
                    response.Data = true;
                    response.Message = $"Month end closure completed. {totalAffectedRows} applications updated to {monthEnd}.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error during month end closure: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> PerformMonthEndClosureAsync_Old(string monthEnd, IEnumerable<int> excludedIds)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            
            // Logic: 
            // 1. Only NULL MonthEnd
            // 2. Not a 'Test' application
            // 3. Status is 'A', 'D', or 'C'
            // 4. Not in the excluded list provided by the user
            
            string sql = @"
                UPDATE dbo.ApplicationData 
                SET MonthEnd = @MonthEnd 
                WHERE MonthEnd IS NULL 
                AND (Firstname1 <> 'Test')
                AND Appr_Decl IN ('A', 'D', 'C')";

            if (excludedIds != null && excludedIds.Any())
            {
                sql += " AND ApplicationID NOT IN @ExcludedIds";
            }

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    int affectedRows = await connection.ExecuteAsync(sql, new { MonthEnd = monthEnd, ExcludedIds = excludedIds });
                    response.Success = true;
                    response.Data = true;
                    response.Message = $"Month end closure completed. {affectedRows} applications updated to {monthEnd}.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error during month end closure: {ex.Message}";
            }
            return response;
        }

        public async Task<IEnumerable<HeroHubApplicationGridDto>> GetApplicationsByMonthEndAsync(string monthEnd)
        {
            clsDatabase _db = new clsDatabase();
            if (monthEnd == "Current") monthEnd = null;

            string sql = @"WITH NormalizedPWords AS (
    SELECT 
        ID, 
        PName, 
        CellNo,
        Role,
        CAST(COALESCE(NULLIF(RepID, ''), NULLIF(DealerID, ''), NULLIF(ConsultentID, '')) AS VARCHAR(50)) AS ActiveCode
    FROM dbo.PWords
),

UserHierarchyPaths AS (
    SELECT 
        ID AS StartUserID,
        ID AS CurrentUserID,
        Role AS CurrentRole,
        0 AS Level
    FROM NormalizedPWords
    
    UNION ALL
    
    SELECT 
        uhp.StartUserID,
        parent.ID AS CurrentUserID,
        parent.Role AS CurrentRole,
        uhp.Level + 1 AS Level
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN NormalizedPWords parent ON uh.ParentID = parent.ID
    WHERE uhp.CurrentRole <> 'Rep' AND uhp.Level < 10
),

HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' THEN CurrentUserID END) AS RepID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
),

UnreadNotificationCounts AS (
    SELECT n.ApplicationId, COUNT(n.NotificationId) AS UnreadCount
    FROM Notifications n
    WHERE n.IsRead = 0 AND n.[Platform] = 'HeroHub' 
    GROUP BY n.ApplicationId
),

BankStatementOCR AS (
   SELECT af.ApplicationID, 
          MAX(CASE WHEN af.isOCR = 1 AND ISNULL(af.Error, 0) = 0 AND ar.ApplicationId IS NOT NULL THEN 1 ELSE 0 END) AS IsOCRTrue
   FROM ApplicationFiles af
   LEFT JOIN AffordabilityReport ar ON af.ApplicationID = ar.ApplicationId AND ar.Active = 1
   WHERE af.DocumentType = 'Bank statements' AND (af.IsDeleted = 0 OR af.IsDeleted IS NULL)
   GROUP BY af.ApplicationID
),

ProcessedEmploymentNotes AS (
    SELECT 
        ApplicationID,
        CASE WHEN LEN(CleanedMessage) > 580 THEN LEFT(CleanedMessage, 580) + '...' ELSE CleanedMessage END AS TruncatedNote
    FROM (
        SELECT 
            ApplicationID,
            LTRIM(RTRIM(REVERSE(SUBSTRING(REVERSE(LastLine), 1, CHARINDEX('-', REVERSE(LastLine)) - 1)))) AS CleanedMessage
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

    am.AuthenticationStatus, -- Directly selecting this now because the JOIN filters out the junk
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

    hm.RepID AS RepID, 
    repInfo.PName AS RepName,
    repInfo.CellNo AS RepPhone,
    hm.DealerID AS DealerID,
    dealerInfo.PName AS DealerName,
    dealerInfo.CellNo AS DealerPhone,
    ad.Reason,
 
    ISNULL(bs.IsOCRTrue, 0) AS HasOCRBankStatement,
    ad.LastUserID,
    ISNULL(ln.TruncatedNote, '') AS LatestNote,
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
LEFT JOIN NormalizedPWords repInfo ON hm.RepID = repInfo.ID
LEFT JOIN NormalizedPWords dealerInfo ON hm.DealerID = dealerInfo.ID
 
-- FIXED: Restrict the join strictly to 'Authenticated' rows before it can duplicate the data grid
LEFT JOIN Amplifin_Mandates am 
    ON ad.ApplicationID = am.ApplicationID 
    AND am.AuthenticationStatus = 'Authenticated'
 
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
    AND (@MonthEnd IS NULL AND ad.MonthEnd IS NULL OR ad.MonthEnd = @MonthEnd)
ORDER BY ad.DateApplyed DESC;";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                var applications = await connection.QueryAsync<HeroHubApplicationGridDto>(sql, new { MonthEnd = monthEnd });

                foreach (var app in applications)
                {
                    CalculateHeroHubWorkflow(app);
                }

                return applications;
            }
        }

        private void CalculateHeroHubWorkflow(HeroHubApplicationGridDto app)
        {
            if (app.Appr_Decl == "A") { app.Status = "Approved"; app.StatusBadgeClass = "status-badge status-badge-approved"; }
            else if (app.Appr_Decl == "D") { app.Status = "Declined"; app.StatusBadgeClass = "status-badge status-badge-declined"; }
            else if (app.Appr_Decl == "C") { app.Status = "Cancelled"; app.StatusBadgeClass = "status-badge status-badge-cancelled"; }
            else { app.Status = "Inprogress"; app.StatusBadgeClass = "status-badge status-badge-under-review"; }

            if (app.Status == "Declined")
            {
                app.CurrentStep = "Declined";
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

            if (!app.AgreedDateTime.HasValue)
            {
                app.CurrentStep = "Step 2: Preapproval";
                app.RequiredAction = "Complete Preapproval details.";
                app.StepColorClass = "step-dot-active";
                return;
            }

            if (!app.DataCapturedDate.HasValue)
            {
                app.CurrentStep = "Step 3: Complete Application Info";
                app.StepColorClass = (app.UploadedDocsError || app.AdditionalInfoError) ? "step-dot-error" : "step-dot-active";
                
                if (app.UploadedDocsError) app.RequiredAction = "Error in documents. Please upload correct files.";
                else if (app.AdditionalInfoError) app.RequiredAction = "Error in client details. Please review.";
                else app.RequiredAction = "Upload required documents, capture full client details, and get signatures.";

                // Calculate MissingStatusString inside early return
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

                return;
            }

            bool isAffordabilityDone = string.Equals(app.AffordabilityStatus, "Completed", StringComparison.OrdinalIgnoreCase);
            if (!isAffordabilityDone)
            {
                app.CurrentStep = "Step 5: Affordability";
                app.RequiredAction = "Complete Affordability Vetting.";
                app.StepColorClass = "step-dot-active";
                return;
            }

            if (!app.EmplymentconfirmedDateTime.HasValue)
            {
                app.CurrentStep = "Step 6: Employment Confirmation";
                app.RequiredAction = "Awaiting Employment Verification.";
                app.StepColorClass = "step-dot-active";
                return;
            }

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
                if (string.IsNullOrEmpty(app.AuthenticationStatus)) app.RequiredAction = "Perform DebiCheck Authentication.";
                else app.RequiredAction = $"DebiCheck Status: {app.AuthenticationStatus}. Awaiting Successful Authentication.";
                app.StepColorClass = "step-dot-active";
                return;
            }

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

            if (app.DateApplyed.HasValue)
                app.CreationToOfferDuration = FormatDuration(DateTime.Now - app.DateApplyed.Value);
 
            if (app.Status == "Inprogress")
            {
                if (!app.AgreedDateTime.HasValue) app.OfferToDataCapturedDuration = FormatDuration(DateTime.Now - app.DateApplyed.Value);
                else if (!app.DataCapturedDate.HasValue) app.OfferToDataCapturedDuration = FormatDuration(DateTime.Now - app.AgreedDateTime.Value);
                else if (app.AffordabilityStatus != "Completed") app.DataCapturedToAffordabilityDuration = FormatDuration(DateTime.Now - app.DataCapturedDate.Value);
                else if (!app.EmplymentconfirmedDateTime.HasValue) app.AffordabilityToEmploymentDuration = FormatDuration(DateTime.Now - app.AffordabilityReportDate.Value);
                else if (!app.ClientconfirmedDateTime.HasValue) app.EmploymentToClientDuration = FormatDuration(DateTime.Now - app.EmplymentconfirmedDateTime.Value);
                else if (app.AuthenticationStatus == null) app.ClientToDebicheckDuration = FormatDuration(DateTime.Now - app.ClientconfirmedDateTime.Value);
                else if (!app.ApprovedDatetime.HasValue) app.DebicheckToApprovalDuration = FormatDuration(DateTime.Now - app.DebiCheckDate.Value);
            }

            // Compute MissingStatusString for Step 3
            if (app.CurrentStep == "Step 3: Capture Full Details & Documents" || app.CurrentStep == "Step 3: Complete Application Info")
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

        private string FormatDuration(TimeSpan span)
        {
            if (span.TotalDays >= 1) return $"{(int)span.TotalDays}d {span.Hours}h {span.Minutes}m";
            return $"{span.Hours}h {span.Minutes}m {span.Seconds}s";
        }


        public async Task<IEnumerable<ApplicationStatusDto>> GetApplicationStatusAsync()
        {

            clsDatabase _db = new clsDatabase();

            // The column name is confirmed as DateApplyed from the provided image.
            const string ApplicationDateColumn = "DateApplyed";

            var sql = $@"
    WITH LatestLog AS (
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
          -- DateCaptured: 1 if the core data exists (i.e., this record exists)
          1 AS DateCaptured, 
          ad.DealTotalValue, 
          -- Status: Use the final Appr_Decl status if set, otherwise use the latest Log status
          CASE WHEN ad.Appr_Decl = 'A' THEN 'Approved'
               WHEN ad.Appr_Decl = 'C' THEN 'Cancelled'
               WHEN ad.Appr_Decl = 'D' THEN 'Declined'
               WHEN ll.Status = 'Error' THEN 'Inprogress'
               ELSE ISNULL(ll.Status, 'Inprogress') -- Default status if no log entry or final status
          END AS Status,
          ad.Reason, 
          ll.Notes, 
          ISNULL(ll.StepName, 'Awaiting Full Details') AS ApplicationProgress, 
          ad.{ApplicationDateColumn} AS DateApplyed -- Use the confirmed DateApplyed column
          
    FROM dbo.ApplicationData ad
    
    LEFT OUTER JOIN LatestLog ll 
        ON ad.ApplicationID = ll.ApplicationID AND ll.rn = 1
    Where ad.Test = 0
    --WHERE ad.{ApplicationDateColumn} >= DATEADD(month, -1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 25))
     --   AND ad.{ApplicationDateColumn} <= GETDATE();
    ";


            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {

                // Dapper automatically maps the results to ApplicationStatusDto
                var result = await connection.QueryAsync<ApplicationStatusDto>(sql);
                return result;
            }
        }
        public async Task<IEnumerable<ApplicationStatusDto>> GetApplicationStatusAsyncTest()
        {
            clsDatabase _db = new clsDatabase();

            // The column name is confirmed as DateApplyed from the provided image.
            const string ApplicationDateColumn = "DateApplyed";

            var sql = $@"
    WITH LatestLog AS (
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
          -- DateCaptured: 1 if the core data exists (i.e., this record exists)
          1 AS DateCaptured, 
          ad.DealTotalValue, 
          -- Status: Use the final Appr_Decl status if set, otherwise use the latest Log status
          CASE WHEN ad.Appr_Decl = 'A' THEN 'Approved'
               WHEN ad.Appr_Decl = 'C' THEN 'Cancelled'
               WHEN ad.Appr_Decl = 'D' THEN 'Declined'
               ELSE ISNULL(ll.Status, 'Inprogress') -- Default status if no log entry or final status
          END AS Status,
          ad.Reason, 
          ll.Notes, 
          ISNULL(ll.StepName, 'Awaiting Full Details') AS ApplicationProgress, 
          ad.{ApplicationDateColumn} AS DateApplyed -- Use the confirmed DateApplyed column
          
    FROM dbo.ApplicationData ad
    
    LEFT OUTER JOIN LatestLog ll 
        ON ad.ApplicationID = ll.ApplicationID AND ll.rn = 1
    Where ad.Test = 1
    --WHERE ad.{ApplicationDateColumn} >= DATEADD(month, -1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 25))
     --   AND ad.{ApplicationDateColumn} <= GETDATE();
    ";


            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {

                // Dapper automatically maps the results to ApplicationStatusDto
                var result = await connection.QueryAsync<ApplicationStatusDto>(sql);
                return result;
            }
        }

        public async Task<dto_ApplicationsHomeScreenStats> getHomeScreen()
        {
            // 1. Calculate the Financial Month Range (20th to 19th) for Approved deals
            clsDatabase _db = new clsDatabase();
            DateTime now = DateTime.Now;
            DateTime finStart;
            DateTime finEnd;

            if (now.Day >= 21)
            {
                // Cycle: 20th of this month to 19th of next month
                finStart = new DateTime(now.Year, now.Month, 21);
                finEnd = finStart.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);
            }
            else
            {
                // Cycle: 20th of last month to 19th of this month
                finStart = new DateTime(now.Year, now.Month, 21).AddMonths(-1);
                finEnd = new DateTime(now.Year, now.Month, 20).AddHours(23).AddMinutes(59).AddSeconds(59);
            }

            // 2. Define the 30-day cutoff for historical cleanup (Declined/Cancelled)
            DateTime cutoff30Days = now.AddDays(-30);

            // 3. SQL Query using the Recursive Hierarchy Bridge to mirror your detailed grids
            string ssql = @"SELECT 
    COUNT(ad.ApplicationID) AS TotalApplications, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN ISNULL(ad.FinalLoanAmount, 0) ELSE 0 END) AS TotalValue, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN 1 ELSE 0 END) AS Approved, 
    -- Combined NULL and Empty check
    SUM(CASE WHEN ISNULL(ad.Appr_Decl, '') = '' THEN 1 ELSE 0 END) AS Inprogress, 
    SUM(CASE WHEN ad.Appr_Decl = 'C' THEN 1 ELSE 0 END) AS Cancled, 
    SUM(CASE WHEN ad.Appr_Decl = 'D' THEN 1 ELSE 0 END) AS Declined
FROM [dbo].[ApplicationData] ad
WHERE 
    ad.Firstname1 <> 'Test' 
    AND (
        ISNULL(ad.Appr_Decl, '') = '' -- Covers NULL and empty string efficiently
        OR ad.MonthEnd IS NULL
    );
            
           ";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                // Using Dapper to execute the query and map the single result row
                var result = await connection.QueryFirstOrDefaultAsync<dynamic>(ssql, new
                {
                    
                    FinStart = finStart,
                    FinEnd = finEnd,
                    Cutoff30 = cutoff30Days
                });

                // Return zeroed-out stats if no data matches the filters
                if (result == null) return new dto_ApplicationsHomeScreenStats();

                return new dto_ApplicationsHomeScreenStats
                {
                    Approved = (int)(result.Approved ?? 0),
                    Cancled = (int)(result.Cancled ?? 0),
                    Declined = (int)(result.Declined ?? 0),
                    InProgress = (int)(result.Inprogress ?? 0),
                    TotalApplications = (int)(result.TotalApplications ?? 0),
                    TotalValue = (decimal)(result.TotalValue ?? 0m)
                };
            }
        }
        public Task<dto_ApplicationsHomeScreenStats> getHomeScreen1()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            // The query is simplified to select directly from ApplicationData, filtering by CreatedByUserID 
            // and DateApplyed, then using conditional aggregation (SUM with CASE) to count statuses.
            ssql =
                @"
SELECT 
    COUNT(ad.ApplicationID) AS TotalApplications, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN ad.FinalLoanAmount ELSE 0 END) AS TotalValue, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN 1 ELSE 0 END) AS Approved, 
    SUM(CASE WHEN ad.Appr_Decl = '' OR ad.Appr_Decl IS NULL THEN 1 ELSE 0 END) AS Inprogress, 
    SUM(CASE WHEN ad.Appr_Decl = 'C' THEN 1 ELSE 0 END) AS Cancled, 
    SUM(CASE WHEN ad.Appr_Decl = 'D' THEN 1 ELSE 0 END) AS Declined
FROM [dbo].[ApplicationData] ad
    Where ad.Test = 0 AND
    ad.Firstname1 <> 'Test' 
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
    );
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

            // Check if any results were returned before attempting to read
            if (dt.Rows.Count == 0)
            {
                // Return a zeroed-out stats object if no data is found
                return Task.FromResult(new dto_ApplicationsHomeScreenStats());
            }

            DataRow row = dt.Rows[0];
            dto_ApplicationsHomeScreenStats _stat = new dto_ApplicationsHomeScreenStats();

            // Map results from the single row of aggregated data
            _stat.Approved = Convert.ToInt32(row["Approved"].ToString());
            _stat.Cancled = Convert.ToInt32(row["Cancled"].ToString());
            _stat.Declined = Convert.ToInt32(row["Declined"].ToString());
            _stat.InProgress = Convert.ToInt32(row["Inprogress"].ToString());
            _stat.TotalApplications = Convert.ToInt32(row["TotalApplications"].ToString());

            // The query aggregates the total value into 'TotalValue' now
            _stat.TotalValue = Convert.ToDecimal(row["TotalValue"].ToString());

            return Task.FromResult(_stat);
        }
        public Task<dto_ApplicationsHomeScreenStats> getHomeScreenTest()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            // The query is simplified to select directly from ApplicationData, filtering by CreatedByUserID 
            // and DateApplyed, then using conditional aggregation (SUM with CASE) to count statuses.
            ssql =
                @"
SELECT 
    COUNT(ad.ApplicationID) AS TotalApplications, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN ad.DealTotalValue ELSE 0 END) AS TotalValue, 
    SUM(CASE WHEN ad.Appr_Decl = 'A' THEN 1 ELSE 0 END) AS Approved, 
    SUM(CASE WHEN ad.Appr_Decl = '' OR ad.Appr_Decl IS NULL THEN 1 ELSE 0 END) AS Inprogress, 
    SUM(CASE WHEN ad.Appr_Decl = 'C' THEN 1 ELSE 0 END) AS Cancled, 
    SUM(CASE WHEN ad.Appr_Decl = 'D' THEN 1 ELSE 0 END) AS Declined
FROM [dbo].[ApplicationData] ad
    Where ad.Test = 1
--WHERE ad.DateApplyed >= DATEADD(month, -1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 25))
--    AND ad.DateApplyed <= GETDATE();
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

            // Check if any results were returned before attempting to read
            if (dt.Rows.Count == 0)
            {
                // Return a zeroed-out stats object if no data is found
                return Task.FromResult(new dto_ApplicationsHomeScreenStats());
            }

            DataRow row = dt.Rows[0];
            dto_ApplicationsHomeScreenStats _stat = new dto_ApplicationsHomeScreenStats();

            // Map results from the single row of aggregated data
            _stat.Approved = Convert.ToInt32(row["Approved"].ToString());
            _stat.Cancled = Convert.ToInt32(row["Cancled"].ToString());
            _stat.Declined = Convert.ToInt32(row["Declined"].ToString());
            _stat.InProgress = Convert.ToInt32(row["Inprogress"].ToString());
            _stat.TotalApplications = Convert.ToInt32(row["TotalApplications"].ToString());

            // The query aggregates the total value into 'TotalValue' now
            _stat.TotalValue = Convert.ToDecimal(row["TotalValue"].ToString());

            return Task.FromResult(_stat);
        }

        public async Task<ServiceResponse<List<ApplicationNoteDto>>> GetApplicationNotesAsync(int applicationId)
        {
            //await SubmitNotification(applicationId.ToString(), "HUB APP Deal Approved Detailed");
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<ApplicationNoteDto>>();
            var notes = new List<ApplicationNoteDto>();

            const string sql = "SELECT        ApplicationNotes.ID, ApplicationNotes.ApplicationID, ApplicationNotes.Sender, case when  PWords.PName is null then  ApplicationNotes.UserID else  PWords.PName end as UserID , ApplicationNotes.Message, ApplicationNotes.Timestamp, PWords.PName\r\nFROM            ApplicationNotes LEFT OUTER JOIN\r\n                         PWords ON ApplicationNotes.UserID = PWords.ID\r\nWHERE        (ApplicationNotes.ApplicationID = @ApplicationID)\r\nORDER BY ApplicationNotes.Timestamp DESC"; // Changed to ASC for chat flow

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
            clsDatabase _db = new clsDatabase();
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


        public async Task<ServiceResponse<List<ApplicationProgressLogDto>>> GetProgressLogAsync(int applicationId)
        {
            clsDatabase _db = new clsDatabase();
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
            clsDatabase _db = new clsDatabase();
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
            clsDatabase _db = new clsDatabase();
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

        public async Task<List<ApplicationLogDto>> GetApplicationLogsAsync(int applicationId)
        {
            List<ApplicationLogDto> logs = new List<ApplicationLogDto>();
            clsDatabase _db = new clsDatabase();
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

        public async Task<EmploymentDetailsDto> GetEmploymentConfirmation(int applicationId)
        {

            clsDatabase _db = new clsDatabase();
            // IMPORTANT: Replace [dbo].[ApplicationLogs] with your actual table name
            string sql = @"
           SELECT        ApplicationData.ApplicationID, ApplicationData.EmployerName, ApplicationData.Site_Company, ApplicationData.EmployerAddress1 + ' ' + ApplicationData.EmployerAddress2 AS Address, ApplicationData.EmployerClockNo, ApplicationData.EmployerOcupation, 
                         AffordabilityReport.VettedFinalSalary AS EmployerNetSalery, 'YEARS' + ApplicationData.EmployerHowLongYears + 'MONTHS' + ApplicationData.EmployerHowLongMonths AS EmployerHowLong, 
                         ApplicationData.EmployerDepartment, ApplicationData.EmployerPayDate, ApplicationData.EmployerNameOfSupervisor + CHAR(13) + CHAR(10) + ApplicationData.EmployerHREmail + CHAR(13) + CHAR(10) 
                         + ApplicationData.Phone_work_area_code + ApplicationData.Phone_work_number AS WorkNo, ApplicationData.Firstname1, ApplicationData.Surname, ApplicationData.Id_number
FROM            ApplicationData INNER JOIN
                         AffordabilityReport ON ApplicationData.ApplicationID = AffordabilityReport.ApplicationId AND AffordabilityReport.Active = 1
WHERE        (ApplicationData.ApplicationID = @ID)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ID", applicationId);
                    await connection.OpenAsync();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var log = new EmploymentDetailsDto
                            {
                                // ADO.NET Mapping using Get methods and IsDBNull checks
                                EmployerName = reader.IsDBNull(reader.GetOrdinal("EmployerName")) ? null : reader.GetString(reader.GetOrdinal("EmployerName")),
                                Site_Company = reader.IsDBNull(reader.GetOrdinal("Site_Company")) ? null : reader.GetString(reader.GetOrdinal("Site_Company")),
                                Occupation = reader.IsDBNull(reader.GetOrdinal("EmployerOcupation")) ? null : reader.GetString(reader.GetOrdinal("EmployerOcupation")),
                                NettSalary = reader.IsDBNull(reader.GetOrdinal("EmployerNetSalery")) ? 0 : reader.GetDecimal(reader.GetOrdinal("EmployerNetSalery")),
                                TimeEmployed = reader.IsDBNull(reader.GetOrdinal("EmployerHowLong")) ? null : reader.GetString(reader.GetOrdinal("EmployerHowLong")),
                                EmploymentType = reader.IsDBNull(reader.GetOrdinal("EmployerDepartment")) ? null : reader.GetString(reader.GetOrdinal("EmployerDepartment")),
                                SupervisorContact = reader.IsDBNull(reader.GetOrdinal("WorkNo")) ? null : reader.GetString(reader.GetOrdinal("WorkNo")),
                                ClockNo = reader.IsDBNull(reader.GetOrdinal("EmployerClockNo")) ? null : reader.GetString(reader.GetOrdinal("EmployerClockNo")),
                                EmployeeName = reader.IsDBNull(reader.GetOrdinal("Firstname1")) ? null : reader.GetString(reader.GetOrdinal("Firstname1")),
                                EmployeeSurname = reader.IsDBNull(reader.GetOrdinal("Surname")) ? null : reader.GetString(reader.GetOrdinal("Surname")),
                                EmployeeIDNumber = reader.IsDBNull(reader.GetOrdinal("Id_number")) ? null : reader.GetString(reader.GetOrdinal("Id_number"))

                            };
                            return log;
                        }
                    }
                }
            }
            return null;
        }

        public async Task<AffordabilityDashboardDto> GetAffordabilityDashboardAsync(int applicationId)
        {
            clsDatabase _db = new clsDatabase();
            var dashboard = new AffordabilityDashboardDto();

            // 1. Credit Metrics Query
            const string creditMetricsSql = @"
                WITH AccountMetrics AS (
                    SELECT
                        CPA_Account_ID,
                        INSTALMENT_AMOUNT,
                        (LEN(PAYMENT_HISTORY_STATUS) - LEN(REPLACE(PAYMENT_HISTORY_STATUS, 'P', ''))) AS Number_of_Missed_Payments,
                        ARREARS_PERIOD
                    FROM CPA_Accounts INNER JOIN
                         CreditReport ON CPA_Accounts.CC_ENQUIRY_ID = CreditReport.CC_ENQUIRY_ID
                    WHERE
                        (STATUS_CODE_DESC LIKE '%Open%') AND (CreditReport.ApplicationID = @ApplicationID)
                )
                SELECT
                    COUNT(CPA_Account_ID) AS Total_Number_of_Open_Accounts,
                    ISNULL(SUM(INSTALMENT_AMOUNT), 0) AS Total_Installments_Amount,
                    ISNULL(SUM(CASE WHEN ARREARS_PERIOD > 0 THEN 1 ELSE 0 END), 0) AS Total_Accounts_in_Arrears,
                    ISNULL(SUM(CASE WHEN Number_of_Missed_Payments > 0 THEN 1 ELSE 0 END), 0) AS Accounts_With_Any_Missed_Payments,
                    ISNULL(MAX(Number_of_Missed_Payments), 0) AS Max_Missed_Payments_in_Portfolio
                FROM AccountMetrics;
            ";

            // 2. Salary/Income Metrics Query
            const string salaryMetricsSql = @"
                SELECT
                    COUNT(abt.Id) AS Number_of_Salary_Payments,
                    ISNULL(SUM(abt.AmountIn), 0) AS Total_Salary_Payments_Amount,
                    ISNULL(AVG(abt.AmountIn), 0) AS Average_Salary_Payment_Amount
                FROM ApplicationsBankTransactions abt
                INNER JOIN AffordabilityReport ar ON abt.AffordabilityReportId = ar.AffordabilityReportId
                WHERE (abt.Description LIKE N'%Salary%') AND (abt.ApplicationID = @ApplicationID) AND ar.Active = 1;
            ";

            // 3. Other Income Metrics Query
            const string otherIncomeMetricsSql = @"
                SELECT
                    COUNT(abt.Id) AS Number_of_Other_Income,
                    ISNULL(SUM(abt.AmountIn), 0) AS Total_Other_Income_Amount,
                    ISNULL(SUM(abt.AmountIn) / 3.0, 0) AS Average_Other_Income_Amount
                FROM ApplicationsBankTransactions abt
                INNER JOIN AffordabilityReport ar ON abt.AffordabilityReportId = ar.AffordabilityReportId
                WHERE (abt.Description LIKE N'%Other%') AND (abt.ApplicationID = @ApplicationID) AND ar.Active = 1;
            ";

            // 4. Debit Order/Expense Metrics Query
            const string debitOrderMetricsSql = @"
                SELECT
                    COUNT(abt.Id) AS Number_of_Debit_Order,
                    ISNULL(SUM(abt.AmountOut), 0) AS Total_Debit_Order_Amount,
                    ISNULL(SUM(abt.AmountOut) / 3.0, 0) AS Average_Debit_Order_Amount_Per_Month
                FROM ApplicationsBankTransactions abt
                INNER JOIN AffordabilityReport ar ON abt.AffordabilityReportId = ar.AffordabilityReportId
                WHERE (abt.Description LIKE N'%Debit%') AND (abt.ApplicationID = @ApplicationID) AND ar.Active = 1;
            ";

            // 5. Report Summary Query
            const string reportSummarySql = @"
                SELECT
                    ReportSummary.CCA_WorstMonthsArrears, ReportSummary.CCA_ActiveAccounts, ReportSummary.CCA_BalanceExposure,
                    ReportSummary.CCA_MonthlyInstallment, ReportSummary.CCA_CumulativeArrears, ReportSummary.HighestJudgement, ReportSummary.CCA_12M_Enquiries_by_client,
                    ReportSummary.CCA_12M_Positive_loans, ReportSummary.CCA_12M_Highest_months_in_arrears
                FROM CreditReport INNER JOIN
                     ReportSummary ON CreditReport.CC_ENQUIRY_ID = ReportSummary.CC_ENQUIRY_ID
                WHERE (CreditReport.ApplicationID = @ApplicationID);
            ";

            // --- NEW: 6. CompuScores Query ---
            const string compuScoresSql = @"
                SELECT
                    CompuScores.RISK_TYPE AS RiskType, CompuScores.SCORE AS Score, CompuScores.DECLINE_R_1 AS DeclineReason1,
                    CompuScores.DECLINE_R_2 AS DeclineReason2, CompuScores.DECLINE_R_3 AS DeclineReason3, CompuScores.DECLINE_R_4 AS DeclineReason4,
                    CompuScores.DECLINE_R_5 AS DeclineReason5
                FROM CreditReport INNER JOIN
                     CompuScores ON CreditReport.CC_ENQUIRY_ID = CompuScores.CC_ENQUIRY_ID
                WHERE (CreditReport.ApplicationID = @ApplicationID) AND (CompuScores.SCORE_TYPE = 'ct');
            ";

            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    var parameters = new { ApplicationID = applicationId };

                    // Execute Credit Metrics and map to DTO
                    var creditMetrics = await connection.QuerySingleOrDefaultAsync(creditMetricsSql, parameters);
                    if (creditMetrics != null)
                    {
                        dashboard.TotalNumberOfOpenAccounts = creditMetrics.Total_Number_of_Open_Accounts;
                        dashboard.TotalInstallmentsAmount = creditMetrics.Total_Installments_Amount;
                        dashboard.TotalAccountsInArrears = creditMetrics.Total_Accounts_in_Arrears;
                        dashboard.AccountsWithAnyMissedPayments = creditMetrics.Accounts_With_Any_Missed_Payments;
                        dashboard.MaxMissedPaymentsInPortfolio = creditMetrics.Max_Missed_Payments_in_Portfolio;
                    }

                    // Execute Salary Metrics
                    var salaryMetrics = await connection.QuerySingleOrDefaultAsync(salaryMetricsSql, parameters);
                    if (salaryMetrics != null)
                    {
                        dashboard.NumberOfSalaryPayments = salaryMetrics.Number_of_Salary_Payments;
                        dashboard.TotalSalaryPaymentsAmount = salaryMetrics.Total_Salary_Payments_Amount;
                        dashboard.AverageSalaryPaymentAmount = salaryMetrics.Average_Salary_Payment_Amount;
                    }

                    // Execute Other Income Metrics
                    var otherIncomeMetrics = await connection.QuerySingleOrDefaultAsync(otherIncomeMetricsSql, parameters);
                    if (otherIncomeMetrics != null)
                    {
                        dashboard.NumberOfOtherIncome = otherIncomeMetrics.Number_of_Other_Income;
                        dashboard.TotalOtherIncomeAmount = otherIncomeMetrics.Total_Other_Income_Amount;
                        dashboard.AverageOtherIncomeAmount = otherIncomeMetrics.Average_Other_Income_Amount;
                    }

                    // Execute Debit Order Metrics
                    var debitOrderMetrics = await connection.QuerySingleOrDefaultAsync(debitOrderMetricsSql, parameters);
                    if (debitOrderMetrics != null)
                    {
                        dashboard.NumberOfDebitOrder = debitOrderMetrics.Number_of_Debit_Order;
                        dashboard.TotalDebitOrderAmount = debitOrderMetrics.Total_Debit_Order_Amount;
                        dashboard.AverageDebitOrderAmountPerMonth = debitOrderMetrics.Average_Debit_Order_Amount_Per_Month;
                    }

                    // Execute Report Summary
                    var reportSummary = await connection.QuerySingleOrDefaultAsync(reportSummarySql, parameters);
                    if (reportSummary != null)
                    {
                        dashboard.CCAWorstMonthsArrears = reportSummary.CCA_WorstMonthsArrears;
                        dashboard.CCAActiveAccounts = reportSummary.CCA_ActiveAccounts;
                        dashboard.CCABalanceExposure = reportSummary.CCA_BalanceExposure;
                        dashboard.CCAMonthlyInstallment = reportSummary.CCA_MonthlyInstallment;
                        dashboard.CCACumulativeArrears = reportSummary.CCA_CumulativeArrears;
                        dashboard.HighestJudgement = reportSummary.HighestJudgement;
                        dashboard.CCA12MEnquiriesByClient = reportSummary.CCA_12M_Enquiries_by_client;
                        dashboard.CCA12MPositiveLoans = reportSummary.CCA_12M_Positive_loans;
                        dashboard.CCA12MHighestMonthsInArrears = reportSummary.CCA_12M_Highest_months_in_arrears;
                    }

                    // --- NEW: Execute CompuScores ---
                    var compuScores = await connection.QuerySingleOrDefaultAsync(compuScoresSql, parameters);
                    if (compuScores != null)
                    {
                        dashboard.RiskType = compuScores.RiskType;
                        dashboard.Score = compuScores.Score;
                        dashboard.DeclineReason1 = compuScores.DeclineReason1;
                        dashboard.DeclineReason2 = compuScores.DeclineReason2;
                        dashboard.DeclineReason3 = compuScores.DeclineReason3;
                        dashboard.DeclineReason4 = compuScores.DeclineReason4;
                        dashboard.DeclineReason5 = compuScores.DeclineReason5;
                    }
                }
                return dashboard;
            }
            catch (Exception ex)
            {
                // Log the exception (recommended) and return a default/empty DTO
                Console.WriteLine($"Error retrieving affordability dashboard for ID {applicationId}: {ex.Message}");
                return new AffordabilityDashboardDto();
            }
        }

        public async Task<ServiceResponse<AffordabilityVettingDto>> GetAffordabilityVettingAsync(int applicationId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<AffordabilityVettingDto>();
            var vettingDto = new AffordabilityVettingDto();

            // Note: Assuming "DefaultConnection" is your connection string name in appsettings.json
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    var sql = @"
SELECT * FROM AffordabilityReport WHERE ApplicationId = @ApplicationId AND Active = 1;
                        
                        SELECT        AffordabilityItemId, AffordabilityReportId, ItemType, Source, Date, Description, Amount, IsRecurring, IsManual, Notes, isDebit
FROM            AffordabilityItem
WHERE        (AffordabilityReportId =
                             (SELECT        AffordabilityReportId
                               FROM            AffordabilityReport
                               WHERE        (ApplicationId = @ApplicationId) AND Active = 1)) AND (ItemType <> N'DebitOrder')
union all
                        
SELECT       AffordabilityItemId, AffordabilityReportId, ItemType, Source, MAX(Date) AS Date, Description, AVG(Amount) AS Amount, IsRecurring, IsManual, Notes, isDebit
FROM            AffordabilityItem
GROUP BY  AffordabilityReportId, ItemType, Source, Description, Notes, IsRecurring, IsManual, AffordabilityItemId, IsDebit
HAVING        (AffordabilityReportId =
                             (SELECT        AffordabilityReportId
                               FROM            AffordabilityReport
                               WHERE        (ApplicationId = @ApplicationId) AND Active = 1)) AND (ItemType = N'DebitOrder')
Order by Date
                    ";

                    using (var multi = await connection.QueryMultipleAsync(sql, new { ApplicationId = applicationId }))
                    {
                        var report = await multi.ReadSingleOrDefaultAsync<AffordabilityReportDto>();
                        if (report == null)
                        {
                            response.Success = false;
                            response.Message = $"No affordability report found for ApplicationId {applicationId}.";
                            return response;
                        }
                        vettingDto.Report = report;

                        var items = await multi.ReadAsync<AffordabilityItemDto>();

                        // Sort the items into their respective lists
                        foreach (var item in items)
                        {
                            switch (item.ItemType)
                            {
                                case "Salary":
                                    vettingDto.SalaryItems.Add(item);
                                    break;
                                case "AdditionalIncome":
                                    vettingDto.AdditionalIncomeItems.Add(item);
                                    break;
                                case "MonthlyExpense":
                                    vettingDto.MonthlyExpenseItems.Add(item);
                                    break;
                                case "DebitOrder":
                                    vettingDto.DebitOrderItems.Add(item);
                                    break;
                                case "ExperianAccount":
                                    vettingDto.ExperianAccountItems.Add(item);
                                    break;
                            }
                        }
                    }
                }
                response.Data = vettingDto;
                response.Success = true;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving affordability vetting data: {ex.Message}";
                // TODO: Log the exception
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateAffordabilityReportAsync(int reportId, AffordabilityReportDto reportDto)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            var connectionString = _db.ConnectionString();

            try
            {
                // 1. Set the Vetting Date/Time to now

                // 2. Re-calculate surplus on the server to ensure consistency
                reportDto.FinalSurplus = reportDto.VettedFinalSalary + reportDto.VettedFinalAdditionalIncome -
                                         reportDto.VettedFinalExpenses - reportDto.VettedFinalDebitOrders -
                                         reportDto.LivingExpenses;

                // 3. Added VettingDateTime = @VettingDateTime to the SQL query
                var sql = @"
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

                using (var connection = new SqlConnection(connectionString))
                {
                    var affectedRows = await connection.ExecuteAsync(sql, new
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
                        // Explicitly mapping the ID from the method parameter
                        AffordabilityReportId = reportId,
                        // Handling potential nulls for the fields causing the error
                        VettedAmount = (object)reportDto.VettedAmount ?? DBNull.Value,
                        VettedInstallment = (object)reportDto.VettedInstallment ?? DBNull.Value,
                        VettedTerm = (object)reportDto.VettedTerm ?? DBNull.Value
                    });
                    if (affectedRows > 0)
                    {
                        bool vettingMatch = await CheckVettingVsPre(reportDto.ApplicationId.ToString());
                        if (vettingMatch)
                        {
                            await UpdateFinalAmount(reportDto.ApplicationId.ToString());
                        }
                        else
                        {
                            await UpdateFinalAmountClear(reportDto.ApplicationId.ToString());
                            await SubmitNotification(reportDto.ApplicationId.ToString(), "HH Revised Loan Offer");
                        }
                        response.Success = true;

                        try
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_VETTING_UPDATED",
                                vettingMatch ? "Affordability Vetting Completed" : "Affordability Vetting Completed (Revised Offer)",
                                "SMSWizardREST",
                                reportDto.ApplicationId,
                                user: Convert.ToString(reportDto.VettedByUserId),
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { reportId, reportDto.Status, reportDto.FinalSurplus, reportDto.FinalMaxInstallment, vettingMatch }));
                        }
                        catch { /* audit must never affect vetting */ }
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Report not found or not updated.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating report: {ex.Message}";
            }
            return response;
        }

        private async Task UpdateFinalAmountClear(string ApplicationId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            var connectionString = _db.ConnectionString();

            try
            {


                var sql = @"
                    UPDATE       ApplicationData
SET               FinalLoanAmount = NULL,FinalTerm = NULL ,FinalInstallment = NULL
WHERE        (ApplicationID = " + ApplicationId + ")";

                using (var connection = new SqlConnection(connectionString))
                {
                    var affectedRows = await connection.ExecuteAsync(sql, ApplicationId = ApplicationId);
                    if (affectedRows > 0)
                    {

                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Report not found or not updated.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating report: {ex.Message}";
                // TODO: Log the exception
            }
            //return response;
        }
        private async Task UpdateFinalAmount(string ApplicationId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            var connectionString = _db.ConnectionString();

            try
            {
                decimal loan = 0m;
                decimal interestRate = 0m;
                int term = 0;
                decimal installment = 0m;

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    var app = await connection.QueryFirstOrDefaultAsync<dynamic>(
                        "SELECT ISNULL(AgreedLoanAmount, 0) AS Loan, ISNULL(IntrestRate, 0) AS Rate, ISNULL(AgreedTerm, 0) AS Term, ISNULL(AgreedInstallment, 0) AS Installment FROM dbo.ApplicationData WHERE ApplicationID = @ApplicationID",
                        new { ApplicationID = Convert.ToInt64(ApplicationId) }
                    );
                    if (app != null)
                    {
                        loan = Convert.ToDecimal(app.Loan);
                        interestRate = Convert.ToDecimal(app.Rate);
                        term = Convert.ToInt32(app.Term);
                        installment = Convert.ToDecimal(app.Installment);
                    }
                }

                decimal dealTotalValue = SharedModels.Classes.LoanCalculator.GetDealTotalValue(loan, interestRate, term, installment);

                var sql = @"
                    UPDATE       ApplicationData
SET               FinalLoanAmount = AgreedLoanAmount,FinalTerm = AgreedTerm ,FinalInstallment = AgreedInstallment, DealTotalValue = @DealTotalValue
WHERE        (ApplicationID = @ApplicationID)";

                using (var connection = new SqlConnection(connectionString))
                {
                    var affectedRows = await connection.ExecuteAsync(sql, new { ApplicationID = Convert.ToInt64(ApplicationId), DealTotalValue = dealTotalValue });
                    if (affectedRows > 0)
                    {

                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Report not found or not updated.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating report: {ex.Message}";
                // TODO: Log the exception
            }
            //return response;
        }

        private async Task<bool> CheckVettingVsPre(string ApplicationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
 
SELECT        ApplicationData.ApplicationID, AffordabilityReport.FinalMaxInstallment,  ApplicationData.AgreedLoanAmount
FROM            AffordabilityReport INNER JOIN
                          ApplicationData ON AffordabilityReport.ApplicationId = ApplicationData.ApplicationID
WHERE        (ApplicationData.ApplicationID = " + ApplicationID + ") AND (AffordabilityReport.Active = 1)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
                try
                {
                    decimal finalMax = Convert.ToDecimal(dt.Rows[0]["FinalMaxInstallment"]);
                    decimal agreedLoan = Convert.ToDecimal(dt.Rows[0]["AgreedLoanAmount"]);
                    if (finalMax == agreedLoan)
                    {
                        return true;
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    return false;
                }
            }
        }
        public async Task<ServiceResponse<(AffordabilityItemDto newItem, int applicationId)>> AddAffordabilityItemAsync(AffordabilityItemDto itemDto)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<(AffordabilityItemDto, int)>();
            var connectionString = _db.ConnectionString();

            // Force it to be a manual addition
            itemDto.Source = "ManualAddition";
            itemDto.IsManual = true;

            var sql = @"
                INSERT INTO AffordabilityItem (
                    AffordabilityReportId, ItemType, Source, Date, 
                    Description, Amount, IsRecurring, IsManual, Notes
                )
                OUTPUT INSERTED.*
                VALUES (
                    @AffordabilityReportId, @ItemType, @Source, @Date, 
                    @Description, @Amount, @IsRecurring, @IsManual, @Notes
                );

                SELECT ApplicationId FROM AffordabilityReport 
                WHERE AffordabilityReportId = @AffordabilityReportId;
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var multi = await connection.QueryMultipleAsync(sql, itemDto))
                {
                    var newItem = await multi.ReadSingleAsync<AffordabilityItemDto>();
                    var applicationId = await multi.ReadSingleAsync<int>();

                    response.Data = (newItem, applicationId);
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error adding item: {ex.Message}";
                // TODO: Log the exception
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeleteAffordabilityItemAsync(int affordabilityItemId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            var connectionString = _db.ConnectionString();

            var sql = "DELETE FROM AffordabilityItem WHERE AffordabilityItemId = @AffordabilityItemId";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    var affectedRows = await connection.ExecuteAsync(sql, new { AffordabilityItemId = affordabilityItemId });
                    if (affectedRows > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Item not found or already deleted.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deleting item: {ex.Message}";
                // TODO: Log the exception
            }
            return response;
        }

        public async Task<IEnumerable<BankTransactionDto>> GetBankStatementAsync(int applicationId)
        {
            clsDatabase _db = new clsDatabase();
            const string sql = @"
                SELECT 
                    abt.ApplicationID, 
                    abt.TransactionDate, 
                    abt.Description, 
                    abt.AmountIn, 
                    abt.AmountOut, 
                    abt.Fee, 
                    abt.RunningTotal
                FROM 
                    ApplicationsBankTransactions abt
                INNER JOIN
                    AffordabilityReport ar ON abt.AffordabilityReportId = ar.AffordabilityReportId
                WHERE 
                    (abt.ApplicationID = @ApplicationId) AND ar.Active = 1
                ORDER BY 
                    abt.TransactionDate;";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    var transactions = await connection.QueryAsync<BankTransactionDto>(sql, new { ApplicationId = applicationId });
                    return transactions;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving bank statement for Application ID {applicationId}: {ex.Message}");
                return new List<BankTransactionDto>(); // Return empty list on error
            }
        }

        public async Task<IEnumerable<CreditReportAccountDto>> GetCreditReportAccountsAsync(int applicationId)
        {
            // User's provided query
            clsDatabase _db = new clsDatabase();
            const string sql = @"
                SELECT 
                    CPA_Accounts.SUBSCRIBER_NAME, 
                    CPA_Accounts.ACCOUNT_TYPE_DESC, 
                    CPA_Accounts.STATUS_CODE_DESC, 
                    CPA_Accounts.INSTALMENT_AMOUNT, 
                    CPA_Accounts.CURRENT_BAL, 
                    CPA_Accounts.OPEN_BAL, 
                    CPA_Accounts.LAST_PAYMENT_DATE, 
                    CPA_Accounts.PAYMENT_HISTORY_STATUS
                FROM 
                    CreditReport INNER JOIN
                    CPA_Accounts ON CreditReport.CC_ENQUIRY_ID = CPA_Accounts.CC_ENQUIRY_ID
                WHERE 
                    (CreditReport.ApplicationID = @ApplicationId) 
                ORDER BY 
                    CPA_Accounts.STATUS_CODE_DESC;";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    var accounts = await connection.QueryAsync<CreditReportAccountDto>(sql, new { ApplicationId = applicationId });
                    return accounts;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving credit report accounts for Application ID {applicationId}: {ex.Message}");
                return new List<CreditReportAccountDto>(); // Return empty list on error
            }
        }

        public async Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationFilesAsync(int applicationId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<IEnumerable<UploadedFileDto>>();
            try
            {
                const string sql = @"
               SELECT        ID AS FileId, DocumentType, FileName, DateUploaded, Error, URL, ErrorMessage, AiMessage, IsDeleted, Pro_Flash
FROM            ApplicationFiles
                WHERE (ApplicationID = @ApplicationID) AND (IsDeleted = 0 OR IsDeleted IS NULL)";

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


        public async Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationBankStatementFileAsync(int applicationId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<IEnumerable<UploadedFileDto>>();
            try
            {
                const string sql = @"
               SELECT        ID AS FileId, DocumentType, FileName, DateUploaded, Error, URL, ErrorMessage
FROM            ApplicationFiles
                WHERE (ApplicationID = @ApplicationID) AND (Error = 0) AND (DocumentType = 'Bank Statements')  AND (isdeleted = 0)";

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

        public async Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationPayslipFileAsync(int applicationId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<IEnumerable<UploadedFileDto>>();
            try
            {
                const string sql = @"
               SELECT        ID AS FileId, DocumentType, FileName, DateUploaded, Error, URL, ErrorMessage
FROM            ApplicationFiles
                WHERE (ApplicationID = @ApplicationID) AND (Error = 0) AND (DocumentType = 'Pay Slips / Letter from employer') AND (IsDeleted = 0 OR IsDeleted IS NULL)";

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
            clsDatabase _db = new clsDatabase();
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

        public async Task<ServiceResponse<int>> CreateNewApplicationTestAsync()
        {
            clsDatabase _db = new clsDatabase();
            string sql = @"INSERT INTO ApplicationData
                         (ApplicationID, Id_number, Firstname1, Surname, Nettsalary, AdditionalIncome, DebtReviewYes, DebtReviewNo, Phone_cell, Dealer_code, CreatedByUserID, DateApplyed, Test)
VALUES        (@ApplicationID,'0','Test','Test',0,0, 'False', 'True','0', '0', '0', GETDATE(), 1)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var command = new SqlCommand(sql, connection))
                {
                    clsDatabase _clsDatabase = new clsDatabase();
                    DateTime now = DateTime.Now;
                    string ApplicationID = _clsDatabase.Get_NextNo("TestAppID", "1", 8); ;
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);


                    await connection.OpenAsync();
                    try
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        ServiceResponse<int> serviceResponse = new ServiceResponse<int>();
                        serviceResponse.Data = Convert.ToInt32(ApplicationID);
                        serviceResponse.Success = true;
                        serviceResponse.Message = "Application File Created successfully.";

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



        public async Task<ServiceResponse<bool>> DeleteApplicationFileAsync(long fileId, string UserID)
        {
            clsDatabase _db = new clsDatabase();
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

        public async Task<ServiceResponse<bool>> ResubmitApplicationFileAsync(long fileId)
        {
            clsDatabase _db = new clsDatabase();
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

        public async Task<ServiceResponse<bool>> ResetError(long fileId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string getJsonSql = "SELECT GeminiJson FROM ApplicationFiles WHERE ID = @ID";
                        string geminiJson = await connection.QueryFirstOrDefaultAsync<string>(getJsonSql, new { ID = fileId }, transaction: transaction);

                        if (!string.IsNullOrEmpty(geminiJson))
                        {
                            try
                            {
                                var auditRegex = new System.Text.RegularExpressions.Regex(@"(""audit""\s*:\s*\{[^}]*\})");
                                geminiJson = auditRegex.Replace(geminiJson, match =>
                                {
                                    var auditBlock = match.Value;
                                    auditBlock = System.Text.RegularExpressions.Regex.Replace(auditBlock, @"""auditStatus""\s*:\s*""Failed""", @"""auditStatus"":""Pass""");
                                    auditBlock = System.Text.RegularExpressions.Regex.Replace(auditBlock, @"""message""\s*:\s*""[^""]*""", @"""message"":""""");
                                    return auditBlock;
                                });
                            }
                            catch (Exception)
                            {
                                // In case Regex fails, fall back to basic replacement
                                geminiJson = geminiJson.Replace("\"auditStatus\":\"Failed\"", "\"auditStatus\":\"Pass\"")
                                                       .Replace("\"auditStatus\": \"Failed\"", "\"auditStatus\": \"Pass\"");
                            }
                        }

                        string updateFileSql = @"
                    UPDATE ApplicationFiles
                    SET Error = 0, 
                        AIMessage = ErrorMessage, 
                        ErrorMessage = null,
                        isOCR = 0,
                        IsProcessing = 0,
                        GeminiJson = @GeminiJson
                    WHERE ID = @ID";

                        // Pass the transaction into the Dapper call
                        int affectedRows = await connection.ExecuteAsync(updateFileSql, new { ID = fileId, GeminiJson = geminiJson }, transaction: transaction);

                        // IMPORTANT: You must commit the transaction
                        transaction.Commit();

                        response.Success = true;
                        response.Data = affectedRows > 0;
                        response.Message = affectedRows > 0 ? "Error reset successfully." : "File ID not found.";
                    }
                    catch (Exception ex)
                    {
                        // Rollback is good practice, though it happens automatically on failure if not committed
                        transaction.Rollback();
                        response.Success = false;
                        response.Data = false;
                        response.Message = $"Error resetting file error: {ex.Message}";
                    }
                }
            }
            return response;
        }

        public async Task<ServiceResponse<ApprovalStatusDto>> SubmitApprovalAsync(ApprovalRequestDto request)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<ApprovalStatusDto>();

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                // 1. Check if user already approved
                string checkSql = "SELECT COUNT(*) FROM ApplicationApprovals WHERE ApplicationID = @AppID AND UserID = @UserID";
                int existing = await connection.ExecuteScalarAsync<int>(checkSql, new { AppID = request.ApplicationID, UserID = request.UserID });

                if (existing > 0)
                {
                    response.Success = false;
                    response.Message = "You have already approved this application.";
                    return response;
                }

                // 2. Insert Approval
                string insertSql = @"INSERT INTO ApplicationApprovals (ApplicationID, UserID, UserName, ApprovalType, DateApproved) 
                                     VALUES (@AppID, @UserID, @UserName, @Type, GETDATE())";
                await connection.ExecuteAsync(insertSql, new
                {
                    AppID = request.ApplicationID,
                    UserID = request.UserID,
                    UserName = request.UserName,
                    Type = request.ApprovalType
                });
                ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                {
                    ApplicationID = request.ApplicationID,
                    StepName = "Application Approved",
                    StartDate = DateTime.Now,
                    Status = "Inprogress",
                    Notes = $"Application Approved by: " + await GetUserName(request.UserID)
                };
                await CreateProgressLogEntryAsync(progressLogDto);

                SharedModels.Classes.SystemEventLogger.Log(
                    "APP_APPROVAL_SUBMITTED",
                    "Approval Submitted",
                    "SMSWizardREST",
                    request.ApplicationID,
                    user: Convert.ToString(request.UserID),
                    details: Newtonsoft.Json.JsonConvert.SerializeObject(new { request.ApprovalType, request.UserName }));

                // 3. Check Rules and Update Application Status
                return await CheckAndFinalizeApproval(connection, request.ApplicationID, request.UserID);
            }
        }

        private async Task<string> GetUserName(string UserID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"

SELECT       ID, PName, PWord, Email, Role, case when approvertype is null then '' else approvertype end as approvertype
FROM            PWords
WHERE        (ID = '" + UserID + @"') 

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
                return dt.Rows[0]["PName"].ToString();
            }
        }

        public async Task<ServiceResponse<ApprovalStatusDto>> GetApprovalStatusAsync(int applicationId, string currentUserId)
        {
            clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                return await CheckAndFinalizeApproval(connection, applicationId, currentUserId);
            }
        }

        private async Task<ServiceResponse<ApprovalStatusDto>> CheckAndFinalizeApproval(IDbConnection connection, int applicationId, string currentUserId)
        {
            var status = new ApprovalStatusDto();

            // 1. Get Application Loan Amount
            // Note: Assuming FinalLoanAmount is the field. If null, check AgreedLoanAmount or Loan_amount.
            // Adapting logic to check "DealTotalValue" or "FinalLoanAmount" as per your DTOs.
            string appSql = "SELECT ISNULL(FinalLoanAmount, ISNULL(AgreedLoanAmount, 0)) FROM ApplicationData WHERE ApplicationID = @AppID";
            decimal loanAmount = await connection.ExecuteScalarAsync<decimal>(appSql, new { AppID = applicationId });

            // 2. Get Current Approvals - Joined with PWords to get Role
            string approvalSql = @"
                SELECT        aa.ApprovalID, aa.ApplicationID, aa.UserID, pw.PName as UserName, aa.ApprovalType, aa.DateApproved, pw.Role AS UserRole, pw.ApproverType AS UserType
FROM            ApplicationApprovals AS aa LEFT OUTER JOIN
                         PWords AS pw ON aa.UserID = pw.ID
                WHERE aa.ApplicationID = @AppID";
            var approvalsList = (await connection.QueryAsync<dynamic>(approvalSql, new { AppID = applicationId })).ToList();

            status.ApprovalsCount = approvalsList.Count;

            foreach (var apprv in approvalsList)
            {
                status.ApprovalHistory.Add(new ApprovalHistoryDto
                {
                    UserID = apprv.UserID,
                    UserName = apprv.UserName,
                    ApprovalType = apprv.ApprovalType,
                    DateApproved = apprv.DateApproved
                });
            }

            // Filter counts based on the new logic:
            // An Admin counts as 'Above' or 'Below' but only one at a time.
            int admins = approvalsList.Count(a => (string)a.UserRole == "Admin");
            int strictAbove = approvalsList.Count(a => (string)a.UserRole != "Admin" && ((string)a.ApprovalType == "Above10" || (string)a.UserType == "Above10"));
            int strictBelow = approvalsList.Count(a => (string)a.UserRole != "Admin" && ((string)a.ApprovalType == "Below10" || (string)a.UserType == "Below10"));

            status.Below10Count = strictBelow + Math.Max(0, admins - (strictAbove > 0 ? 0 : 1));
            status.Above10Count = strictAbove + (admins > 0 && strictAbove == 0 ? 1 : 0);
            status.HasCurrentUserApproved = approvalsList.Any(a => a.UserID == currentUserId);

            // 3. Evaluate Rules
            bool isApproved = false;
            string statusMsg = "";

            if (loanAmount <= 10000)
            {
                // Rule: Any 2 approvals
                status.RequiredApprovals = 2;
                if (status.ApprovalsCount >= 2)
                {
                    isApproved = true;
                    statusMsg = "Fully Approved (< 10k)";
                }
                else
                {
                    statusMsg = $"Pending: {status.ApprovalsCount}/2 Approvals received.";
                }
            }
            else
            {
                // Rule: 2 from Below10 AND 1 from Above10 (Total 3)
                // Admin can fill either slot.
                status.RequiredApprovals = 3;

                bool hasEnoughAbove = (strictAbove + admins) >= 1;
                // Below slots can be filled by strict Below10 users, plus any Admins NOT already filling the Above slot.
                bool hasEnoughBelow = (strictBelow + Math.Max(0, admins - (strictAbove > 0 ? 0 : 1))) >= 2;

                if (hasEnoughBelow && hasEnoughAbove && status.ApprovalsCount >= 3)
                {
                    isApproved = true;
                    statusMsg = "Fully Approved (> 10k)";
                }
                else
                {
                    statusMsg = $"Pending: Need 2 'Below10' (Have {status.Below10Count}) and 1 'Above10' (Have {status.Above10Count}).";
                }
            }

            status.IsFullyApproved = isApproved;
            status.Message = statusMsg;

            // 4. Update Application Data if Fully Approved
            if (isApproved)
            {
                await SubmitNotification(applicationId.ToString(), "HUB APP Deal Approved Detailed");
                // Check if already marked as 'A' to avoid redundant updates
                string checkStatusSql = "SELECT Appr_Decl FROM ApplicationData WHERE ApplicationID = @AppID";
                string currentStatus = await connection.ExecuteScalarAsync<string>(checkStatusSql, new { AppID = applicationId });

                if (currentStatus != "A")
                {

                    string updateSql = "UPDATE ApplicationData SET Appr_Decl = 'A', Reason = 'Fully Approved via Workflow', ApprovedDatetime = GETDATE() WHERE ApplicationID = @AppID";
                    await connection.ExecuteAsync(updateSql, new { AppID = applicationId });

                    // Create Final Approved Deal Audit Log
                    await CreateFinalApprovalAuditLogAsync(applicationId, connection);

                    ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                    {
                        ApplicationID = applicationId,
                        StepName = "Application fully Approved",
                        StartDate = DateTime.Now,
                        Status = "Approved",
                        Notes = $"Fully Approved via Workflow "
                    };

                    await CreateProgressLogEntryAsync(progressLogDto);
                }
            }

            return new ServiceResponse<ApprovalStatusDto> { Data = status, Success = true };
        }

        private async Task CreateFinalApprovalAuditLogAsync(int applicationId, IDbConnection connection)
        {
            try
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

                // 3. Insert into LoanAgreementAudit table directly
                string auditSql = @"
                    INSERT INTO [dbo].[LoanAgreementAudit] 
                    ([ApplicationID], [Amount], [Term], [Installment], [UpdateType], [UpdateDateTime], [UserID])
                    VALUES 
                    (@ApplicationId, @Amount, @Term, @Installment, 'Final APPROVED deal', GETDATE(), @UserID)";

                await connection.ExecuteAsync(auditSql, new
                {
                    ApplicationId = applicationId,
                    Amount = amount,
                    Term = term,
                    Installment = installment,
                    UserID = string.IsNullOrEmpty(approverNames) ? "System" : approverNames
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating final approval audit log: {ex.Message}");
            }
        }

        private async Task SubmitNotification(string ApplicationID, string NotificationName)
        {

            var request = new RestRequest($"PostApplicationNotification?ApplicationID={ApplicationID}&TemplateName={NotificationName}&CellNo={"123"}&Button={true}&Par1={"1234"}", Method.Post);
            // request.AddHeader("Authorization", "Bearer " + ((await localStorage.GetAsync<LoginResponceModel>("sessionState")).Value).Token);
            request.AddHeader("accept", "application/json");

            try
            {
                RestClient _restClient = new RestClient(_configuration.GetConnectionString("HeroHubServerUrl"));
                var response = await _restClient.ExecuteAsync(request);
                if (response.IsSuccessful)
                {

                }
            }
            catch
            {

            }
        }

        public async Task<ServiceResponse<bool>> UpdateAffordabilityItemIsDebitAsync_New(int affordabilityItemId, bool isDebit)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            var connectionString = _db.ConnectionString();

            // This SQL updates the item, then recalculates the Report totals based on all 'IsDebit' income items
            const string sql = @"
        -- 1. Update the specific item
        UPDATE AffordabilityItem SET isDebit = @IsDebit WHERE AffordabilityItemId = @AffordabilityItemId;

        -- 2. Get the Report ID for this item
        DECLARE @ReportId INT;
        SELECT @ReportId = AffordabilityReportId FROM AffordabilityItem WHERE AffordabilityItemId = @AffordabilityItemId;

        IF @ReportId IS NOT NULL
        BEGIN
            -- 3. Calculate new total for Additional Income (where isDebit = 1)
            DECLARE @NewAdditionalTotal DECIMAL(18,2);
            SELECT @NewAdditionalTotal = ISNULL(SUM(Amount), 0) 
            FROM AffordabilityItem 
            WHERE AffordabilityReportId = @ReportId AND ItemType = 'AdditionalIncome' AND IsDebit = 1;

            -- 4. Update the Report totals and Recalculate FinalSurplus
            UPDATE AffordabilityReport
            SET 
                VettedFinalAdditionalIncome = @NewAdditionalTotal,
                FinalSurplus = (VettedFinalSalary + @NewAdditionalTotal) - (VettedFinalExpenses + VettedFinalDebitOrders + LivingExpenses)
            WHERE AffordabilityReportId = @ReportId;
        END";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    var affectedRows = await connection.ExecuteAsync(sql, new { IsDebit = isDebit, AffordabilityItemId = affordabilityItemId });

                    if (affectedRows > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Item and Report totals updated successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Item not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating item and report: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateAffordabilityItemIsDebitAsync(int affordabilityItemId, bool isDebit)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            var connectionString = _db.ConnectionString();

            var sql = "UPDATE AffordabilityItem SET isDebit = @IsDebit WHERE AffordabilityItemId = @AffordabilityItemId";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    var affectedRows = await connection.ExecuteAsync(sql, new { IsDebit = isDebit, AffordabilityItemId = affordabilityItemId });
                    if (affectedRows > 0)
                    {
                        response.Success = true;
                        response.Data = true;
                        response.Message = "Item updated successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Item not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating item: {ex.Message}";
            }
            return response;
        }

        private async Task UpdateVettingAffordability()
        {

        }

        // Add this inside ApplicationsService class

        public async Task<ServiceResponse<bool>> UpdateApplicationFileAsync(long fileId, string ApplicationID, IFormFile file)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            try
            {
                // 1. Retrieve the original record with AI metadata and OCR status
                string selectSql = @"SELECT DocumentType, FileName, AiMessage, ErrorMessage 
                             FROM ApplicationFiles WHERE ID = @ID";

                UploadedFileDto original;
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    original = await connection.QueryFirstOrDefaultAsync<UploadedFileDto>(selectSql, new { ID = fileId });
                }

                if (original == null) return new ServiceResponse<bool> { Success = false, Message = "Original file record not found." };

                // 2. Physical File Operations: Create a NEW file to avoid "Access Denied" locks
                var appFolder = Path.Combine(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Applications", ApplicationID);
                if (!Directory.Exists(appFolder)) Directory.CreateDirectory(appFolder);

                var newUniqueName = Guid.NewGuid().ToString() + "_EDITED_" + original.FileName;
                var filePath = Path.Combine(appFolder, newUniqueName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // 3. Database Transaction: Archive old, Insert new with isOCR = 1
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    using (var transaction = connection.BeginTransaction())
                    {
                        // Soft delete the old record
                        await connection.ExecuteAsync("UPDATE ApplicationFiles SET IsDeleted = 1 WHERE ID = @ID", new { ID = fileId }, transaction);

                        // Insert new record: Transfer AiMessage and set isOCR = 1 to prevent re-scanning
                        string insertSql = @"
                    INSERT INTO ApplicationFiles 
                    (ApplicationID, DocumentType, URL, FileName, DateUploaded, Error, IsDeleted, AiMessage, ErrorMessage, isOCR)
                    VALUES 
                    (@AppID, @DocType, @URL, @FileName, GETDATE(), 0, 0, @AiMsg, @ErrLog, 1)";

                        var newUrl = $@"https://smswizard.challenorfinance.co.za/documents/Applications/{ApplicationID}/{newUniqueName}";

                        await connection.ExecuteAsync(insertSql, new
                        {
                            AppID = ApplicationID,
                            DocType = original.DocumentType,
                            URL = newUrl,
                            FileName = original.FileName,
                            AiMsg = original.AiMessage, // Preserved from original
                            ErrLog = original.ErrorMessage // Preserved from original
                        }, transaction);

                        transaction.Commit();
                    }
                }

                // 4. Log the action in the Progress Log
                ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                {
                    ApplicationID = decimal.Parse(ApplicationID),
                    StepName = "File Edited",
                    StartDate = DateTime.Now,
                    Status = "Completed",
                    Notes = $"User edited {original.DocumentType}. Original file ID: {fileId} archived."
                };
                await CreateProgressLogEntryAsync(progressLogDto); //

                response.Success = true;
                response.Message = "File updated, metadata transferred, and OCR marked as complete.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Internal Error: {ex.Message}";
            }

            return response;
        }

        public async Task<ServiceResponse<bool>> UpdateApplicationFileAsyncOld(long fileId, string ApplicationID, IFormFile file)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            try
            {
                string sql = "SELECT ApplicationID, FileName, URL FROM ApplicationFiles WHERE ID = @ID";
                UploadedFileDto fileInfo = null;

                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    fileInfo = await connection.QueryFirstOrDefaultAsync<UploadedFileDto>(sql, new { ID = fileId });
                }

                if (fileInfo == null)
                {
                    response.Success = false;
                    response.Message = "Original file record not found.";
                    return response;
                }

                // Reconstruct the physical path (Matches your CreateApplicationImgAsync logic)
                // Note: Ensure this path logic matches your server's folder structure exactly
                var appFolder = Path.Combine(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Applications", ApplicationID);

                // We use the original filename to overwrite it
                // If the URL in DB has a GUID prefix, you might need to extract the exact filename from the URL or store the physical path in the DB.
                // Assuming 'FileName' in DB or the URL contains the unique name:
                var uniqueFileName = Path.GetFileName(fileInfo.URL);
                var filePath = Path.Combine(appFolder, uniqueFileName);

                if (!Directory.Exists(appFolder))
                {
                    Directory.CreateDirectory(appFolder);
                }

                if (!File.Exists(filePath))
                {
                    // Fallback if we can't find the exact file, try searching or just use the logical path
                    // For safety, let's try to just write to the reconstructed path
                }

                using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await file.CopyToAsync(stream);
                }

                // Optional: Update the 'DateUploaded' to show it was modified
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.ExecuteAsync("UPDATE ApplicationFiles SET DateUploaded = GETDATE() WHERE ID = @ID", new { ID = fileId });
                }

                response.Success = true;
                response.Message = "File updated successfully.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating file: {ex.Message}";
            }

            return response;
        }

        public async Task<IEnumerable<ApplicationWizardDetailDto>> GetApplicationWizardDetailsAsync(DateTime dateFrom, DateTime dateTo)
        {
            clsDatabase _db = new clsDatabase();
            const string sql = @"-- Full Report Query with Sales Hierarchy
WITH UserHierarchyPaths AS (
    SELECT 
        ID AS StartUserID,
        ID AS CurrentUserID,
        Role AS CurrentRole,
        IsSubRep,
        0 AS Level
    FROM dbo.PWords
    
    UNION ALL
    
    SELECT 
        uhp.StartUserID,
        parent.ID AS CurrentUserID,
        parent.Role AS CurrentRole,
        parent.IsSubRep,
        uhp.Level + 1 AS Level
    FROM UserHierarchyPaths uhp
    INNER JOIN dbo.UserHierarchy uh ON uhp.CurrentUserID = uh.ChildID
    INNER JOIN dbo.PWords parent ON uh.ParentID = parent.ID
    WHERE (uhp.CurrentRole <> 'Rep' OR ISNULL(uhp.IsSubRep, 0) = 1) AND uhp.Level < 10
),
HierarchyMap AS (
    SELECT 
        StartUserID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 0 THEN CurrentUserID END) AS RepInternalID,
        MAX(CASE WHEN CurrentRole = 'Rep' AND ISNULL(IsSubRep, 0) = 1 THEN CurrentUserID END) AS SubRepInternalID,
        MAX(CASE WHEN CurrentRole = 'Dealer' THEN CurrentUserID END) AS DealerInternalID
    FROM UserHierarchyPaths
    GROUP BY StartUserID
)

SELECT 
    ad.ApplicationID,
    ad.Firstname1 + ' ' + ad.Surname AS ClientName,
    ad.Id_number,
    ad.Permanent_contract,
    ad.DateApplyed,
    ad.Appr_Decl,
    ad.Reason,
    ad.AgreedInstallment,
    ad.Authno,
    ad.ApprovedDatetime,

    subRepInfo.RepID AS SubRepId,
    subRepInfo.PName AS SubRepName,

    CASE 
        WHEN startingUser.Role NOT IN ('Dealer', 'Rep') THEN startingUser.ConsultentID 
        ELSE NULL 
    END AS ConsultantID, 
    CASE 
        WHEN startingUser.Role NOT IN ('Dealer', 'Rep') THEN startingUser.PName 
        ELSE NULL 
    END AS ConsultantName,

    dealerInfo.DealerID AS DealerID,
    dealerInfo.PName AS DealerName,

    repInfo.RepID AS RepID,
    repInfo.PName AS RepName,

    ISNULL(au.UploadedDocsError, 0) AS UploadedDocsError,
    ISNULL(au.AdditionalInfoError, 0) AS AdditionalInfoError,
    CASE WHEN ad.EmployerName IS NOT NULL AND ad.BankName IS NOT NULL THEN 1 ELSE 0 END AS IsDataCaptured,
    ISNULL(ad.EmploymentConfirmed, 0) AS EmploymentConfirmed,
    ISNULL(ad.ClientConfirmed, 0) AS ClientConfirmed,
    ar.Status AS AffordabilityStatus,
    CASE WHEN ad.CustomerSig IS NULL THEN 0 ELSE 1 END AS Signed,
    
    (SELECT COUNT(DISTINCT DocumentType) FROM ApplicationFiles AS af 
     WHERE (ApplicationID = ad.ApplicationID) AND (IsDeleted = 0) 
     AND (DocumentType IN ('Bank Statements', 'ID Document', 'Pay Slips / Letter from employer'))) AS RequiredDocsCount,
    
    ad.PreApproveSurplus AS PreApprovedAmount,
    ad.CCFinalAmount AS CustomerConfirmationChangedAmount,
    ar.VettedFinalSalary,
    ar.VettedFinalAdditionalIncome,
    ar.VettedFinalDebitOrders,
    (ISNULL(ar.VettedFinalExpenses, 0) + 
     ISNULL((SELECT SUM(ca.INSTALMENT_AMOUNT) FROM CPA_Accounts ca 
             INNER JOIN CreditReport cr ON ca.CC_ENQUIRY_ID = cr.CC_ENQUIRY_ID 
             WHERE cr.ApplicationID = ad.ApplicationID AND ca.STATUS_CODE_DESC = 'OPEN/CURRENT'), 0) +
     ISNULL((SELECT SUM(na.INSTALMENT_AMOUNT) FROM NLR_Accounts na 
             INNER JOIN CreditReport cr ON na.CC_ENQUIRY_ID = cr.CC_ENQUIRY_ID 
             WHERE cr.ApplicationID = ad.ApplicationID AND na.STATUS_CODE_DESC = 'OPEN/CURRENT'), 0)
    ) AS VettedFinalExpenses,
    TRY_CAST(ad.Nettsalary AS DECIMAL(18,2)) AS Nettsalary,
    TRY_CAST(ad.AdditionalIncome AS DECIMAL(18,2)) AS AdditionalIncome,
    ad.Address1,
    ad.Address2,
    ad.Suburb,
    ad.City,
    ad.Province,
    ad.Postcode,
    TRY_CAST(ad.RentAmount AS DECIMAL(18,2)) AS RentAmount,
    ad.Phone_cell,
    ad.CustomerEmail,
    ad.Sex,

    (SELECT TOP 1 psr.Score FROM PersonScoreResult psr 
     INNER JOIN PersonScoreReport psrp ON psr.PersonScoreReportID = psrp.PersonScoreReportID 
     WHERE psrp.ApplicationID = CAST(ad.ApplicationID AS NVARCHAR(100)) AND psr.ResultType = 'SRC' 
     ORDER BY psrp.ReportDate DESC) AS CreditScore,

    ISNULL((SELECT SUM(ca.INSTALMENT_AMOUNT) FROM CPA_Accounts ca 
     INNER JOIN CreditReport cr ON ca.CC_ENQUIRY_ID = cr.CC_ENQUIRY_ID 
     WHERE cr.ApplicationID = ad.ApplicationID AND ca.STATUS_CODE_DESC = 'OPEN/CURRENT'), 0) AS CPA_Instalment,
    
    ISNULL((SELECT SUM(na.INSTALMENT_AMOUNT) FROM NLR_Accounts na 
     INNER JOIN CreditReport cr ON na.CC_ENQUIRY_ID = cr.CC_ENQUIRY_ID 
     WHERE cr.ApplicationID = ad.ApplicationID AND na.STATUS_CODE_DESC = 'OPEN/CURRENT'), 0) AS NLR_Instalment,
    
    ar.FinalSurplus,
    startingUser.Min_Score,
    
    CASE WHEN ad.Appr_Decl IN ('D', 'C') THEN ad.Reason ELSE NULL END AS Declined_Reason,
    
    ad.AgreedLoanAmount,
    ad.AgreedTerm,
    ar.FinalMaxInstallment AS Vetted_Revised_Offer,
    ad.FinalLoanAmount AS FinalAmount,
    ad.FinalInstallment,
    ad.FinalTerm,
    ad.ROFinalAmount,
    ad.ROFinalInstallment,
    ad.ROFinalTerms,
    ad.CCFinalAmount,
    ad.CCFinalInstallment,
    ad.CCFinalTerms,
    startingUser.Contact as ContactPerson,
    ad.MonthEnd,
    ad.DeclineBy

FROM ApplicationData AS ad
LEFT OUTER JOIN ApplicationUpdates AS au ON ad.ApplicationID = au.ApplicationID
LEFT OUTER JOIN AffordabilityReport AS ar ON ad.ApplicationID = ar.ApplicationId and ar.Active = 1

LEFT JOIN [dbo].[PWords] startingUser
    ON CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.ConsultentID AS VARCHAR(50))
    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.DealerID AS VARCHAR(50))
    OR CAST(ad.Dealer_code AS VARCHAR(50)) = CAST(startingUser.RepID AS VARCHAR(50))

LEFT JOIN HierarchyMap hm ON startingUser.ID = hm.StartUserID

LEFT JOIN [dbo].[PWords] repInfo ON hm.RepInternalID = repInfo.ID
LEFT JOIN [dbo].[PWords] subRepInfo ON hm.SubRepInternalID = subRepInfo.ID
LEFT JOIN [dbo].[PWords] dealerInfo ON hm.DealerInternalID = dealerInfo.ID

WHERE (ad.Firstname1 <> 'Test')
  AND ad.DateApplyed >= @DateFrom
  AND ad.DateApplyed <= @DateTo

ORDER BY ad.DateApplyed DESC";
;

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                return await connection.QueryAsync<ApplicationWizardDetailDto>(sql, new
                {
                    DateFrom = dateFrom.Date,
                    DateTo = dateTo.Date.AddDays(1).AddTicks(-1)
                });
            }
        }

        public async Task<ServiceResponse<List<AffordabilityReportDto>>> GetAffordabilityReportsListAsync(int applicationId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<AffordabilityReportDto>>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = @"
                        SELECT * 
                        FROM AffordabilityReport 
                        WHERE ApplicationId = @ApplicationId
                        ORDER BY ReportDate DESC";
                    var reports = await connection.QueryAsync<AffordabilityReportDto>(sql, new { ApplicationId = applicationId });
                    response.Data = reports.ToList();
                    response.Success = true;
                    response.Message = "Reports list retrieved successfully.";
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving affordability reports list: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> ActivateAffordabilityReportAsync(int applicationId, int reportId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            // Deactivate all reports for this application
                            string deactivateSql = "UPDATE AffordabilityReport SET Active = 0 WHERE ApplicationId = @ApplicationId";
                            await connection.ExecuteAsync(deactivateSql, new { ApplicationId = applicationId }, transaction);

                            // Activate the specified report
                            string activateSql = "UPDATE AffordabilityReport SET Active = 1 WHERE AffordabilityReportId = @ReportId";
                            int affected = await connection.ExecuteAsync(activateSql, new { ReportId = reportId }, transaction);

                            if (affected > 0)
                            {
                                transaction.Commit();
                                response.Data = true;
                                response.Success = true;
                                response.Message = "Report activated successfully.";

                                SharedModels.Classes.SystemEventLogger.Log(
                                    "APP_VETTING_ACTIVATED",
                                    "Affordability Report Activated",
                                    "SMSWizardREST",
                                    applicationId,
                                    details: "{\"reportId\":" + reportId + "}");
                            }
                            else
                            {
                                transaction.Rollback();
                                response.Success = false;
                                response.Message = "Report not found or could not be activated.";
                            }
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error activating affordability report: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> DeactivateAffordabilityReportAsync(int reportId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = "UPDATE AffordabilityReport SET Active = 0 WHERE AffordabilityReportId = @ReportId";
                    int affected = await connection.ExecuteAsync(sql, new { ReportId = reportId });
                    if (affected > 0)
                    {
                        response.Data = true;
                        response.Success = true;
                        response.Message = "Report deactivated successfully.";
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Report not found or already inactive.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deactivating affordability report: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<bool>> CreateManualAffordabilityReportAsync(long applicationId)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Mark files with DocumentType = 'Bank Statements' as isOCR = 1, IsProcessing = 0, Error = 0, ErrorMessage = NULL
                        string updateFilesSql = @"
                            UPDATE ApplicationFiles 
                            SET isOCR = 1, 
                                IsProcessing = 0, 
                                Error = 0, 
                                ErrorMessage = NULL 
                            WHERE ApplicationID = @ApplicationId 
                              AND DocumentType = 'Bank Statements' 
                              AND (IsDeleted = 0 OR IsDeleted IS NULL)";
                        
                        await connection.ExecuteAsync(updateFilesSql, new { ApplicationId = applicationId }, transaction: transaction);

                        // 2. Deactivate any existing active affordability reports for this application
                        string deactivateSql = @"
                            UPDATE AffordabilityReport 
                            SET Active = 0 
                            WHERE ApplicationId = @ApplicationId 
                              AND Active = 1";
                        
                        await connection.ExecuteAsync(deactivateSql, new { ApplicationId = applicationId }, transaction: transaction);

                        // 3. Generate a new AffordabilityReportId using Get_NextNo
                        string newReportIdStr = _db.Get_NextNo("AfordabilityR", "", 0);
                        int newReportId = Convert.ToInt32(newReportIdStr);

                        // 4. Insert the new active affordability report header with Status = 'InProgress'
                        string insertReportSql = @"
                            INSERT INTO AffordabilityReport
                            (AffordabilityReportId, ApplicationId, ReportDate, Status, Active, 
                             VettedFinalSalary, VettedFinalAdditionalIncome, VettedFinalExpenses, VettedFinalDebitOrders, 
                             LivingExpenses, FinalSurplus, FinalMaxInstallment, VettingDateTime)
                            VALUES
                            (@ReportId, @ApplicationId, GETDATE(), 'InProgress', 1, 
                             0, 0, 0, 0, 
                             0, 0, 0, GETDATE())";

                        await connection.ExecuteAsync(insertReportSql, new { ReportId = newReportId, ApplicationId = applicationId }, transaction: transaction);

                        // 5. Copy Experian CPA Accounts
                        string copyCpaSql = @"
                            INSERT INTO [dbo].[AffordabilityItem] 
                            (AffordabilityReportId, ItemType, Source, Date, Description, Amount, isRecurring, isManual, Notes, IsDebit)
                            SELECT @ReportId, 'ExperianAccount', 'Experian', CPA_Accounts.OPEN_DATE, CPA_Accounts.SUBSCRIBER_NAME, CPA_Accounts.INSTALMENT_AMOUNT, 1, 0, NULL, 0
                            FROM CreditReport 
                            INNER JOIN CPA_Accounts ON CreditReport.CC_ENQUIRY_ID = CPA_Accounts.CC_ENQUIRY_ID 
                            WHERE CreditReport.ApplicationID = @ApplicationId 
                              AND (CPA_Accounts.STATUS_CODE_DESC = 'OPEN/CURRENT' OR CPA_Accounts.STATUS_CODE_DESC = 'TERMS EXTENDED') 
                              AND (NOT(CPA_Accounts.SUBSCRIBER_NAME LIKE '%Challenor%'))";

                        await connection.ExecuteAsync(copyCpaSql, new { ReportId = newReportId, ApplicationId = applicationId }, transaction: transaction);

                        // 6. Copy Experian NLR Accounts
                        string copyNlrSql = @"
                            INSERT INTO [dbo].[AffordabilityItem] 
                            (AffordabilityReportId, ItemType, Source, Date, Description, Amount, isRecurring, isManual, Notes, IsDebit)
                            SELECT @ReportId, 'ExperianAccount', 'Experian', NLR_Accounts.OPEN_DATE, NLR_Accounts.SUBSCRIBER_NAME, NLR_Accounts.INSTALMENT_AMOUNT, 1, 0, NULL, 0
                            FROM CreditReport 
                            INNER JOIN NLR_Accounts ON CreditReport.CC_ENQUIRY_ID = NLR_Accounts.CC_ENQUIRY_ID 
                            WHERE CreditReport.ApplicationID = @ApplicationId 
                              AND (NLR_Accounts.STATUS_CODE_DESC = 'OPEN/CURRENT' OR NLR_Accounts.STATUS_CODE_DESC = 'TERMS EXTENDED') 
                              AND (NOT(NLR_Accounts.SUBSCRIBER_NAME LIKE '%Challenor%'))";

                        await connection.ExecuteAsync(copyNlrSql, new { ReportId = newReportId, ApplicationId = applicationId }, transaction: transaction);

                        // 7. Calculate initial totals from Experian items
                        string sumExperianSql = @"
                            SELECT ISNULL(SUM(Amount), 0) 
                            FROM AffordabilityItem 
                            WHERE AffordabilityReportId = @ReportId 
                              AND ItemType = 'ExperianAccount'";

                        decimal experianTotal = await connection.ExecuteScalarAsync<decimal>(sumExperianSql, new { ReportId = newReportId }, transaction: transaction);

                        // 8. Update the report summary fields
                        string updateSummarySql = @"
                            UPDATE AffordabilityReport
                            SET SystemCalculatedSalary = 0,
                                SystemCalculatedDebitOrders = @ExperianTotal,
                                SystemCalculatedExpenses = 0,
                                SystemCalculatedAdditionalIncome = 0,
                                VettedFinalSalary = 0,
                                VettedFinalDebitOrders = @ExperianTotal,
                                VettedFinalExpenses = 0,
                                VettedFinalAdditionalIncome = 0,
                                LivingExpenses = 0,
                                FinalSurplus = -@ExperianTotal,
                                FinalMaxInstallment = 0
                            WHERE AffordabilityReportId = @ReportId";

                        await connection.ExecuteAsync(updateSummarySql, new { ReportId = newReportId, ExperianTotal = experianTotal }, transaction: transaction);

                        // Commit transaction
                        transaction.Commit();

                        try
                        {
                            SharedModels.Classes.SystemEventLogger.Log(
                                "APP_VETTING_MANUAL_CREATED",
                                "Manual Affordability Report Created (Bypassed OCR)",
                                "SMSWizardREST",
                                applicationId,
                                details: Newtonsoft.Json.JsonConvert.SerializeObject(new { ReportId = newReportId, ExperianTotal = experianTotal }));
                        }
                        catch { }

                        response.Success = true;
                        response.Data = true;
                        response.Message = "Manual affordability report created and Experian expenses pulled successfully.";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        response.Success = false;
                        response.Data = false;
                        response.Message = $"Error creating manual affordability report: {ex.Message}";
                    }
                }
            }

            return response;
        }

        public async Task<IEnumerable<ApplicationHistoryDto>> GetApplicationsHistoryAsync()
        {
            clsDatabase _db = new clsDatabase();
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
                ORDER BY ApplicationID DESC";

            using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                return await connection.QueryAsync<ApplicationHistoryDto>(sql);
            }
        }

        public async Task<ServiceResponse<List<dto_ApplicationReason>>> GetApplicationReasonsAsync(string? type = null)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<dto_ApplicationReason>>();
            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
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
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<dto_ApplicationReason>>();
            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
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
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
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
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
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
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            try
            {
                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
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

        public async Task<ServiceResponse<bool>> UpdateProFlashAsync(long fileId, string proFlash)
        {
            clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();
            try
            {
                const string sql = @"
                    UPDATE ApplicationFiles
                    SET Pro_Flash = @ProFlash
                    WHERE ID = @FileId";

                using (IDbConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    int rowsAffected = await connection.ExecuteAsync(sql, new { FileId = fileId, ProFlash = proFlash });
                    if (rowsAffected > 0)
                    {
                        response.Data = true;
                        response.Success = true;
                        response.Message = "Pro_Flash updated successfully.";
                    }
                    else
                    {
                        response.Data = false;
                        response.Success = false;
                        response.Message = "File not found or no change made.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Data = false;
                response.Success = false;
                response.Message = $"Error updating Pro_Flash: {ex.Message}";
            }
            return response;
        }
    }
}
