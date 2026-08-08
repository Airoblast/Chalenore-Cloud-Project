using SharedModels.DTO;
using SharedModels.Model;
using HeroHubRest.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Interfaces
{
    public interface IReportInterface
    {
        Task<ServiceResponse<bool>> GenerateStatement(string BatchId, string AccointId, string ClientID);
        Task<IEnumerable<RemoteSendResult>> GetRemoteSendLogsAsync();
        // Task<IEnumerable<SMSLogDto>> GetSMSLogsAsync(); // Optional: HeroHub might not need this or it might be different
        Task<byte[]> GenerateMonthlyApplicationsReportAsync(string targetYear);
        Task<byte[]> GenerateVettingSuggestionsReportAsync();
        Task<byte[]> GenerateRepCommentsPerMonthReportAsync(string monthEndValue);
        Task<byte[]> GenerateHubApplicationsSummaryReportAsync(string monthEnd, string userId, string userRole);
        Task<byte[]> GenerateHubApprovedGoodsReportAsync(string monthEnd, string userId, string userRole);
        Task<byte[]> GenerateSalesActivitySummaryByRepAsync(string monthEnd, string userId, string userRole);
        Task<byte[]> GenerateCreditVettingPerformanceReportAsync(string startDateStr, string endDateStr);
        Task<byte[]> GenerateCreditVettingWeeklyReportAsync(string startDateStr, string endDateStr);
        Task<byte[]> GenerateDealerApplicationsReportAsync(string monthEnd, string userId, string userRole);
        Task<byte[]> GenerateOutstandingDealsReportAsync(string startDateStr, string endDateStr);
        Task<byte[]> GenerateVettingDeptActionReportAsync(string startDateStr, string endDateStr);
        Task<byte[]> GenerateSalesStatsByAreaCodeReportAsync(string monthEnd);
        Task<byte[]> GenerateWeeklyCommunicationSalesOfficeReportAsync(string dateFrom, string dateTo, string userGroup);
        Task<byte[]> GenerateGoodsCategoryPerformanceReportAsync(string startDateStr, string endDateStr);
        Task<byte[]> GenerateIncompleteInstallmentsReportAsync(string? startDateStr, string? endDateStr, string? crCtrlr);
        Task<byte[]> GenerateTrackingManifestsReportAsync(string? startDateStr, string? endDateStr, string? crCtrlr);
    }
}
