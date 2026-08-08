using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO
{
    internal class dto_Application
    {
    }

    public class  dto_ApplicationsHomeScreenStats
    {
        public int TotalApplications { get; set; }
        public int InProgress { get; set; }
        public int Approved { get; set; }
        public int Cancled { get; set; }
        public int Declined { get; set; }
        public decimal TotalValue { get; set; }

    }

    public class ApplicationStatusDto
    {
        public string CLientName { get; set; }
        public string ApplicationID { get; set; }
        public int DateCaptured { get; set; }
        public decimal DealTotalValue { get; set; }
        public string Status { get; set; }
        public string Reason { get; set; }
        public string Notes { get; set; }
        public string ApplicationProgress { get; set; }
        public DateTime DateApplyed { get; set; }
    }

    public class ApplicationStepsDto
    {
        public int Step1 { get; set; }
        public string? Step1Error { get; set; }
        public int Step2 { get; set; }
        public string? Step2Error { get; set; }
        public int Step3 { get; set; }
        public string? Step3Error { get; set; }
        public int Step4 { get; set; }
        public string? Step4Error { get; set; }
        public int Step5 { get; set; }
        public string? Step5Error { get; set; }

    }

    public class UploadedFileDto
    {
        public int FileId { get; set; }
        public string? DocumentType { get; set; }
        public string? FileName { get; set; }
        public DateTime DateUploaded { get; set; }
        public string? Error { get; set; }
        public string? URL { get; set; }
        public string? ErrorMessage { get; set; }
        public bool? IsDeleted { get; set; }
        public string? AiMessage { get; set; }
        public string? Pro_Flash { get; set; }
        public long? TotalTokensUsed { get; set; }
        public long? StatsTokensUsed { get; set; }
    }

    public class ApplicationImageDto
    {
        public string ApplicationID { get; set; }
        public string? DocumentType { get; set; }
        public string? FileName { get; set; }
        public DateTime DateUploaded { get; set; }
        public IFormFile[]? Files { get; set; } // For uploaded files

    }


    public class ApplicationImageDtoUpload
    {
        public string ApplicationID { get; set; }
        public string? DocumentType { get; set; }
        public string? FileName { get; set; }
        public DateTime DateUploaded { get; set; }
        public IReadOnlyList<IBrowserFile> Files { get; set; } // For uploaded files

    }

    public class ApplicationNoteDto
    {
        public long ID { get; set; }
        public decimal? ApplicationID { get; set; }
        public string? Sender { get; set; }
        public string? UserID { get; set; }
        public string? Message { get; set; }
        public DateTime Timestamp { get; set; }
        public string Platform { get; set; } = "HeroHub"; // Default value for tracking source"
    }

    public class QuickCheckModel
    {
        [Required(ErrorMessage = "ID Number is required.")]
        // Assuming a typical 13-digit format for validation
        [RegularExpression(@"^\d{13}$", ErrorMessage = "ID Number must be 13 digits.")]
        public string? IdNumber { get; set; }

        [Required(ErrorMessage = "You must agree to the Privacy Policy and consent.")]
        [Range(typeof(bool), "true", "true", ErrorMessage = "You must agree to the terms to proceed.")]
        public bool HasConsented { get; set; }
    }

    // Helper Model for the two application forms (minimal fields for demo)
    public class ClientApplicationModel
    {
        [Required(ErrorMessage = "Name is required.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Surname is required.")]
        public string Surname { get; set; } = string.Empty;

        // Address and Employer Name are NOT required for the quick check, but are useful for previous data display
        [Required(ErrorMessage = "Address is required.")]
        public string Address { get; set; } = string.Empty;

        public string Suburb { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required.")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "PostalCode is required.")]
        public string PostalCode { get; set; } = string.Empty;
        public string EmployerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Employment Status is required.")]
        public string EmployerStatus { get; set; } = string.Empty;
        public string IDNo { get; set; } = string.Empty;
        public string DealerCode { get; set; } = string.Empty;
        public string CreatedByUserID { get; set; } = string.Empty;

        [Required(ErrorMessage = "Cell Number is required.")]
        [RegularExpression(@"^(\+27|0)\d{9}$", ErrorMessage = "Invalid South African cell number format.")]
        public string CellNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Salary is required.")]
        [Range(1, 10000000, ErrorMessage = "Salary must be greater than 0.")]
        public decimal Salary { get; set; } = 0;

        [Required(ErrorMessage = "Additional Income is required.")]
        [Range(0, 10000000, ErrorMessage = "Income must be a valid amount.")]
        public decimal AdditionalIncome { get; set; } = 0; // Changed to decimal for calculation

        [Range(0, 10000000, ErrorMessage = "Income must be a valid amount.")]
        public decimal RentAmount { get; set; } = 0; // Changed to decimal for calculation

        [Required(ErrorMessage = "Number of dependants is required.")]
        [Range(0, 100, ErrorMessage = "Number of dependants must be between 0 and 100.")]
        public int NumberofDependents { get; set; } = 0;

        // Debt Review Status: Changed to string? to enforce selection with [Required]
        [Required(ErrorMessage = "A selection for Debt Review is required.")]
        public string? DebtReviewChoice { get; set; } = null;
        public string? WhatsappChoice { get; set; } = null;
        public Guid? ReferrerGuid { get; set; } = null;
        public string Appr_Decl { get; set; } = string.Empty;
        public string EmploymentType { get; set; } = string.Empty;
        public string ApplicationSource { get; set; } = "D";
        public bool isStaffLoan { get; set; } = false;
        public decimal? PreApproveSurplus { get; set; }
        public double? Loan_amount { get; set; }
        public int? GoodsCategoryID { get; set; }
        public string? GoodsCategoryName { get; set; }
    }

    public class ApplicationProgressLogDto
    {
        // LogID is auto-generated, so we don't need it for POST
        public decimal ApplicationID { get; set; }
        public string StepName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; } = DateTime.Now;
        public DateTime? EndDate { get; set; }
        public string Status { get; set; } = "Started";
        public string? UserID { get; set; }
        public string? Notes { get; set; }
        public bool isWizard { get; set; }
    }

    public class ApplicationUpdatesDto
    {
        public decimal ApplicationID { get; set; }
        public bool? AdditionalInfoError { get; set; }
        public string? AdditionalInfoErronNote { get; set; }
        public bool? UploadedDocsError { get; set; }
        public string? UploadedDocsErrorNote { get; set; }

        // but based on your prompt, these are the new critical ones.
    }

    public class ApplicationLogDto
    {
        public long ApplicationLogID { get; set; }
        public decimal ApplicationID { get; set; }
        public string LoggedByUserID { get; set; }
        public string LoggedByUserName { get; set; }
        public DateTime DateLogged { get; set; }
        public string LogType { get; set; }
        public string LogDetails { get; set; }
        public bool isWizard { get; set; }
    }

    public class BankStatementFiles
    {
        public int id { get; set; }
        public string ApplicationID { get; set; }
        public string FilePath { get; set; }
        public string DocumentType { get; set; }
        public bool isOCR { get; set; }
        public bool? IsProcessing { get; set; }
        public string? Pro_Flash { get; set; }
        public long? TotalTokensUsed { get; set; }
        public long? StatsTokensUsed { get; set; }
    }

    public class ApplicationRepoRateDto
    {
        public long ID { get; set; }
        public DateTime Date { get; set; }
        public decimal Rate { get; set; }

        // The default in the DB is 0 (false), but this allows us to set it.
        public bool isActive { get; set; }
    }

    public class Dealer
    {
        public string DealerCode { get; set; }
        public string DealerName { get; set; }
        public string DealerType { get; set; }
        public int MinDealerScore { get; set; }
    }

   
    public class ApplicationGridDto
    {
        // --- Display Fields (The Grid uses these) ---
        public int ApplicationID { get; set; }
        public string Authno { get; set; }
        public string ClientName { get; set; }
        public string SalesRep {  get; set; }
        public string Dealer_code { get; set; }
        public DateTime? DateApplyed { get; set; }
        public decimal? DealTotalValue { get; set; }
        public string Status { get; set; }           // "Inprogress", "Approved"
        public string CurrentStep { get; set; }      // Calculated in C#
        public string RequiredAction { get; set; }   // Calculated in C#
        public string StepColorClass { get; set; }   // UI Helper
        public string StatusBadgeClass { get; set; } // UI Helper
        public string ApplicationSource { get; set; } = "D";

        // --- Raw Logic Fields (Used for Calculation only) ---
        public string Appr_Decl { get; set; }        // A, D, C, or Empty
        public string Reason { get; set; }
        public string? DeclineBy { get; set; }
        public decimal? AgreedInstallment { get; set; }
        public decimal? FinalInstallment { get; set; }
        public bool CustomerSig { get; set; }
        public bool UploadedDocsError { get; set; }
        public string? UploadedDocsErrorNote { get; set; }
        public bool AdditionalInfoError { get; set; }
        public string AffordabilityStatus { get; set; } // "Completed" etc.
        public bool IsDataCaptured { get; set; }
        public int RequiredDocsCount { get; set; }   // How many of the 3 required docs are uploaded
        public int BankStatementsCount { get; set; }
        public int IDDocumentCount { get; set; }
        public int PayslipCount { get; set; }
        public int OtherDocsCount { get; set; }
        public int UnreadNotificationCount { get; set; }
        public string AuthenticationStatus { get; set; } // "Authenticated", "Pending", "Failed"
        public bool EmploymentConfirmed { get; set; } // "Confirmed", "Unconfirmed", "Pending"
        public bool ClientConfirmed { get; set; } // "Confirmed", "Unconfirmed", "Pending"
        public string Permanent_contract { get; set; }
        public string RepName { get; set; }
        public string RepPhone { get; set; }
        public string RepID { get; set; }
        public string DealerName { get; set; }
        public string DealerPhone { get; set; }
        public string DealerID { get; set; }

        // --- Creator Info ---
        public string CreatorCode { get; set; }
        public string CreatorName { get; set; }
        public string CreatorPhone { get; set; }
        
        // --- Timestamps ---
        public DateTime? DataCapturedDate { get; set; }
        public DateTime? AgreedDateTime { get; set; }
        public DateTime? EmplymentconfirmedDateTime { get; set; }
        public DateTime? ClientconfirmedDateTime { get; set; }
        public DateTime? ApprovedDatetime { get; set; }
        public DateTime? AffordabilityReportDate { get; set; }
        public DateTime? DebiCheckDate { get; set; }
        public string Id_number { get; set; }

        // --- Durations ---
        public string CreationToOfferDuration { get; set; }
        public string OfferToDataCapturedDuration { get; set; }
        public string DataCapturedToAffordabilityDuration { get; set; }
        public string AffordabilityToEmploymentDuration { get; set; }
        public string EmploymentToClientDuration { get; set; }
        public string ClientToDebicheckDuration { get; set; }
        public string DebicheckToApprovalDuration { get; set; }
        public string? EmploymentNotes { get; set; }
        public string? AuthForm { get; set; }
        public string? CreatorContact { get; set; }
        public decimal? AgreedLoanAmount { get; set; }
        public decimal? FinalLoanAmount { get; set; }
        public string? MissingStatusString { get; set; }
        public int FieldsCaptured { get; set; }
        public int BusinessBankStatementsCount { get; set; }
        public int CompanyRegCount { get; set; }
        public int LetterOfDrawingsCount { get; set; }
        public int SASSALetterCount { get; set; }
    }

    public class HeroHubApplicationGridDto
    {
        // --- Display Fields ---
        public int ApplicationID { get; set; }
        public string DealerCode { get; set; }
        public string Authno { get; set; }
        public string ClientName { get; set; }
        public DateTime? DateApplyed { get; set; }
        public decimal? DealTotalValue { get; set; }
        public string Status { get; set; }
        public string CurrentStep { get; set; }
        public string RequiredAction { get; set; }
        public string StepColorClass { get; set; }
        public string StatusBadgeClass { get; set; }

        // --- Raw Logic Fields ---
        public string Appr_Decl { get; set; }
        public string MonthEnd { get; set; }
        public string Reason { get; set; }
        public string? DeclineBy { get; set; }
        public decimal? AgreedInstallment { get; set; }
        public bool UploadedDocsError { get; set; }
        public string? UploadedDocsErrorNote { get; set; }
        public bool AdditionalInfoError { get; set; }
        public string AffordabilityStatus { get; set; } // "Completed"

        // Step 5 Proxy: Checks if EmployerName/BankName are present
        public bool IsDataCaptured { get; set; }

        // Step 6 & 7 Flags
        public bool EmploymentConfirmed { get; set; }
        public bool ClientConfirmed { get; set; }

        public int BankStatementsCount { get; set; }
        public int IDDocumentCount { get; set; }
        public int PayslipCount { get; set; }
        public int OtherDocsCount { get; set; }
        public int Signed {  get; set; }
        public string AuthenticationStatus { get; set; }
        public string Permanent_contract { get; set; }
        public DateTime LastDateApproved { get; set; }

        // --- Creator Info ---
        public string CreatorCode { get; set; }
        public string CreatorName { get; set; }
        public string CreatorPhone { get; set; }

        public int UnreadNotificationCount { get; set; }

        public string RepName { get; set; }
        public string RepPhone { get; set; }
        public string RepID { get; set; }
        public string DealerName { get; set; }
        public string DealerPhone { get; set; }
        public string DealerID { get; set; }

        // --- Timestamps ---
        public DateTime? DataCapturedDate { get; set; }
        public DateTime? AgreedDateTime { get; set; }
        public DateTime? EmplymentconfirmedDateTime { get; set; }
        public DateTime? ClientconfirmedDateTime { get; set; }
        public DateTime? ApprovedDatetime { get; set; }
        public DateTime? AffordabilityReportDate { get; set; }
        public DateTime? DebiCheckDate { get; set; }
        public string Id_number { get; set; }

        // --- Durations ---
        public string CreationToOfferDuration { get; set; }
        public string OfferToDataCapturedDuration { get; set; }
        public string DataCapturedToAffordabilityDuration { get; set; }
        public string AffordabilityToEmploymentDuration { get; set; }
        public string EmploymentToClientDuration { get; set; }
        public string ClientToDebicheckDuration { get; set; }
        public string DebicheckToApprovalDuration { get; set; }

        public bool HasOCRBankStatement { get; set; }
        public bool HasOCRError { get; set; }
        public string LastUserID { get; set; }
        public string? LatestNote { get; set; }
        public string? CreatorContact { get; set; }
        public decimal? AgreedLoanAmount { get; set; }
        public decimal? FinalLoanAmount { get; set; }
        public decimal? PreApproveSurplus { get; set; }
        public string? MissingStatusString { get; set; }
        public int FieldsCaptured { get; set; }
        public int BusinessBankStatementsCount { get; set; }
        public int CompanyRegCount { get; set; }
        public int LetterOfDrawingsCount { get; set; }
        public int SASSALetterCount { get; set; }
    }

    public class ConsultentDetails_DTO
    {
               public string PName { get; set; }
        public string CellNo { get; set; }
        }

    public class User_DTO
    {
        public string PName { get; set; }
        public string ID { get; set; }
    }

    public class SubmitApplicationRequestDto
    {
        public ClientApplicationModel ApplicationData { get; set; }
        public string UserID { get; set; }
        public string DealerCode { get; set; }
        public string? WixPayload { get; set; }
    }

    public class AffordabilityDashboardDto
    {
        // Credit Bureau Metrics
        public int TotalNumberOfOpenAccounts { get; set; }
        public decimal TotalInstallmentsAmount { get; set; }
        public int TotalAccountsInArrears { get; set; }
        public int AccountsWithAnyMissedPayments { get; set; }
        public int MaxMissedPaymentsInPortfolio { get; set; }

        // Salary/Income Metrics
        public int NumberOfSalaryPayments { get; set; }
        public decimal TotalSalaryPaymentsAmount { get; set; }
        public double AverageSalaryPaymentAmount { get; set; }
        public int NumberOfOtherIncome { get; set; }
        public decimal TotalOtherIncomeAmount { get; set; }
        public double AverageOtherIncomeAmount { get; set; }

        // Expense/Debit Order Metrics
        public int NumberOfDebitOrder { get; set; }
        public decimal TotalDebitOrderAmount { get; set; }
        public double AverageDebitOrderAmountPerMonth { get; set; }

        // Report Summary Metrics
        // Note: Decimals are used for currency/amounts, int for counts
        public int CCAWorstMonthsArrears { get; set; }
        public int CCAActiveAccounts { get; set; }
        public decimal CCABalanceExposure { get; set; }
        public decimal CCAMonthlyInstallment { get; set; }
        public decimal CCACumulativeArrears { get; set; }
        public decimal HighestJudgement { get; set; }
        public int CCA12MEnquiriesByClient { get; set; }
        public int CCA12MPositiveLoans { get; set; }
        public int CCA12MHighestMonthsInArrears { get; set; }

        public string RiskType { get; set; }
        public int Score { get; set; }
        public string DeclineReason1 { get; set; }
        public string DeclineReason2 { get; set; }
        public string DeclineReason3 { get; set; }
        public string DeclineReason4 { get; set; }
        public string DeclineReason5 { get; set; }
    }

    public class ApprovalRequestDto
    {
        public int ApplicationID { get; set; }
        public string UserID { get; set; }
        public string UserName { get; set; }
        public string ApprovalType { get; set; } // "Below10" or "Above10"
    }

    public class ApprovalStatusDto
    {
        public int ApprovalsCount { get; set; }
        public int RequiredApprovals { get; set; }
        public int Below10Count { get; set; }
        public int Above10Count { get; set; }
        public bool IsFullyApproved { get; set; }
        public bool HasCurrentUserApproved { get; set; }
        public string Message { get; set; }
        public List<ApprovalHistoryDto> ApprovalHistory { get; set; } = new List<ApprovalHistoryDto>();
    }

    public class ApprovalHistoryDto
    {
        public string UserName { get; set; }
        public string UserID { get; set; }
        public string ApprovalType { get; set; }
        public DateTime DateApproved { get; set; }
    }

    public class EmploymentDetailsDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeSurname { get; set; }
        public string EmployeeIDNumber { get; set; }

        public string EmployerName { get; set; }
        public string Site_Company { get; set; }
        public string Occupation { get; set; }
        public decimal NettSalary { get; set; }
        public string TimeEmployed { get; set; }
        public string EmploymentType { get; set; }
        public string SupervisorContact { get; set; }
        public string ClockNo { get; set; }
        public bool IsConfirmed { get; set; } = false;
    }

    public class ReassignApplicationDto
    {
        public int ApplicationID { get; set; }
        public string NewDealerCode { get; set; } = string.Empty;
    }

    public class dto_MonthEndSummary
    {
        public string MonthEnd { get; set; }
        public int TotalApplications { get; set; }
        public int TotalApproved { get; set; }
        public int TotalDeclined { get; set; }
        public int TotalCancelled { get; set; }
        public decimal TotalApprovedValue { get; set; }

        // New fields for report
        public int StoresSubmitting { get; set; }
        public int ActiveStores { get; set; }
    }

    public class dto_ApplicationMonthEndReportRow
    {
        public string Metric { get; set; }
        public string Month1 { get; set; }
        public string Month2 { get; set; }
        public string Month3 { get; set; }
        public string Month4 { get; set; }
    }

    public class dto_ApplicationMonthEndReportData
    {
        public List<dto_ApplicationMonthEndReportRow> Rows { get; set; } = new List<dto_ApplicationMonthEndReportRow>();
        public List<string> MonthLabels { get; set; } = new List<string>();
    }

    public class ApplicationHistoryDto
    {
        public int ApplicationId { get; set; }
        public string DealerCode { get; set; }
        public string Id_number { get; set; }
        public string Authno { get; set; }
        public string ClientName { get; set; }
        public string Status { get; set; }
        public string Reason { get; set; }
    }

    public class DeclineOvercommittedResultDto
    {
        public int TotalProcessed { get; set; }
        public int TotalDeclined { get; set; }
        public List<string> DeclinedApplicationIds { get; set; } = new List<string>();
    }
}

