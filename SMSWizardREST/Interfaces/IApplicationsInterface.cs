using SMSWizardREST.DTO;
using SharedModels.DTO;

namespace SMSWizardREST.Interfaces
{
    public interface IApplicationsInterface
    {

        Task<IEnumerable<ApplicationStatusDto>> GetApplicationStatusAsync();
        Task<dto_ApplicationsHomeScreenStats> getHomeScreen();
        Task<IEnumerable<ApplicationStatusDto>> GetApplicationStatusAsyncTest();
        Task<dto_ApplicationsHomeScreenStats> getHomeScreenTest();
        Task<ServiceResponse<List<ApplicationNoteDto>>> GetApplicationNotesAsync(int applicationId);
        Task<ServiceResponse<bool>> PostApplicationNoteAsync(ApplicationNoteDto note);
        Task<ServiceResponse<List<dto_ApplicationReason>>> GetApplicationReasonsAsync(string? type = null);
        Task<ServiceResponse<List<dto_ApplicationReason>>> GetAllApplicationReasonsAsync();
        Task<ServiceResponse<bool>> SaveApplicationReasonAsync(dto_ApplicationReason reason);
        Task<ServiceResponse<bool>> ToggleApplicationReasonStatusAsync(int reasonId);
        Task<ServiceResponse<bool>> DeleteApplicationReasonAsync(int reasonId);

        // GET: Get all log entries for an application
        Task<ServiceResponse<List<ApplicationProgressLogDto>>> GetProgressLogAsync(int applicationId);

        // POST: Create a new log entry (e.g., starting a step or recording an error)
        Task<ServiceResponse<bool>> CreateProgressLogEntryAsync(ApplicationProgressLogDto logEntry);

        // PUT: Update an existing log entry (e.g., setting the EndDate and changing Status to 'Completed')
        Task<ServiceResponse<bool>> UpdateProgressLogEntryAsync(long logId, ApplicationProgressLogDto logEntry);
        Task<List<ApplicationLogDto>> GetApplicationLogsAsync(int applicationId);
        Task<EmploymentDetailsDto> GetEmploymentConfirmation(int applicationId);
        Task<AffordabilityDashboardDto> GetAffordabilityDashboardAsync(int applicationId);


        /// <summary>
        /// GET: Gets the full affordability report and all its line items for the vetting screen.
        /// </summary>
        Task<ServiceResponse<AffordabilityVettingDto>> GetAffordabilityVettingAsync(int applicationId);

        /// <summary>
        /// PUT: Updates the main affordability report (e.g., final vetted amounts, notes).
        /// </summary>
        Task<ServiceResponse<bool>> UpdateAffordabilityReportAsync(int reportId, AffordabilityReportDto reportDto);

        /// <summary>
        /// POST: Adds a new manual line item to a report.
        /// Returns the new item and the parent ApplicationId for the CreatedAtRoute response.
        /// </summary>
        Task<ServiceResponse<(AffordabilityItemDto newItem, int applicationId)>> AddAffordabilityItemAsync(AffordabilityItemDto itemDto);

        /// <summary>
        /// DELETE: Removes a specific line item from an affordability report.
        /// </summary>
        Task<ServiceResponse<bool>> DeleteAffordabilityItemAsync(int affordabilityItemId);

        Task<IEnumerable<BankTransactionDto>> GetBankStatementAsync(int applicationId);
        Task<IEnumerable<CreditReportAccountDto>> GetCreditReportAccountsAsync(int applicationId);


        Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationFilesAsync(int applicationId);


        Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationBankStatementFileAsync(int applicationId);

        Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationPayslipFileAsync(int applicationId);

        Task<ServiceResponse<bool>> CreateApplicationImgAsync(ApplicationImageDto ImageDto);

        Task<ServiceResponse<int>> CreateNewApplicationTestAsync();

        Task<ServiceResponse<bool>> DeleteApplicationFileAsync(long fileId, string UserID);


        Task<ServiceResponse<bool>> ResubmitApplicationFileAsync(long fileId);

        Task<ServiceResponse<bool>> ResetError(long fileId);
        Task<ServiceResponse<bool>> UpdateProFlashAsync(long fileId, string proFlash);
        Task<ServiceResponse<bool>> CreateManualAffordabilityReportAsync(long applicationId);

        Task<ServiceResponse<ApprovalStatusDto>> SubmitApprovalAsync(ApprovalRequestDto request);
        Task<ServiceResponse<ApprovalStatusDto>> GetApprovalStatusAsync(int applicationId, string currentUserId);

        Task<ServiceResponse<bool>> UpdateAffordabilityItemIsDebitAsync(int affordabilityItemId, bool isDebit);
        Task<ServiceResponse<bool>> UpdateAffordabilityItemIsDebitAsync_New(int affordabilityItemId, bool isDebit);
        // Add this inside IApplicationsInterface
        Task<ServiceResponse<bool>> UpdateApplicationFileAsync(long fileId, string ApplicationID, IFormFile file);
        Task<IEnumerable<ApplicationWizardDetailDto>> GetApplicationWizardDetailsAsync(DateTime dateFrom, DateTime dateTo);

        // --- Month End Management ---
        Task<IEnumerable<dto_MonthEndSummary>> GetMonthEndSummariesAsync();
        Task<IEnumerable<HeroHubApplicationGridDto>> GetApplicationsByMonthEndAsync(string monthEnd);
        Task<ServiceResponse<bool>> PerformMonthEndClosureAsync(string monthEnd, IEnumerable<int> excludedIds);
        Task<ServiceResponse<List<AffordabilityReportDto>>> GetAffordabilityReportsListAsync(int applicationId);
        Task<ServiceResponse<bool>> ActivateAffordabilityReportAsync(int applicationId, int reportId);
        Task<ServiceResponse<bool>> DeactivateAffordabilityReportAsync(int reportId);
        Task<IEnumerable<ApplicationHistoryDto>> GetApplicationsHistoryAsync();
    }
}
