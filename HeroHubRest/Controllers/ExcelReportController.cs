using Microsoft.AspNetCore.Mvc;
using SharedModels.Model;
using HeroHubRest.Interfaces;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Security.Claims;

namespace HeroHubRest.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExcelReportController : ControllerBase
    {
        private readonly IReportInterface _reportService;
        public ExcelReportController(IReportInterface reportService)
        {
            _reportService = reportService;
        }

        [HttpGet("download")]
        public async Task<IActionResult> DownloadExcel([FromQuery] ReportQueryParameters p, [FromQuery] string token)
        {
            var userId = "System";
            var userRole = "Admin";
            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                    var jwtToken = handler.ReadJwtToken(token);
                    userId = jwtToken.Claims.FirstOrDefault(c => c.Type == "UserID")?.Value ?? "System";
                    userRole = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role || c.Type == "role")?.Value ?? "Admin";
                }
                catch
                {
                    // Fallback
                }
            }
            
            if (p.ReportName == "Application Month End Report")
            {
                var year = p.Par1 ?? DateTime.Now.Year.ToString();
                byte[] fileBytes = await _reportService.GenerateMonthlyApplicationsReportAsync(year);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"ApplicationMonthEndReport_{year}.xlsx");
            }
            else if (p.ReportName == "Rep Comments Per Month")
            {
                var monthEndValue = !string.IsNullOrEmpty(p.Par1) ? p.Par1 : DateTime.Now.ToString("MM-yyyy");
                byte[] fileBytes = await _reportService.GenerateRepCommentsPerMonthReportAsync(monthEndValue);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"RepCommentsPerMonth_{monthEndValue}.xlsx");
            }
            else if (p.ReportName == "Hub Applications Summary by Store")
            {
                var monthEnd = !string.IsNullOrEmpty(p.Par1) ? p.Par1 : "Current";
                 userId = !string.IsNullOrEmpty(p.Par3) ? p.Par3 : "123";
                 userRole = !string.IsNullOrEmpty(p.Par2) ? p.Par2 : "Admin";
                byte[] fileBytes = await _reportService.GenerateHubApplicationsSummaryReportAsync(monthEnd, userId, userRole);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"HubApplicationsSummary_{monthEnd}.xlsx");
            }
            else if (p.ReportName == "Hub Approved Goods Sum by Store")
            {
                var monthEnd = !string.IsNullOrEmpty(p.Par1) ? p.Par1 : "Current";
                byte[] fileBytes = await _reportService.GenerateHubApprovedGoodsReportAsync(monthEnd, userId, userRole);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"HubApprovedGoodsSum_{monthEnd}.xlsx");
            }
            else if (p.ReportName == "Sales Activity Summary By Rep" || p.ReportName == "SALES ACTIVITY SUMMARY (Goods only)")
            {
                if (userRole != "Admin" && userRole != "Rep")
                {
                    return BadRequest("Error: You are not a Rep.");
                }
                var monthEnd = p.Par1;
                byte[] fileBytes = await _reportService.GenerateSalesActivitySummaryByRepAsync(monthEnd, userId, userRole);
                var resolvedMonth = !string.IsNullOrEmpty(monthEnd) ? monthEnd : "Current";
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"SalesActivitySummaryByRep_{resolvedMonth}.xlsx");
            }
            else if (p.ReportName == "Credit Vetting Performance" || p.ReportName == "Credit Vetting Performance Monthly")
            {
                var startDateStr = p.Par1;
                var endDateStr = p.Par2;
                
                DateTime resolvedStart;
                if (!DateTime.TryParse(startDateStr, out resolvedStart))
                {
                    var threeMonthsAgo = DateTime.Today.AddMonths(-3);
                    resolvedStart = new DateTime(threeMonthsAgo.Year, threeMonthsAgo.Month, 1);
                }
                DateTime resolvedEnd;
                if (!DateTime.TryParse(endDateStr, out resolvedEnd))
                {
                    resolvedEnd = DateTime.Today;
                }

                byte[] fileBytes = await _reportService.GenerateCreditVettingPerformanceReportAsync(startDateStr, endDateStr);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"CreditVettingPerformanceReport_{resolvedStart:yyyy-MM-dd}_to_{resolvedEnd:yyyy-MM-dd}.xlsx");
            }
            else if (p.ReportName == "Incomplete Installments Report")
            {
                var startDateStr = p.Par1;
                var endDateStr = p.Par2;
                var crCtrlr = p.Par3;
                byte[] fileBytes = await _reportService.GenerateIncompleteInstallmentsReportAsync(startDateStr, endDateStr, crCtrlr);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"IncompleteInstallmentsReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            else if (p.ReportName == "Tracking Manifests Report")
            {
                var startDateStr = p.Par1;
                var endDateStr = p.Par2;
                var crCtrlr = p.Par3;
                byte[] fileBytes = await _reportService.GenerateTrackingManifestsReportAsync(startDateStr, endDateStr, crCtrlr);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"TrackingManifestsReport_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            else if (p.ReportName == "Credit Vetting Weekly Report")
            {
                var startDateStr = p.Par1;
                var endDateStr = p.Par2;
                
                DateTime resolvedStart;
                if (!DateTime.TryParse(startDateStr, out resolvedStart))
                {
                    var threeMonthsAgo = DateTime.Today.AddMonths(-3);
                    resolvedStart = new DateTime(threeMonthsAgo.Year, threeMonthsAgo.Month, 1);
                }
                DateTime resolvedEnd;
                if (!DateTime.TryParse(endDateStr, out resolvedEnd))
                {
                    resolvedEnd = DateTime.Today;
                }

                byte[] fileBytes = await _reportService.GenerateCreditVettingWeeklyReportAsync(startDateStr, endDateStr);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"CreditVettingWeeklyReport_{resolvedStart:yyyy-MM-dd}_to_{resolvedEnd:yyyy-MM-dd}.xlsx");
            }

            if (p.ReportName == "Dealer Applications by Area code (Over 6 months)")
            {
                var monthEnd = !string.IsNullOrEmpty(p.Par1) ? p.Par1 : "Current";
                byte[] fileBytes = await _reportService.GenerateDealerApplicationsReportAsync(monthEnd, userId, userRole);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"DealerApplications6M_{monthEnd}.xlsx");
            }

            if (p.ReportName == "Outstanding Deals Balance Brought Forward")
            {
                var startDateStr = p.Par1;
                var endDateStr = p.Par2;
                byte[] fileBytes = await _reportService.GenerateOutstandingDealsReportAsync(startDateStr, endDateStr);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"OutstandingDealsBalance_{startDateStr}_to_{endDateStr}.xlsx");
            }

            if (p.ReportName == "Vetting Dept. Action Monthly Report")
            {
                var startDateStr = p.Par1;
                var endDateStr = p.Par2;
                byte[] fileBytes = await _reportService.GenerateVettingDeptActionReportAsync(startDateStr, endDateStr);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"VettingDeptActionReport.xlsx");
            }
            
            if (p.ReportName == "Weekly Communication Sales Office")
            {
                var dateFrom = p.Par1;
                var dateTo = p.Par2;
                var userGroup = p.Par3;
                byte[] fileBytes = await _reportService.GenerateWeeklyCommunicationSalesOfficeReportAsync(dateFrom, dateTo, userGroup);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"WeeklyCommunicationSalesOffice_{dateFrom}_to_{dateTo}.xlsx");
            }

            if (p.ReportName == "Sales Stats by Area Code")
            {
                try
                {
                    var monthEnd = !string.IsNullOrEmpty(p.Par1) ? p.Par1 : "Current";
                    byte[] fileBytes = await _reportService.GenerateSalesStatsByAreaCodeReportAsync(monthEnd);
                    return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"SalesStatsByAreaCode_{monthEnd}.xlsx");
                }
                catch (Exception ex)
                {
                    return StatusCode(500, $"Error generating report: {ex.Message}\nStack trace: {ex.StackTrace}");
                }
            }

            if (p.ReportName == "Goods Category Performance Report")
            {
                try
                {
                    var startDateStr = p.Par1;
                    var endDateStr = p.Par2;
                    byte[] fileBytes = await _reportService.GenerateGoodsCategoryPerformanceReportAsync(startDateStr, endDateStr);
                    return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"GoodsCategoryPerformanceReport_{DateTime.Now:yyyyMMdd}.xlsx");
                }
                catch (Exception ex)
                {
                    return StatusCode(500, $"Error generating Goods Category Performance report: {ex.Message}\nStack trace: {ex.StackTrace}");
                }
            }

            return BadRequest($"Excel generation for {p.ReportName} is not implemented.");
        }

        [HttpGet("downloadVettingSuggestions")]
        public async Task<IActionResult> DownloadVettingSuggestions([FromQuery] string token)
        {
            byte[] fileBytes = await _reportService.GenerateVettingSuggestionsReportAsync();
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Vetting_Suggestions_{DateTime.Now:yyyyMMdd}.xlsx");
        }
    }
}
