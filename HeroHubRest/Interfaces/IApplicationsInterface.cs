using SharedModels.DTO;
using SharedModels.Modles;

namespace HeroHubRest.Interfaces
{
    public interface IApplicationsInterface
    {

        Task<List<string>> getSuburbs();
        Task<List<dto_SuburbCity>> getSuburbsFull();
        Task<List<string>> getCitys(string Suburb);
        Task<List<string>> getPostalCode(string Suburb);
        Task<dto_ApplicationsHomeScreenStats> getHomeScreen(string UserID);
        Task<dto_ApplicationsHomeScreenStats> getHomeScreenPreviousMonth(string UserID, string? monthEnd = null);
        Task<IEnumerable<ApplicationStatusDto>> GetApplicationStatusAsync(string userId);
        Task<ServiceResponse<bool>> CancelApplicationAsync(int applicationId, string reason, string? category = null, string? userId = null);
        Task<ServiceResponse<bool>> DeclineApplicationAsync(int applicationId, string reason, string? category = null, string? secondaryReason = null, string? userId = null, string? declineBy = null);
        Task<ServiceResponse<List<dto_ApplicationReason>>> GetApplicationReasonsAsync(string? type = null);
        Task<ServiceResponse<List<dto_ApplicationReason>>> GetAllApplicationReasonsAsync();
        Task<ServiceResponse<bool>> SaveApplicationReasonAsync(dto_ApplicationReason reason);
        Task<ServiceResponse<bool>> ToggleApplicationReasonStatusAsync(int reasonId);
        Task<ServiceResponse<bool>> DeleteApplicationReasonAsync(int reasonId);

        Task<AdditionalInfoFormDto> GetApplicationDetailsAsync(int applicationId);
        Task<AdditionalInfoFormDtoWizard> GetApplicationDetailsWizardAsync(int applicationId);
        Task<List<AdditionalInfoFormDto>> GetPreviusApplicationDetailsAsync(string Id_number);
        Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationFilesAsync(int applicationId);
        Task<ServiceResponse<IEnumerable<UploadedFileDto>>> GetApplicationFilesClientAsync(int applicationId);
        Task<ServiceResponse<bool>> UpdateApplicationDetailsAsync(AdditionalInfoFormDto applicationDetails, string userId);

        Task<ServiceResponse<bool>> CreateApplicationImgAsync(ApplicationImageDto ImageDto);
        Task<ApplicationStepsDto> GetApplicationStepsAsync(int applicationId);

        Task<ServiceResponse<List<ApplicationNoteDto>>> GetApplicationNotesAsync(int applicationId);
        Task<ServiceResponse<bool>> PostApplicationNoteAsync(ApplicationNoteDto note);

        // GET: Get all log entries for an application
        Task<ServiceResponse<List<ApplicationProgressLogDto>>> GetProgressLogAsync(int applicationId);

        // POST: Create a new log entry (e.g., starting a step or recording an error)
        Task<ServiceResponse<bool>> CreateProgressLogEntryAsync(ApplicationProgressLogDto logEntry);

        // PUT: Update an existing log entry (e.g., setting the EndDate and changing Status to 'Completed')
        Task<ServiceResponse<bool>> UpdateProgressLogEntryAsync(long logId, ApplicationProgressLogDto logEntry);
    


        /////////////////////Adding New Application//////////////////
        
        Task<ServiceResponse<int>> CreateNewApplicationAsync(ClientApplicationModel newApplication);

        ///////////////////// Client Application Retrieval //////////////////

        // New method to fetch the latest application details by client ID number
        Task<ClientApplicationModel?> GetLastApplicationByClientIDAsync(string idNumber);

        Task<ApplicationUpdatesDto> GetApplicationUpdatesAsync(int applicationId);

        Task<ServiceResponse<bool>> UpdateApplicationStatusAndReasonAsync(int applicationId, string apprDeclStatus, string reason);

        Task<List<ApplicationLogDto>> GetApplicationLogsAsync(int applicationId);


        /// <summary>
        /// Gets the single active repo rate.
        /// </summary>
        Task<ServiceResponse<ApplicationRepoRateDto>> GetActiveRepoRateAsync();

        /// <summary>
        /// Gets a list of all repo rates for history.
        /// </summary>
        Task<ServiceResponse<List<ApplicationRepoRateDto>>> GetAllRepoRatesAsync();

        /// <summary>
        /// Gets a specific repo rate by its ID.
        /// </summary>
        Task<ServiceResponse<ApplicationRepoRateDto>> GetRepoRateByIdAsync(long id);

        /// <summary>
        /// Creates a new repo rate entry.
        /// </summary>
        Task<ServiceResponse<long>> CreateRepoRateAsync(ApplicationRepoRateDto rateDto);

        /// <summary>
        /// Updates an existing repo rate entry.
        /// </summary>
        Task<ServiceResponse<bool>> UpdateRepoRateAsync(ApplicationRepoRateDto rateDto);

        /// <summary>
        /// Marks a specific repo rate as inactive.
        /// </summary>
        Task<ServiceResponse<bool>> DeactivateRepoRateAsync(long id);

        /// <summary>
        /// Calculates and updates the PreApproveSurplus for a specific application.
        /// </summary>
        Task<ServiceResponse<bool>> UpdatePreApprovalSurplusAsync(int applicationId, decimal income);

        /// <summary>
        /// Directly updates the PreApproveSurplus value for a specific application.
        /// </summary>
        Task<ServiceResponse<bool>> UpdatePreApproveSurplusDirectAsync(int applicationId, decimal amount);

        /// <summary>
        /// Gets the applicable interest rate based on loan type and client income.
        /// </summary>
        Task<ServiceResponse<decimal>> GetInterestRateAsync(string dlrType, decimal nettIncome, string ApplicationID);

