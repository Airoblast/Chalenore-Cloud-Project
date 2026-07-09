using Microsoft.AspNetCore.Components.Forms;
using System.ComponentModel.DataAnnotations;

namespace SMSWizardREST.DTO
{
    public class dto_ApplicationsHomeScreenStats_Old
    {
        public int TotalApplications { get; set; }
        public int InProgress { get; set; }
        public int Approved { get; set; }
        public int Cancled { get; set; }
        public int Declined { get; set; }
        public decimal TotalValue { get; set; }

    }
    public class ApplicationWizardDetailDto
    {
        public decimal ApplicationID { get; set; }
        public string ClientName { get; set; }
        public string Id_number { get; set; }
        public string Permanent_contract { get; set; }
        public DateTime DateApplyed { get; set; }
        public string Appr_Decl { get; set; }
        public string Declined_Reason { get; set; }
        public decimal AgreedInstallment { get; set; }
        public int UploadedDocsError { get; set; }
        public int AdditionalInfoError { get; set; }
        public int IsDataCaptured { get; set; }
        public int EmploymentConfirmed { get; set; }
        public int ClientConfirmed { get; set; }
        public string AffordabilityStatus { get; set; }
        public int Signed { get; set; }
        public int RequiredDocsCount { get; set; }
        public decimal PreApprovedAmount { get; set; }
        public decimal CustomerConfirmationChangedAmount { get; set; }
        public decimal VettedFinalSalary { get; set; }
        public decimal VettedFinalAdditionalIncome { get; set; }
        public decimal VettedFinalDebitOrders { get; set; }
        public decimal VettedFinalExpenses { get; set; }
        public decimal Nettsalary { get; set; }
        public decimal AdditionalIncome { get; set; }
        public string Address1 { get; set; }
        public string Address2 { get; set; }
        public string Suburb { get; set; }
        public string City { get; set; }
        public string Province { get; set; }
        public string Postcode { get; set; }
        public decimal RentAmount { get; set; }
        public string Phone_cell { get; set; }
        public string CustomerEmail { get; set; }
        public string Sex { get; set; }
        public string CreditScore { get; set; }
        public decimal CPA_Instalment { get; set; }
        public decimal NLR_Instalment { get; set; }
        public decimal FinalSurplus { get; set; }
        public string Min_Score { get; set; }
        public decimal AgreedLoanAmount { get; set; }
        public string AgreedTerm { get; set; }
        public decimal? Vetted_Revised_Offer { get; set; }
        public decimal FinalAmount { get; set; }
        public decimal? ROFinalAmount { get; set; }
        public decimal? ROFinalInstallment { get; set; }
        public string ROFinalTerms { get; set; }
        public decimal? CCFinalAmount { get; set; }
        public decimal? CCFinalInstallment { get; set; }
        public string CCFinalTerms { get; set; }
        public decimal? FinalInstallment { get; set; }
        public string FinalTerms { get; set; }
        public string RepID { get; set; }
        public string RepName { get; set; }
        public string DealerID { get; set; }
        public string DealerName { get; set; }
        public string ConsultantID { get; set; }
        public string ConsultantName { get; set; }
        public string Authno { get; set; }
        public DateTime? ApprovedDatetime { get; set; }
        public string SubRepId { get; set; }
        public string SubRepName { get; set; }
        public string ContactPerson { get; set; }
        public string MonthEnd { get; set; }
        public string? DeclineBy { get; set; }
    }
    public class ApplicationStatusDto_Old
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

    public class UploadedFileDto_Old
    {
        public int FileId { get; set; }
        public string? DocumentType { get; set; }
        public string? FileName { get; set; }
        public DateTime DateUploaded { get; set; }
        public string? Error { get; set; }
        public string? URL { get; set; }
        public string? ErrorMessage { get; set; }
        public string? AiMessage { get; set; }
        public string? isDeleted { get; set; }
    }

