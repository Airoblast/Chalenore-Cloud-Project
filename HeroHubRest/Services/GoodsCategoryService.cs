using ClosedXML.Excel;
using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces;
using SharedModels.DTO.GoodsCategories;
using SharedModels.DTO;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HeroHubRest.Services
{
    public class GoodsCategoryService : IGoodsCategoryInterface
    {
        private readonly clsDatabase _db;

        public GoodsCategoryService(clsDatabase db)
        {
            _db = db;
        }

        public async Task<ServiceResponse<List<GoodsCategoryDto>>> GetGoodsCategoriesAsync()
        {
            var response = new ServiceResponse<List<GoodsCategoryDto>>();
            const string sql = @"
                SELECT 
                    gc.CategoryID, 
                    gc.CategoryName, 
                    gc.Description, 
                    gc.ProfileID, 
                    gc.IsActive, 
                    gc.DateCreated, 
                    gc.LastModified,
                    irp.ProfileCode, 
                    irp.ProfileName, 
                    irp.RuleType, 
                    irp.BaseMargin, 
                    irp.LowIncomeMargin, 
                    irp.IncomeThreshold
                FROM dbo.GoodsCategories gc
                INNER JOIN dbo.InterestRateProfiles irp ON gc.ProfileID = irp.ProfileID
                ORDER BY gc.CategoryName";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    await EnsureTablesExistAsync(conn);
                    var result = (await conn.QueryAsync<GoodsCategoryDto>(sql)).ToList();
                    response.Data = result;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading Goods Categories: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<GoodsCategoryDto>> GetGoodsCategoryByIdAsync(int categoryId)
        {
            var response = new ServiceResponse<GoodsCategoryDto>();
            const string sql = @"
                SELECT 
                    gc.CategoryID, 
                    gc.CategoryName, 
                    gc.Description, 
                    gc.ProfileID, 
                    gc.IsActive, 
                    gc.DateCreated, 
                    gc.LastModified,
                    irp.ProfileCode, 
                    irp.ProfileName, 
                    irp.RuleType, 
                    irp.BaseMargin, 
                    irp.LowIncomeMargin, 
                    irp.IncomeThreshold
                FROM dbo.GoodsCategories gc
                INNER JOIN dbo.InterestRateProfiles irp ON gc.ProfileID = irp.ProfileID
                WHERE gc.CategoryID = @CategoryID";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = await conn.QueryFirstOrDefaultAsync<GoodsCategoryDto>(sql, new { CategoryID = categoryId });
                    if (result != null)
                    {
                        response.Data = result;
                        response.Success = true;
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "Goods Category not found.";
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error retrieving Goods Category: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<GoodsCategoryDto>> CreateGoodsCategoryAsync(CreateGoodsCategoryDto dto)
        {
            var response = new ServiceResponse<GoodsCategoryDto>();
            const string sql = @"
                INSERT INTO dbo.GoodsCategories (CategoryName, Description, ProfileID, IsActive, DateCreated, LastModified)
                VALUES (@CategoryName, @Description, @ProfileID, @IsActive, GETDATE(), GETDATE());
                SELECT CAST(SCOPE_IDENTITY() as int);";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    int newId = await conn.ExecuteScalarAsync<int>(sql, dto);
                    return await GetGoodsCategoryByIdAsync(newId);
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating Goods Category: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<GoodsCategoryDto>> UpdateGoodsCategoryAsync(int categoryId, CreateGoodsCategoryDto dto)
        {
            var response = new ServiceResponse<GoodsCategoryDto>();
            const string sql = @"
                UPDATE dbo.GoodsCategories 
                SET CategoryName = @CategoryName, 
                    Description = @Description, 
                    ProfileID = @ProfileID, 
                    IsActive = @IsActive, 
                    LastModified = GETDATE()
                WHERE CategoryID = @CategoryID";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    await conn.ExecuteAsync(sql, new { 
                        CategoryID = categoryId, 
                        dto.CategoryName, 
                        dto.Description, 
                        dto.ProfileID, 
                        dto.IsActive 
                    });
                    return await GetGoodsCategoryByIdAsync(categoryId);
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating Goods Category: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<bool>> DeleteGoodsCategoryAsync(int categoryId)
        {
            var response = new ServiceResponse<bool>();
            const string sql = "UPDATE dbo.GoodsCategories SET IsActive = 0, LastModified = GETDATE() WHERE CategoryID = @CategoryID";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    int rows = await conn.ExecuteAsync(sql, new { CategoryID = categoryId });
                    response.Data = rows > 0;
                    response.Success = rows > 0;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error deactivating Goods Category: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<List<InterestRateProfileDto>>> GetInterestRateProfilesAsync()
        {
            var response = new ServiceResponse<List<InterestRateProfileDto>>();
            const string sql = "SELECT ProfileID, ProfileCode, ProfileName, RuleType, BaseMargin, LowIncomeMargin, IncomeThreshold, IsActive FROM dbo.InterestRateProfiles ORDER BY ProfileName";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = (await conn.QueryAsync<InterestRateProfileDto>(sql)).ToList();
                    response.Data = result;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading Interest Rate Profiles: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<InterestRateProfileDto>> CreateInterestRateProfileAsync(InterestRateProfileDto dto)
        {
            var response = new ServiceResponse<InterestRateProfileDto>();
            const string sql = @"
                INSERT INTO dbo.InterestRateProfiles (ProfileCode, ProfileName, RuleType, BaseMargin, LowIncomeMargin, IncomeThreshold, IsActive, DateCreated)
                VALUES (@ProfileCode, @ProfileName, @RuleType, @BaseMargin, @LowIncomeMargin, @IncomeThreshold, @IsActive, GETDATE());
                SELECT CAST(SCOPE_IDENTITY() as int);";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    int newId = await conn.ExecuteScalarAsync<int>(sql, dto);
                    dto.ProfileID = newId;
                    response.Data = dto;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error creating Interest Rate Profile: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<InterestRateProfileDto>> UpdateInterestRateProfileAsync(int profileId, InterestRateProfileDto dto)
        {
            var response = new ServiceResponse<InterestRateProfileDto>();
            const string sql = @"
                UPDATE dbo.InterestRateProfiles 
                SET ProfileCode = @ProfileCode,
                    ProfileName = @ProfileName,
                    RuleType = @RuleType,
                    BaseMargin = @BaseMargin,
                    LowIncomeMargin = @LowIncomeMargin,
                    IncomeThreshold = @IncomeThreshold,
                    IsActive = @IsActive
                WHERE ProfileID = @ProfileID";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    dto.ProfileID = profileId;
                    await conn.ExecuteAsync(sql, dto);
                    response.Data = dto;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error updating Interest Rate Profile: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<List<ApplicationSourceDto>>> GetApplicationSourcesAsync()
        {
            var response = new ServiceResponse<List<ApplicationSourceDto>>();
            const string sql = @"
                SELECT 
                    src.SourceCode, 
                    src.SourceName, 
                    src.DefaultGoodsCategoryID, 
                    gc.CategoryName AS DefaultGoodsCategoryName,
                    src.IsActive
                FROM dbo.ApplicationSources src
                LEFT JOIN dbo.GoodsCategories gc ON src.DefaultGoodsCategoryID = gc.CategoryID
                WHERE src.IsActive = 1";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    var result = (await conn.QueryAsync<ApplicationSourceDto>(sql)).ToList();
                    response.Data = result;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error loading Application Sources: {ex.Message}";
            }
            return response;
        }

        public async Task<ServiceResponse<GoodsCategoryDto>> ResolveGoodsCategoryAsync(string dealerCode, string branchId, string partnerOrgId, string userId, string applicationSource)
        {
            var response = new ServiceResponse<GoodsCategoryDto>();
            int? resolvedCategoryId = null;

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    // 1. Level 1: Check Partner Branch Category
                    if (!string.IsNullOrEmpty(branchId) && int.TryParse(branchId, out int bId))
                    {
                        resolvedCategoryId = await conn.QueryFirstOrDefaultAsync<int?>(
                            "SELECT GoodsCategoryID FROM dbo.PartnerBranches WHERE BranchID = @BranchID AND IsActive = 1 AND GoodsCategoryID IS NOT NULL",
                            new { BranchID = bId });
                    }

                    // 2. Level 2: Check Partner Organisation Category
                    if (resolvedCategoryId == null && !string.IsNullOrEmpty(partnerOrgId) && int.TryParse(partnerOrgId, out int orgId))
                    {
                        resolvedCategoryId = await conn.QueryFirstOrDefaultAsync<int?>(
                            "SELECT GoodsCategoryID FROM dbo.PartnerOrganisations WHERE OrganisationID = @OrgID AND IsActive = 1 AND GoodsCategoryID IS NOT NULL",
                            new { OrgID = orgId });
                    }

                    // 3. Level 3: Check Account / Dealer / User Level Category
                    if (resolvedCategoryId == null && !string.IsNullOrEmpty(dealerCode))
                    {
                        resolvedCategoryId = await conn.QueryFirstOrDefaultAsync<int?>(
                            "SELECT GoodsCategoryID FROM dbo.Dealers WHERE DealerCode = @DealerCode AND GoodsCategoryID IS NOT NULL",
                            new { DealerCode = dealerCode });
                    }

                    if (resolvedCategoryId == null && !string.IsNullOrEmpty(userId))
                    {
                        resolvedCategoryId = await conn.QueryFirstOrDefaultAsync<int?>(
                            "SELECT GoodsCategoryID FROM dbo.PWords WHERE ID = @UserID AND GoodsCategoryID IS NOT NULL",
                            new { UserID = userId });
                    }

                    // 4. Level 4: Check Application Source Default Category Mapping
                    if (resolvedCategoryId == null && !string.IsNullOrEmpty(applicationSource))
                    {
                        resolvedCategoryId = await conn.QueryFirstOrDefaultAsync<int?>(
                            "SELECT DefaultGoodsCategoryID FROM dbo.ApplicationSources WHERE SourceCode = @SourceCode AND IsActive = 1 AND DefaultGoodsCategoryID IS NOT NULL",
                            new { SourceCode = applicationSource });
                    }

                    // 5. Level 5: System Fallback (Default to Loans category or first active category)
                    if (resolvedCategoryId == null)
                    {
                        resolvedCategoryId = await conn.QueryFirstOrDefaultAsync<int?>(
                            "SELECT TOP 1 CategoryID FROM dbo.GoodsCategories WHERE CategoryName = 'Loans' AND IsActive = 1");
                    }

                    if (resolvedCategoryId == null)
                    {
                        resolvedCategoryId = await conn.QueryFirstOrDefaultAsync<int?>(
                            "SELECT TOP 1 CategoryID FROM dbo.GoodsCategories WHERE IsActive = 1 ORDER BY CategoryID");
                    }

                    if (resolvedCategoryId.HasValue)
                    {
                        return await GetGoodsCategoryByIdAsync(resolvedCategoryId.Value);
                    }
                    else
                    {
                        response.Success = false;
                        response.Message = "No active Goods Category could be resolved.";
                        return response;
                    }
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error resolving Goods Category: {ex.Message}";
                return response;
            }
        }

        public async Task<ServiceResponse<List<GoodsCategoryPerformanceReportDto>>> GetGoodsCategoryPerformanceReportAsync(DateTime? startDate, DateTime? endDate)
        {
            var response = new ServiceResponse<List<GoodsCategoryPerformanceReportDto>>();
            const string sql = @"
                SELECT 
                    gc.CategoryID,
                    gc.CategoryName,
                    COUNT(app.ApplicationID) AS TotalApplications,
                    SUM(CASE WHEN app.Status IN ('Approved', 'Paid') OR app.Appr_Decl = 'Approved' THEN 1 ELSE 0 END) AS ApprovedApplications,
                    SUM(CASE WHEN app.Status = 'Declined' OR app.Appr_Decl = 'Declined' THEN 1 ELSE 0 END) AS DeclinedApplications,
                    AVG(CAST(ISNULL(app.AgreedLoanAmount, ISNULL(app.Loan_amount, ISNULL(app.DealTotalValue, 0))) AS DECIMAL(18,2))) AS AverageLoanAmount,
                    AVG(CAST(ISNULL(app.Nettsalary, 0) AS DECIMAL(18,2))) AS AverageNettIncome,
                    AVG(CAST(ISNULL(latestScore.CreditScore, 0) AS DECIMAL(18,2))) AS AverageCreditScore,
                    SUM(CASE WHEN d.ID_No IS NOT NULL THEN 1 ELSE 0 END) AS RepeatCustomersCount,
                    SUM(CASE WHEN app.AgreedInstallment > 0 AND app.AgreedTerm > 0 THEN ((app.AgreedInstallment * app.AgreedTerm) - ISNULL(app.AgreedLoanAmount, ISNULL(app.Loan_amount, 0))) ELSE 0 END) AS TotalInterestEarned,
                    SUM(CASE WHEN app.AgreedInstallment > 0 AND app.AgreedTerm > 0 THEN ((app.AgreedInstallment * app.AgreedTerm) - ISNULL(app.AgreedLoanAmount, ISNULL(app.Loan_amount, 0))) ELSE 0 END) AS GrossProfit
                FROM dbo.GoodsCategories gc
                LEFT JOIN dbo.ApplicationData app ON gc.CategoryID = app.GoodsCategoryID 
                    AND (@StartDate IS NULL OR app.DateApplyed >= @StartDate)
                    AND (@EndDate IS NULL OR app.DateApplyed <= @EndDate)
                LEFT JOIN (
                    SELECT 
                        cr.ApplicationID,
                        CAST(cs.SCORE AS DECIMAL(18,2)) AS CreditScore,
                        ROW_NUMBER() OVER (PARTITION BY cr.ApplicationID ORDER BY cr.DateCreated DESC, cr.CC_ENQUIRY_ID DESC) AS RowNum
                    FROM dbo.CreditReport cr
                    INNER JOIN dbo.CompuScores cs ON cr.CC_ENQUIRY_ID = cs.CC_ENQUIRY_ID
                    WHERE cs.SCORE_TYPE = 'SRC' AND ISNUMERIC(cs.SCORE) = 1
                ) latestScore ON app.ApplicationID = latestScore.ApplicationID AND latestScore.RowNum = 1
                LEFT JOIN dbo.data d ON app.Id_number = d.ID_No
                GROUP BY gc.CategoryID, gc.CategoryName
                ORDER BY gc.CategoryName";

            try
            {
                using (IDbConnection conn = new SqlConnection(_db.ConnectionString()))
                {
                    await EnsureTablesExistAsync(conn);
                    var rawList = await conn.QueryAsync<dynamic>(sql, new { StartDate = startDate, EndDate = endDate });
                    var list = rawList.Select(r =>
                    {
                        int total = Convert.ToInt32(r.TotalApplications ?? 0);
                        int approved = Convert.ToInt32(r.ApprovedApplications ?? 0);
                        int declined = Convert.ToInt32(r.DeclinedApplications ?? 0);

                        decimal apprPct = total > 0 ? Math.Round(((decimal)approved / total) * 100m, 2) : 0m;
                        decimal declPct = total > 0 ? Math.Round(((decimal)declined / total) * 100m, 2) : 0m;

                        return new GoodsCategoryPerformanceReportDto
                        {
                            CategoryID = Convert.ToInt32(r.CategoryID),
                            CategoryName = r.CategoryName?.ToString() ?? "",
                            TotalApplications = total,
                            ApprovedApplications = approved,
                            DeclinedApplications = declined,
                            ApprovalPercentage = apprPct,
                            DeclinePercentage = declPct,
                            AverageLoanAmount = Math.Round(Convert.ToDecimal(r.AverageLoanAmount ?? 0), 2),
                            AverageNettIncome = Math.Round(Convert.ToDecimal(r.AverageNettIncome ?? 0), 2),
                            AverageCreditScore = Math.Round(Convert.ToDecimal(r.AverageCreditScore ?? 0), 1),
                            RepeatCustomersCount = Convert.ToInt32(r.RepeatCustomersCount ?? 0),
                            TotalInterestEarned = Math.Round(Convert.ToDecimal(r.TotalInterestEarned ?? 0), 2),
                            GrossProfit = Math.Round(Convert.ToDecimal(r.GrossProfit ?? 0), 2)
                        };
                    }).ToList();

                    response.Data = list;
                    response.Success = true;
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"Error generating performance report: {ex.Message}";
            }
            return response;
        }

        public async Task<byte[]> ExportPerformanceReportExcelAsync(DateTime? startDate, DateTime? endDate)
        {
            var reportRes = await GetGoodsCategoryPerformanceReportAsync(startDate, endDate);
            var data = reportRes.Data ?? new List<GoodsCategoryPerformanceReportDto>();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Goods Category Performance");

                // Title Header
                worksheet.Cell(1, 1).Value = "Challenor Finance - Goods Category Performance Analysis";
                worksheet.Cell(1, 1).Style.Font.Bold = true;
                worksheet.Cell(1, 1).Style.Font.FontSize = 16;
                worksheet.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#0C2B4C");
                worksheet.Row(1).Height = 25;

                // Subtitle Date Range
                string dateRangeStr = $"Report Generated: {DateTime.Now:yyyy-MM-dd HH:mm}";
                if (startDate.HasValue || endDate.HasValue)
                {
                    dateRangeStr += $" | Period: {(startDate.HasValue ? startDate.Value.ToString("yyyy-MM-dd") : "All")} to {(endDate.HasValue ? endDate.Value.ToString("yyyy-MM-dd") : "Present")}";
                }
                worksheet.Cell(2, 1).Value = dateRangeStr;
                worksheet.Cell(2, 1).Style.Font.Italic = true;
                worksheet.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#64748B");

                // Table Headers (Row 4)
                string[] headers = new string[]
                {
                    "Goods Category",
                    "Total Applications",
                    "Approved Apps",
                    "Declined Apps",
                    "Approval %",
                    "Decline %",
                    "Avg Loan Amount (ZAR)",
                    "Avg Nett Income (ZAR)",
                    "Avg Credit Score",
                    "Repeat Customers",
                    "Total Interest Earned (ZAR)",
                    "Gross Profit (ZAR)"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(4, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0E6ABA");
                    cell.Style.Font.FontColor = XLColor.White;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }
                worksheet.Row(4).Height = 22;

                // Data Rows (Row 5 onwards)
                int currentRow = 5;
                foreach (var item in data)
                {
                    worksheet.Cell(currentRow, 1).Value = item.CategoryName;
                    worksheet.Cell(currentRow, 2).Value = item.TotalApplications;
                    worksheet.Cell(currentRow, 3).Value = item.ApprovedApplications;
                    worksheet.Cell(currentRow, 4).Value = item.DeclinedApplications;
                    worksheet.Cell(currentRow, 5).Value = item.ApprovalPercentage / 100m;
                    worksheet.Cell(currentRow, 6).Value = item.DeclinePercentage / 100m;
                    worksheet.Cell(currentRow, 7).Value = item.AverageLoanAmount;
                    worksheet.Cell(currentRow, 8).Value = item.AverageNettIncome;
                    worksheet.Cell(currentRow, 9).Value = item.AverageCreditScore;
                    worksheet.Cell(currentRow, 10).Value = item.RepeatCustomersCount;
                    worksheet.Cell(currentRow, 11).Value = item.TotalInterestEarned;
                    worksheet.Cell(currentRow, 12).Value = item.GrossProfit;

                    // Formatting
                    worksheet.Cell(currentRow, 5).Style.NumberFormat.Format = "0.0%";
                    worksheet.Cell(currentRow, 6).Style.NumberFormat.Format = "0.0%";
                    worksheet.Cell(currentRow, 7).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(currentRow, 8).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(currentRow, 9).Style.NumberFormat.Format = "#,##0.0";
                    worksheet.Cell(currentRow, 11).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(currentRow, 12).Style.NumberFormat.Format = "R #,##0.00";

                    currentRow++;
                }

                // Summary Total Row
                if (data.Any())
                {
                    worksheet.Cell(currentRow, 1).Value = "TOTAL / AVERAGE";
                    worksheet.Cell(currentRow, 1).Style.Font.Bold = true;

                    worksheet.Cell(currentRow, 2).Value = data.Sum(x => x.TotalApplications);
                    worksheet.Cell(currentRow, 3).Value = data.Sum(x => x.ApprovedApplications);
                    worksheet.Cell(currentRow, 4).Value = data.Sum(x => x.DeclinedApplications);

                    int totalApps = data.Sum(x => x.TotalApplications);
                    int totalAppr = data.Sum(x => x.ApprovedApplications);
                    int totalDecl = data.Sum(x => x.DeclinedApplications);

                    worksheet.Cell(currentRow, 5).Value = totalApps > 0 ? (decimal)totalAppr / totalApps : 0m;
                    worksheet.Cell(currentRow, 6).Value = totalApps > 0 ? (decimal)totalDecl / totalApps : 0m;

                    worksheet.Cell(currentRow, 7).Value = data.Average(x => x.AverageLoanAmount);
                    worksheet.Cell(currentRow, 8).Value = data.Average(x => x.AverageNettIncome);
                    worksheet.Cell(currentRow, 9).Value = data.Average(x => x.AverageCreditScore);
                    worksheet.Cell(currentRow, 10).Value = data.Sum(x => x.RepeatCustomersCount);
                    worksheet.Cell(currentRow, 11).Value = data.Sum(x => x.TotalInterestEarned);
                    worksheet.Cell(currentRow, 12).Value = data.Sum(x => x.GrossProfit);

                    var totalRow = worksheet.Row(currentRow);
                    totalRow.Style.Font.Bold = true;
                    totalRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
                    worksheet.Cell(currentRow, 5).Style.NumberFormat.Format = "0.0%";
                    worksheet.Cell(currentRow, 6).Style.NumberFormat.Format = "0.0%";
                    worksheet.Cell(currentRow, 7).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(currentRow, 8).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(currentRow, 9).Style.NumberFormat.Format = "#,##0.0";
                    worksheet.Cell(currentRow, 11).Style.NumberFormat.Format = "R #,##0.00";
                    worksheet.Cell(currentRow, 12).Style.NumberFormat.Format = "R #,##0.00";
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }

        private async Task EnsureTablesExistAsync(IDbConnection conn)
        {
            const string initSql = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'InterestRateProfiles')
                BEGIN
                    CREATE TABLE dbo.InterestRateProfiles (
                        ProfileID INT IDENTITY(1,1) PRIMARY KEY,
                        ProfileCode NVARCHAR(50) NOT NULL UNIQUE,
                        ProfileName NVARCHAR(100) NOT NULL,
                        RuleType NVARCHAR(50) NOT NULL DEFAULT 'Standard',
                        BaseMargin DECIMAL(5,2) NOT NULL DEFAULT 21.00,
                        LowIncomeMargin DECIMAL(5,2) NULL DEFAULT 27.00,
                        IncomeThreshold DECIMAL(18,2) NULL DEFAULT 7500.00,
                        IsActive BIT NOT NULL DEFAULT 1,
                        DateCreated DATETIME NOT NULL DEFAULT GETDATE()
                    );

                    INSERT INTO dbo.InterestRateProfiles (ProfileCode, ProfileName, RuleType, BaseMargin, LowIncomeMargin, IncomeThreshold)
                    VALUES 
                    ('STANDARD', 'Standard Profile (Repo + 21%)', 'Standard', 21.00, NULL, NULL),
                    ('DEVELOPMENTAL', 'Developmental Profile (Repo + 27% / 21%)', 'Developmental', 21.00, 27.00, 7500.00),
                    ('PROMOTIONAL', 'Promotional Profile (Repo + 15%)', 'Fixed', 15.00, NULL, NULL);
                END;

                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'GoodsCategories')
                BEGIN
                    CREATE TABLE dbo.GoodsCategories (
                        CategoryID INT IDENTITY(1,1) PRIMARY KEY,
                        CategoryName NVARCHAR(100) NOT NULL UNIQUE,
                        Description NVARCHAR(255) NULL,
                        ProfileID INT NOT NULL FOREIGN KEY REFERENCES dbo.InterestRateProfiles(ProfileID),
                        IsActive BIT NOT NULL DEFAULT 1,
                        DateCreated DATETIME NOT NULL DEFAULT GETDATE(),
                        LastModified DATETIME NULL
                    );

                    DECLARE @StdID INT = (SELECT TOP 1 ProfileID FROM dbo.InterestRateProfiles WHERE ProfileCode = 'STANDARD');
                    DECLARE @DevID INT = (SELECT TOP 1 ProfileID FROM dbo.InterestRateProfiles WHERE ProfileCode = 'DEVELOPMENTAL');

                    INSERT INTO dbo.GoodsCategories (CategoryName, Description, ProfileID)
                    VALUES 
                    ('Hardware', 'Building materials and hardware goods', @DevID),
                    ('Loans', 'Direct unsecured financial loans', @StdID),
                    ('Furniture', 'Home furniture and appliances', @StdID),
                    ('Motorbikes', 'Motorcycles, scooters, and accessories', @StdID),
                    ('Firearms', 'Firearms and hunting equipment', @StdID),
                    ('Website', 'Online website applications', @StdID);
                END;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PartnerOrganisations') AND name = 'GoodsCategoryID')
                    ALTER TABLE dbo.PartnerOrganisations ADD GoodsCategoryID INT NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PartnerBranches') AND name = 'GoodsCategoryID')
                    ALTER TABLE dbo.PartnerBranches ADD GoodsCategoryID INT NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Dealers') AND name = 'GoodsCategoryID')
                    ALTER TABLE dbo.Dealers ADD GoodsCategoryID INT NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PWords') AND name = 'GoodsCategoryID')
                    ALTER TABLE dbo.PWords ADD GoodsCategoryID INT NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.ApplicationData') AND name = 'GoodsCategoryID')
                    ALTER TABLE dbo.ApplicationData ADD GoodsCategoryID INT NULL;
            ";
            try
            {
                await conn.ExecuteAsync(initSql);
            }
            catch { /* Ignore auto-init errors */ }
        }
    }
}