        Task<ServiceResponse<bool>> UpdateApplicationAgreeDetailsAsync(AdditionalInfoFormDto applicationDetails);

        Task<ServiceResponse<bool>> UpdateApplicationCancelDetailsAsync(AdditionalInfoFormDto applicationDetails);

        Task<ServiceResponse<bool>> DeleteApplicationFileAsync(long fileId, string UserID);
        Task<ServiceResponse<decimal>> GetExperianInstallments(string ApplicationID);

        Task<ServiceResponse<bool>> UpdateApplicationClientAsync(AdditionalInfoFormDto applicationDetails);
        Task<ServiceResponse<bool>> UpdateApplicationEmploymentAsync(AdditionalInfoFormDto applicationDetails);

        Task<IEnumerable<AffordabilityReportDto>> GetVettingReport(string ApplicationID);
        Task<ServiceResponse<bool>> UpdateApplicationFinalLoanDetailsAsync(AdditionalInfoFormDto applicationDetails);

        Task<ServiceResponse<bool>> PostSignature(Signature _Sig);

        Task CheckAndSetDataCapturedAsync(string applicationId);

        Task<ServiceResponse<bool>> PostResetSignature(Signature _Sig);

        Task<IEnumerable<ApplicationGridDto>> GetInProgressApplicationsAsync(string userId);
        Task<IEnumerable<ApplicationGridDto>> GetInProgressApplicationsPreviousMonthAsync(string userId, string? monthEnd = null);
        Task<List<string>> GetPreviousMonthEndsAsync();
        Task<IEnumerable<HeroHubApplicationGridDto>> GetHeroHubApplicationsAsync(string userId);
        Task<IEnumerable<HeroHubApplicationGridDto>> GetHeroHubApplicationsByApplicationAsync(string ApplicationID);
        Task<ServiceResponse<decimal>> GetMaxLoanAmountAsync(int score);
        Task<HeroHubVettingStatsDto> GetHeroHubVettingStatsAsync(string userId);


        Task<ServiceResponse<int>> GetApplicationScore(string ApplicationID);

        Task<ServiceResponse<int>> ProcessApplicationWorkflowAsync(SubmitApplicationRequestDto request);

        Task<byte[]> GetApplicationExportCsvAsync();
        Task<byte[]> GetApplicationExportCsvLegacyAsync();

        Task<ServiceResponse<string>> SendApplicationNotification(string ApplicationID, string TemplateName, string CellNo, bool Button, string Par1, string? Par2, string? Par3, string? Par4);
        Task<ServiceResponse<string>> SendApplicationNotificationConsultent(string ApplicationID, string TemplateName, string CellNo, bool Button, string Par1, string? Par2, string? Par3, string? Par4);

        Task UpdateIntrestRate(string applicationId, string DealerCode, decimal Salary);

        Task<ServiceResponse<bool>> UpdateCustomerConfirmationFinalsAsync(AdditionalInfoFormDto applicationDetails);

        Task<ServiceResponse<bool>> RequestNewCreditReport(string ApplicationID, string? userId = null);

        Task<ServiceResponse<bool>> ReinstateApplicationAsync(int applicationId, decimal additionalIncome, string notes, string? userId = null);
        Task<ServiceResponse<bool>> UpdateReinstateApplicationAsync(AdditionalInfoFormDto applicationDetails);
        Task<ServiceResponse<bool>> AutomateReinstateApplicationAsync(int applicationId, decimal additionalIncome, string notes, string? userId = null);

        Task<decimal> GetAllExperianExpensysAsync(string applicationId);

        Task<int> GetCreditScoreAsync(string applicationId);
        Task<ServiceResponse<bool>> ChangeDealerCodeAsync(int applicationId, string NewDealerCode);

        Task<ServiceResponse<bool>> SubmitRegistrationRequestAsync(NewUserProfileDto request);

        Task<ServiceResponse<bool>> ResetApplicationSignaturesAsync(int applicationId);
        Task<ServiceResponse<bool>> IncludeSpouseAsync(int applicationId);

        Task<ServiceResponse<bool>> IsRepeatCustomerAsync(int applicationId);

        Task<ServiceResponse<bool>> PostLoanAgreementAuditAsync(LoanAgreementAuditDto auditDto);
        Task<ServiceResponse<List<LoanAgreementAuditDto>>> GetLoanAgreementAuditsAsync(int applicationId);
        Task<ServiceResponse<bool>> CreateDebiCheckMandateAuditLogAsync(int applicationId, string? userId);
        Task<IEnumerable<HeroHubApplicationGridDto>> GetReassignableApplicationsAsync(string userId);
        Task<ServiceResponse<int>> ProcessAllInProgressApplicationsAsync();
        Task<dto_ApplicationMonthEndReportData> GetApplicationMonthEndReportDataAsync();
        Task<ServiceResponse<bool>> OverrideFileErrorAsync(long fileId, string? userId = null);
        Task<ServiceResponse<bool>> ResubmitApplicationFileAsync(long fileId);
        Task<IEnumerable<ApplicationGridDto>> GetStaffLoanApplicationsAsync();
        Task<ServiceResponse<bool>> SaveStaffLoanAffordabilityReportAsync(AffordabilityReportDto reportDto);
        Task<IEnumerable<ApplicationHistoryDto>> GetApplicationsHistoryAsync();
        Task<ServiceResponse<int>> ProcessStaffLoanWorkflowAsync(SubmitApplicationRequestDto request);
        Task<ServiceResponse<DeclineOvercommittedResultDto>> DeclineOvercommittedApplicationsAsync();
    }
}