    public class ApplicationImageDto_Old
    {
        public string ApplicationID { get; set; }
        public string? DocumentType { get; set; }
        public string? FileName { get; set; }
        public DateTime DateUploaded { get; set; }
        public IFormFile[]? Files { get; set; } // For uploaded files

    }

    public class ApplicationImageDtoUpload_Old
    {
        public string ApplicationID { get; set; }
        public string? DocumentType { get; set; }
        public string? FileName { get; set; }
        public DateTime DateUploaded { get; set; }
        public IReadOnlyList<IBrowserFile> Files { get; set; } // For uploaded files

    }

    public class ApplicationNoteDto_Old
    {
        public long ID { get; set; }
        public decimal? ApplicationID { get; set; }
        public string? Sender { get; set; }
        public string? UserID { get; set; }
        public string? Message { get; set; }
        public DateTime Timestamp { get; set; }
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
        public string Address { get; set; } = string.Empty;
        public string EmployerName { get; set; } = string.Empty;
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

        [Required(ErrorMessage = "Number of dependants is required.")]
        [Range(0, 100, ErrorMessage = "Number of dependants must be between 0 and 100.")]
        public int NumberofDependents { get; set; } = 0;

        // Debt Review Status: Changed to string? to enforce selection with [Required]
        [Required(ErrorMessage = "A selection for Debt Review is required.")]
        public string? DebtReviewChoice { get; set; } = null;
        public string Appr_Decl { get; set; } = string.Empty;
        public bool isStaffLoan { get; set; } = false;
        public decimal? PreApproveSurplus { get; set; }
        public double? Loan_amount { get; set; }
    }

    public class ApplicationProgressLogDto_Old
    {
        // LogID is auto-generated, so we don't need it for POST
        public decimal ApplicationID { get; set; }
        public string StepName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; } = DateTime.Now;
        public DateTime? EndDate { get; set; }
        public string Status { get; set; } = "Started";
        public string? UserID { get; set; }
        public string? Notes { get; set; }
    }

    public class ApplicationUpdatesDto_Old
    {
        public decimal ApplicationID { get; set; }
        public bool? AdditionalInfoError { get; set; }
        public string? AdditionalInfoErronNote { get; set; }
        public bool? UploadedDocsError { get; set; }
        public string? UploadedDocsErrorNote { get; set; }

        // You might need other columns from the old ApplicationUpdates, 
        // but based on your prompt, these are the new critical ones.
    }
    public class ApplicationLogDto_Old
    {
        public long ApplicationLogID { get; set; }
        public decimal ApplicationID { get; set; }
        public string LoggedByUserID { get; set; }
        public string LoggedByUserName { get; set; } // Friendly name for display
        public DateTime DateLogged { get; set; }
        public string LogType { get; set; } // e.g., "Note", "Status Change", "System Event"
        public string LogDetails { get; set; }
    }

    public class BankStatementFiles_Old
    {
        public string ApplicationID { get; set; }
        public string FilePath { get; set; }
        public string DocumentType { get; set; }
        public bool isOCR { get; set; }
    }

    public class EmploymentDetailsDto_Old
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
        public string EmployerAddress1 { get; set; }
        public string EmployerAddress2 { get; set; }
        public string EmployerAddress3 { get; set; }
        public string EmployerPostCode { get; set; }
    }

    public class ApprovalRequestDto_Old
    {
        public int ApplicationID { get; set; }
        public string UserID { get; set; }
        public string UserName { get; set; }
        public string ApprovalType { get; set; } // "Below10" or "Above10"
    }

    public class ApprovalStatusDto_Old
    {
        public int ApprovalsCount { get; set; }
        public int RequiredApprovals { get; set; }
        public int Below10Count { get; set; }
        public int Above10Count { get; set; }
        public bool IsFullyApproved { get; set; }
        public bool HasCurrentUserApproved { get; set; }
        public string Message { get; set; }
    }
}
