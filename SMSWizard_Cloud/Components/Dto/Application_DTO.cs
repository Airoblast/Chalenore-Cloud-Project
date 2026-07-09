using System.ComponentModel.DataAnnotations;

namespace SMSWizard_Cloud.Components.Dto
{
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
        public decimal? LivingCost { get; set; }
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

    public class RuleEngineResult
    {
        public bool Passed { get; set; } = true;
        public string Outcome { get; set; } = "Inprogress"; // e.g., Decline, Refer, Continue
        public string Reason { get; set; } = "Complete";
        public RuleDto TriggeredRule { get; set; } // The specific rule that caused the final outcome
    }
    public class RuleDto
    {
        public int RuleID { get; set; }
        // [Required] // Add validation attributes as needed
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        [Required]
        public string RuleName { get; set; }

        public string RuleKey { get; set; }
        [Required]
        public string RuleType { get; set; }
        public string ComparisonField { get; set; }
        public string ComparisonOperator { get; set; }
        public string ComparisonValue { get; set; }
        [Required]
        public string FailureAction { get; set; }
        public string FailureReason { get; set; }
        public bool IsActive { get; set; } = true;
        public bool SkipRepeatCust { get; set; }
    }

    public class CreditCheckRequest
    {
        public string ApplicationID { get; set; }
        public decimal NetIncome { get; set; }
        public decimal LivingExpenses { get; set; }
        public decimal ExistingDebtInstalments { get; set; }
        public decimal Rent { get; set; }
        public int CreditScore { get; set; }
        public string RequestType { get; set; }
        public string EmploymentType { get; set; }
    }

    public class CreditCheckResponse
    {
        public bool IsQualified { get; set; }
        public string QualificationMessage { get; set; }

        // Financials
        public decimal CalculatedFreeCash { get; set; }
        public decimal SurplusRatio { get; set; }

        // Loan Offer Details
        public decimal MaxTotalInstallment { get; set; } // Including Service Fee
        public decimal MaxLoanInstallment { get; set; }  // Excluding Service Fee (Used for PMT)
        public decimal AnnualInterestRate { get; set; }
        public decimal MonthlyInterestRate { get; set; }

        // Caps
        public decimal MaxLoanAmountCap { get; set; }    // The absolute max capital allowed (Risk/Salary Cap)
        public string CapReason { get; set; }            // e.g., "Risk Cap", "Salary Multiple"
    }
}
