using System.ComponentModel.DataAnnotations;

namespace SMSWizard_Cloud.Components.Dto
{
    public class AffordabilityReportDto
    {
        public int AffordabilityReportId { get; set; }
        public int? ApplicationId { get; set; }
        public int? CustomerId { get; set; }
        public DateTime ReportDate { get; set; }
        public string Status { get; set; }

        // System Calculated
        public decimal SystemCalculatedSalary { get; set; }
        public decimal SystemCalculatedAdditionalIncome { get; set; }
        public decimal SystemCalculatedExpenses { get; set; }
        public decimal SystemCalculatedDebitOrders { get; set; }

        // Vetted Final (Editable by Vetting Dept)
        public decimal VettedFinalSalary { get; set; }
        public decimal VettedFinalAdditionalIncome { get; set; }
        public decimal VettedFinalExpenses { get; set; }
        public decimal VettedFinalDebitOrders { get; set; }
        public decimal RentAmount { get; set; }

        // Other
        public decimal LivingExpenses { get; set; }
        public decimal SurplusBefore { get; set; }
        public decimal FinalSurplus { get; set; }
        public decimal FinalMaxInstallment { get; set; }
        public decimal? VettedAmount { get; set; }
        public decimal? VettedInstallment { get; set; }
        public int? VettedTerm { get; set; }

        // Audit
        public string VettedByUserId { get; set; }

     
        public string? VettingNotes { get; set; }
        public DateTime? VettingDateTime { get; set; }
        public bool Active { get; set; } = true;
    }

    /// <summary>
    /// DTO for the AffordabilityItem table.
    /// Represents a single line item (e.g., a salary payment, a debit order).
    /// </summary>
    public class AffordabilityItemDto
    {
        public int AffordabilityItemId { get; set; }
        public int AffordabilityReportId { get; set; }
        public string ItemType { get; set; } // 'Salary', 'AdditionalIncome', 'MonthlyExpense', 'DebitOrder', 'ExperianAccount'
        public string Source { get; set; } // 'BankStatement', 'Experian', 'ManualAddition'
        public DateTime? Date { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
        public bool IsRecurring { get; set; }
        public bool IsManual { get; set; }
        public string? Notes { get; set; }
        public bool isDebit { get; set; }
    }

    /// <summary>
    /// A composite DTO that packages all data needed for the vetting screen in one call.
    /// Contains the main report header and all its line items, pre-grouped.
    /// </summary>
    public class AffordabilityVettingDto
    {
        public AffordabilityReportDto Report { get; set; }
        public List<AffordabilityItemDto> SalaryItems { get; set; }
        public List<AffordabilityItemDto> AdditionalIncomeItems { get; set; }
        public List<AffordabilityItemDto> MonthlyExpenseItems { get; set; }
        public List<AffordabilityItemDto> DebitOrderItems { get; set; }
        public List<AffordabilityItemDto> ExperianAccountItems { get; set; }
        public List<AffordabilityItemDto> AcceptedIntallment { get; set; }

        public AffordabilityVettingDto()
        {
            Report = new AffordabilityReportDto();
            SalaryItems = new List<AffordabilityItemDto>();
            AdditionalIncomeItems = new List<AffordabilityItemDto>();
            MonthlyExpenseItems = new List<AffordabilityItemDto>();
            DebitOrderItems = new List<AffordabilityItemDto>();
            ExperianAccountItems = new List<AffordabilityItemDto>();
        }
    }

    public class AdditionalInfoFormReinStateDto
    {
        // Fields from the old DTO (kept for mapping)
        public int ApplicationID { get; set; }
        
        [StringLength(255)] public string? Surname { get; set; }
        [StringLength(50)] public string? Title { get; set; }
        [StringLength(255)] public string? Firstname1 { get; set; }
        [StringLength(255)] public string? Secondname { get; set; }
        [StringLength(255)] public string? Thirdname { get; set; }
        [StringLength(45)] public string? Id_number { get; set; }
        [StringLength(255)] public string? Reason { get; set; }

        [StringLength(45)] public string? Permanent_contract { get; set; }
        public double? Nettsalary { get; set; }

        // Additional Income
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? AdditionalIncome { get; set; }
        public double? RentAmount { get; set; }
        public DateTime? DateApplyed { get; set; }
        public string? LastUserID { get; set; }
    }
    public class AdditionalInfoFormDto
    {
        // Fields from the old DTO (kept for mapping)
        public int ApplicationID { get; set; }
        public int? AuthNo { get; set; }

        // --- NEW/UPDATED FIELDS FROM ApplicationData TABLE ---
        // Basic Info - New fields from ApplicationData to potentially update loanApplications_internal data
        [StringLength(255)] public string? Surname { get; set; }
        [StringLength(50)] public string? Title { get; set; }
        [StringLength(255)] public string? Firstname1 { get; set; }
        [StringLength(255)] public string? Secondname { get; set; }
        [StringLength(255)] public string? Thirdname { get; set; }
        [StringLength(45)] public string? Id_number { get; set; }
        [StringLength(45)] public string? Phone_cell { get; set; }
        [StringLength(45)] public string? Dealer_code { get; set; }
        public decimal? DealTotalValue { get; set; }

        [StringLength(255)] public string? Occupation { get; set; }
        [StringLength(45)] public string? Permanent_contract { get; set; }
        [StringLength(45)] public string? ContractType { get; set; }
        public double? Nettsalary { get; set; }
        [StringLength(45)] public string? Months_employed { get; set; }
        public DateTime? Date_of_birth { get; set; }
        [StringLength(45)] public string? Owner_tenant { get; set; }
        [StringLength(255)] public string? Address1 { get; set; }
        [StringLength(255)] public string? Address2 { get; set; }
        [StringLength(100)] public string? Suburb { get; set; }
        [StringLength(255)] public string? City { get; set; }
        [StringLength(255)] public string? Province { get; set; }
        [StringLength(45)] public string? Postcode { get; set; }
        [StringLength(45)] public string? Country { get; set; }
        public double? Loan_amount { get; set; }
        [StringLength(45)] public string? WhatsAppNo { get; set; }
        [StringLength(255)] public string? CustomerEmail { get; set; }
        [StringLength(45)] public string? Sex { get; set; }
        [StringLength(45)] public string? Marital_status { get; set; }
        public bool? Spouse_employed { get; set; }
        public bool? DualMandate { get; set; }
        public bool? Marketing_question { get; set; }

        [StringLength(50)] public string? KnownAs { get; set; }
        [StringLength(150)] public string? PostalAddress { get; set; }
        public decimal? RentAmount { get; set; }
        public int? HowLong { get; set; } // Years at current address
        public int? NumberofDependents { get; set; }

        // Spouse Personal Details
        [StringLength(50)] public string? SpouseName { get; set; }
        [StringLength(15)] public string? SpouseCell { get; set; }
        [StringLength(15)] public string? SpouseWorkNo { get; set; }
        [StringLength(13)] public string? SpouseIDNo { get; set; }
        [StringLength(80)] public string? SpouseEmail { get; set; }

        // Additional Income Reason
        [StringLength(250)] public string? AdditionalIncomeReason { get; set; }

        // Previous Address
        [StringLength(150)]
        //[RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? PrevAddress1 { get; set; }
        [StringLength(150)]
        //[RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? PrevAddress2 { get; set; }

        // Debt Review
        [StringLength(5)] public string? DebtReviewYes { get; set; } // New field
        // [Required(ErrorMessage = "Please make a selection.")]
        [StringLength(5)] public string? DebtReviewNo { get; set; } = "No"; // Kept, but now DebtReviewNo

        // Employment (Primary)
        // [Required]
        public string? EmployerName { get; set; }
        public string? Site_Company { get; set; }
        [StringLength(45)] public string? Phone_work_area_code { get; set; } // New field
        [StringLength(45)] public string? Phone_work_number { get; set; }    // New field
        [StringLength(150)]
        //[RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerAddress1 { get; set; }
        [StringLength(150)]
       // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerAddress2 { get; set; }
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerAddress3 { get; set; }
        [StringLength(5)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerPostCode { get; set; }
        [StringLength(50)]
       // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerClockNo { get; set; }
        [StringLength(50)]
       // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerOcupation { get; set; }
        // [Required]
        public decimal? EmployerNetSalery { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? EmployerHowLongYears { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? EmployerHowLongMonths { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerDepartment { get; set; }
        [StringLength(15)]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        //[Required]
        public string? EmployerPayDate { get; set; }
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerNameOfSupervisor { get; set; }

        [StringLength(150)]
        //[EmailAddress]
        public string? EmployerHREmail { get; set; }

        // Spouse Employment (Secondary)
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerName1 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerAddress11 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerAddress21 { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerClockNo1 { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerOcupation1 { get; set; }
        public decimal? SEmployerNetSalery1 { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerHowLong1 { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerDepartment1 { get; set; }
        [StringLength(15)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerPayDate1 { get; set; }
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerNameOfSupervisor1 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerHREmail1 { get; set; }

        // Additional Income
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string AdditionalIncome { get; set; }

        // Relatives
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveName1 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveRelationship1 { get; set; }
        // [Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress11 { get; set; }
        // [Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress12 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveEmployer1 { get; set; }
        //[Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveHome1 { get; set; }
        // [Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveWork1 { get; set; }

        //[Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveName2 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveRelationship2 { get; set; }
        // [Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress21 { get; set; }
        //[Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress22 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveEmployer2 { get; set; }
        // [Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveHome2 { get; set; }
        //[Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveWork2 { get; set; }

        [StringLength(10)]
        public string? PrefAccountID { get; set; }
        // Loan Details
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description1 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description2 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description3 { get; set; }
        public decimal? Total1 { get; set; }
        public decimal? Total2 { get; set; }
        public decimal? Total3 { get; set; }

        // Bank Details
        // [Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? BankName { get; set; }
        // [Required]
        [StringLength(20)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Branch { get; set; }
        // [Required]
        public decimal? AccountNo { get; set; }
        // [Required]
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? AccountType { get; set; }
        // [Required]
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? MethodeOfPayment { get; set; }
        //[Required]
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? DebitOrderDate { get; set; }

        // Signature and Agreement Fields (New from ApplicationData)
        public string? CustomerSig { get; set; }
        public string? SpouseSig { get; set; }
        public string? ConsSig { get; set; }
        public bool? DebitOrderAgree { get; set; }
        public bool? TandCAgree { get; set; }
        public bool? PreAgreement { get; set; }
        public bool? MarketingYes { get; set; }
        [StringLength(50)] public string? CustomerSigDate { get; set; }
        [StringLength(50)] public string? SpouseSigDate { get; set; }
        [StringLength(50)] public string? ConsSigDate { get; set; }
        public DateTime? SignedEmailSend { get; set; }
        [StringLength(50)] public string? SalesPerson { get; set; }
        public bool? PopiYes { get; set; }
        public bool? Peppip { get; set; }

        // Read-only/System Fields - Not typically for update but included for completeness in a full DTO
        public decimal? EntryID { get; set; }
        [StringLength(50)] public string? Status { get; set; }
        [StringLength(1)] public string? Appr_Decl { get; set; }
        [StringLength(150)] public string? Reason { get; set; }
        [StringLength(45)] public string? Dealer_ConsultantCode { get; set; }
        public decimal? PreApproveSurplus { get; set; }
        public decimal? IntrestRate { get; set; }
        public decimal? AgreedInstallment { get; set; }
        public decimal? AgreedTerm { get; set; }
        public decimal AgreedLoanAmount { get; set; }
        public bool? AffordabilityApproved { get; set; }
        public decimal? AffordabilityAmount { get; set; }
        public decimal? FinalInstallment { get; set; }
        public decimal? FinalTerm { get; set; }
        public decimal? FinalLoanAmount { get; set; }
        public bool? EmploymentConfirmed { get; set; }
        public bool? ClientConfirmed { get; set; }
        public string? ClientconfirmedDateTime { get; set; }
        public string? EmploymentConfirmedUserID { get; set; }
        public string? ClientConfirmedUserID { get; set; }
        public string? DoM { get; set; }
        public DateTime? FDD { get; set; }
        public string? MandateFequincy { get; set; }
        public string? AmplifinEmplyer { get; set; }
        public string? EmploymentNotes { get; set; }

        public DateTime? DateEngaged { get; set; }
        public DateTime? ContractStartDate { get; set; }
        public DateTime? ContractEndDate { get; set; }
        public bool IsShortTimePending { get; set; }
        public bool IsRetrenchmentPending { get; set; }
        public bool IsDismissalPending { get; set; }
        public bool IsQuestionsAsked { get; set;  }

        public string PayFrequency { get; set; } // Monthly, Weekly, Fortnightly
        public string PayDayOfWeek { get; set; } // Monday, Tuesday, etc.

        public string? AuthForm { get; set; }
        public string? LastUserID { get; set; }
        public DateTime? Extract_Date { get; set; }


    }

    public class AdditionalInfoFormDtoWizard
    {
        // Fields from the old DTO (kept for mapping)
        public int ApplicationID { get; set; }
        public decimal? Authno { get; set; }

        // --- NEW/UPDATED FIELDS FROM ApplicationData TABLE ---
        // Basic Info - New fields from ApplicationData to potentially update loanApplications_internal data
        [StringLength(255)] public string? Surname { get; set; }
        [StringLength(50)] public string? Title { get; set; }
        [StringLength(255)] public string? Firstname1 { get; set; }
        [StringLength(255)] public string? Secondname { get; set; }
        [StringLength(255)] public string? Thirdname { get; set; }
        [StringLength(45)] public string? Id_number { get; set; }
        [StringLength(45)] public string? Phone_cell { get; set; }
        [StringLength(45)] public string? Dealer_code { get; set; }
        public decimal? DealTotalValue { get; set; }

        [StringLength(255)] public string? Occupation { get; set; }
        [StringLength(45)] public string? Permanent_contract { get; set; }
        [StringLength(45)] public string? ContractType { get; set; }
        public double? Nettsalary { get; set; }
        [StringLength(45)] public string? Months_employed { get; set; }
        public DateTime? Date_of_birth { get; set; }
        [StringLength(45)] public string? Owner_tenant { get; set; }
        [StringLength(255)] public string? Address1 { get; set; }
        [StringLength(255)] public string? Address2 { get; set; }
        [StringLength(100)] public string? Suburb { get; set; }
        [StringLength(255)] public string? City { get; set; }
        [StringLength(255)] public string? Province { get; set; }
        [StringLength(45)] public string? Postcode { get; set; }
        [StringLength(45)] public string? Country { get; set; }
        public double? Loan_amount { get; set; }
        [StringLength(45)] public string? WhatsAppNo { get; set; }
        [StringLength(255)] public string? CustomerEmail { get; set; }
        [StringLength(45)] public string? Sex { get; set; }
        [StringLength(45)] public string? Marital_status { get; set; }
        public bool? Spouse_employed { get; set; }
        public bool? includeSpouse { get; set; }
        public bool? DualMandate { get; set; }
        public bool? Marketing_question { get; set; }
        public bool isStaffLoan { get; set; } = false;

        [StringLength(50)] public string? KnownAs { get; set; }
        [StringLength(150)] public string? PostalAddress { get; set; }
        public decimal? RentAmount { get; set; }
        public int? HowLong { get; set; } // Years at current address
        public int? NumberofDependents { get; set; }

        // Spouse Personal Details
        [StringLength(50)] public string? SpouseName { get; set; }
        [StringLength(15)] public string? SpouseCell { get; set; }
        [StringLength(15)] public string? SpouseWorkNo { get; set; }
        [StringLength(13)] public string? SpouseIDNo { get; set; }
        [StringLength(80)] public string? SpouseEmail { get; set; }

        // Additional Income Reason
        [StringLength(250)] public string? AdditionalIncomeReason { get; set; }

        // Previous Address
        [StringLength(150)]
        //// [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? PrevAddress1 { get; set; }
        [StringLength(150)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? PrevAddress2 { get; set; }

        // Debt Review
        [StringLength(5)] public string? DebtReviewYes { get; set; } // New field
        // [Required(ErrorMessage = "Please make a selection.")]
        [StringLength(5)] public string? DebtReviewNo { get; set; } = "No"; // Kept, but now DebtReviewNo

        // Employment (Primary)
        // [Required]
        public string? EmployerName { get; set; }
        public string? Site_Company { get; set; }
        [StringLength(45)] public string? Phone_work_area_code { get; set; } // New field
        [StringLength(45)] public string? Phone_work_number { get; set; }    // New field
        [StringLength(150)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerAddress1 { get; set; }
        [StringLength(150)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerAddress2 { get; set; }
        [StringLength(150)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerAddress3 { get; set; }
        [StringLength(150)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerPostCode { get; set; }
        [StringLength(50)]
        //  // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerClockNo { get; set; }
        [StringLength(50)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerOcupation { get; set; }
        // [Required]
        public decimal? EmployerNetSalery { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? EmployerHowLongYears { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? EmployerHowLongMonths { get; set; }
        [StringLength(50)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerDepartment { get; set; }
        [StringLength(15)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        //[Required]
        public string? EmployerPayDate { get; set; }
        [StringLength(80)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerNameOfSupervisor { get; set; }

        [StringLength(150)]
        // [EmailAddress]
        public string? EmployerHREmail { get; set; }

        // Spouse Employment (Secondary)
        [StringLength(80)]
        //// [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerName1 { get; set; }
        [StringLength(150)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerAddress11 { get; set; }
        [StringLength(150)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerAddress21 { get; set; }
        [StringLength(50)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerClockNo1 { get; set; }
        [StringLength(50)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerOcupation1 { get; set; }
        public decimal? SEmployerNetSalery1 { get; set; }
        [StringLength(50)]
        // // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerHowLong1 { get; set; }
        [StringLength(50)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerDepartment1 { get; set; }
        [StringLength(15)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerPayDate1 { get; set; }
        [StringLength(80)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerNameOfSupervisor1 { get; set; }
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerHREmail1 { get; set; }

        // Additional Income
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? AdditionalIncome { get; set; }

        // Relatives
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveName1 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveRelationship1 { get; set; }
        // [Required]
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress11 { get; set; }
        // [Required]
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress12 { get; set; }
        // [Required]
        [StringLength(80)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveEmployer1 { get; set; }
        //[Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveHome1 { get; set; }
        // [Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveWork1 { get; set; }

        //[Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveName2 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveRelationship2 { get; set; }
        // [Required]
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress21 { get; set; }
        //[Required]
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress22 { get; set; }
        // [Required]
        [StringLength(80)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveEmployer2 { get; set; }
        // [Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveHome2 { get; set; }
        //[Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveWork2 { get; set; }

        [StringLength(10)]
        public string? PrefAccountID { get; set; }
        // Loan Details
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description1 { get; set; }
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description2 { get; set; }
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description3 { get; set; }
        public decimal? Total1 { get; set; }
        public decimal? Total2 { get; set; }
        public decimal? Total3 { get; set; }

        // Bank Details
        // [Required]
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? BankName { get; set; }
        // [Required]
        [StringLength(20)]
        [RegularExpression(@"^[0-9]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Branch { get; set; }
        // [Required]
        public decimal? AccountNo { get; set; }
        // [Required]
        [StringLength(50)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? AccountType { get; set; }
        // [Required]
        [StringLength(50)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? MethodeOfPayment { get; set; }
        //[Required]
        [StringLength(50)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? DebitOrderDate { get; set; }

        // Signature and Agreement Fields (New from ApplicationData)
        public string? CustomerSig { get; set; }
        public string? SpouseSig { get; set; }
        public string? ConsSig { get; set; }
        public bool? DebitOrderAgree { get; set; }

        public bool? TandCAgree { get; set; }
        public bool? PreAgreement { get; set; }
        public bool? MarketingYes { get; set; }
        [StringLength(50)] public string? CustomerSigDate { get; set; }
        [StringLength(50)] public string? SpouseSigDate { get; set; }
        [StringLength(50)] public string? ConsSigDate { get; set; }
        public DateTime? SignedEmailSend { get; set; }
        [StringLength(50)] public string? SalesPerson { get; set; }
        public bool? Peppip { get; set; }
        public bool? PopiYes { get; set; }

        // Read-only/System Fields - Not typically for update but included for completeness in a full DTO
        public decimal? EntryID { get; set; }
        [StringLength(50)] public string? Status { get; set; }
        [StringLength(1)] public string? Appr_Decl { get; set; }
        [StringLength(50)] public string? Reason { get; set; }
        [StringLength(45)] public string? Dealer_ConsultantCode { get; set; }
        public decimal? PreApproveSurplus { get; set; }
        public decimal? IntrestRate { get; set; }
        public decimal? AgreedInstallment { get; set; }
        public decimal? AgreedTerm { get; set; }
        public decimal? AgreedLoanAmount { get; set; }
        public bool? AffordabilityApproved { get; set; }
        public decimal? AffordabilityAmount { get; set; }
        public decimal? FinalInstallment { get; set; }
        public decimal? FinalTerm { get; set; }
        public decimal? FinalLoanAmount { get; set; }
        public bool? EmploymentConfirmed { get; set; }
        public bool? ClientConfirmed { get; set; }
        public string? EmplymentconfirmedDateTime { get; set; }
        public string? ClientconfirmedDateTime { get; set; }
        public string? EmplymentConfirmationUserID { get; set; }
        public string? ClientConfirmedUserID { get; set; }
        public int? DoM { get; set; }
        public DateTime? FDD { get; set; }
        public string? MandateFequincy { get; set; }
        public decimal? MAXLoanAmount { get; set; }
        public DateTime? DateApplyed { get; set; }
        public string? AmplifinEmplyer { get; set; }
        public string? EmploymentNotes { get; set; }

        public DateTime? DateEngaged { get; set; }
        public DateTime? ContractStartDate { get; set; }
        public DateTime? ContractEndDate { get; set; }
        public bool IsShortTimePending { get; set; }
        public bool IsRetrenchmentPending { get; set; }
        public bool IsDismissalPending { get; set; }
        public bool IsQuestionsAsked { get; set; }
        public Guid? ReferrerGuid { get; set; }

        public string? PayFrequency { get; set; } // Monthly, Weekly, Fortnightly
        public string? PayDayOfWeek { get; set; } // Monday, Tuesday, etc.
        public string? AuthForm { get; set; }
        public string? CreatedByUserID { get; set; }
        public string? VettedByUserId { get; set; }
        public string? VettingDateTime { get; set; }
        public string? DateCreated { get; set; }
        public string? CreatedUserID { get; set; }
        public string? LastUserID { get; set; }
        public DateTime? Extract_Date { get; set; }




    }
    public class AdditionalInfoFormDtoPreAgree
    {
        // Fields from the old DTO (kept for mapping)
        public int ApplicationID { get; set; }

        // --- NEW/UPDATED FIELDS FROM ApplicationData TABLE ---
        // Basic Info - New fields from ApplicationData to potentially update loanApplications_internal data
        [StringLength(255)] public string? Surname { get; set; }
        [StringLength(50)] public string? Title { get; set; }
        [StringLength(255)] public string? Firstname1 { get; set; }
        [StringLength(255)] public string? Secondname { get; set; }
        [StringLength(255)] public string? Thirdname { get; set; }
        [StringLength(45)] public string? Id_number { get; set; }
        [StringLength(45)] public string? Phone_cell { get; set; }
        [StringLength(45)] public string? Dealer_code { get; set; }
        public decimal? DealTotalValue { get; set; }

        [StringLength(255)] public string? Occupation { get; set; }
        [StringLength(45)] public string? Permanent_contract { get; set; }
        public double? Nettsalary { get; set; }
        [StringLength(45)] public string? Months_employed { get; set; }
        public DateTime? Date_of_birth { get; set; }
        [StringLength(45)] public string? Owner_tenant { get; set; }
        [StringLength(255)] public string? Address1 { get; set; }
        [StringLength(255)] public string? Address2 { get; set; }
        [StringLength(100)] public string? Suburb { get; set; }
        [StringLength(255)] public string? City { get; set; }
        [StringLength(255)] public string? Province { get; set; }
        [StringLength(45)] public string? Postcode { get; set; }
        [StringLength(45)] public string? Country { get; set; }
        public double? Loan_amount { get; set; }
        [StringLength(45)] public string? WhatsAppNo { get; set; }
        [StringLength(255)] public string? CustomerEmail { get; set; }
        [StringLength(45)] public string? Sex { get; set; }
        [StringLength(45)] public string? Marital_status { get; set; }
        public bool? Spouse_employed { get; set; }
        public bool? Marketing_question { get; set; }

        [StringLength(50)] public string? KnownAs { get; set; }
        [StringLength(150)] public string? PostalAddress { get; set; }
        public decimal? RentAmount { get; set; }
        public int? HowLong { get; set; } // Years at current address
        public int? NumberofDependents { get; set; }

        // Spouse Personal Details
        [StringLength(50)] public string? SpouseName { get; set; }
        [StringLength(15)] public string? SpouseCell { get; set; }
        [StringLength(15)] public string? SpouseWorkNo { get; set; }
        [StringLength(13)] public string? SpouseIDNo { get; set; }
        [StringLength(80)] public string? SpouseEmail { get; set; }

        // Additional Income Reason
        [StringLength(250)] public string? AdditionalIncomeReason { get; set; }

        // Previous Address
        [StringLength(150)]
        //[RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? PrevAddress1 { get; set; }
        [StringLength(150)]
        //[RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? PrevAddress2 { get; set; }

        // Debt Review
        [StringLength(5)] public string? DebtReviewYes { get; set; } // New field
        // [Required(ErrorMessage = "Please make a selection.")]
        [StringLength(5)] public string? DebtReviewNo { get; set; } = "No"; // Kept, but now DebtReviewNo

        // Employment (Primary)
        // [Required]
        [StringLength(80)]
        //[RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerName { get; set; }
        [StringLength(45)] public string? Phone_work_area_code { get; set; } // New field
        [StringLength(45)] public string? Phone_work_number { get; set; }    // New field
        [StringLength(150)]
        //[RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerAddress1 { get; set; }
        [StringLength(150)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerAddress2 { get; set; }
        [StringLength(50)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerClockNo { get; set; }
        [StringLength(50)]
        // [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerOcupation { get; set; }
        // [Required]
        public decimal? EmployerNetSalery { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? EmployerHowLongYears { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? EmployerHowLongMonths { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerDepartment { get; set; }
        [StringLength(15)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        //[Required]
        public string? EmployerPayDate { get; set; }
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? EmployerNameOfSupervisor { get; set; }

        [StringLength(150)]
        //[EmailAddress]
        public string? EmployerHREmail { get; set; }

        // Spouse Employment (Secondary)
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerName1 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerAddress11 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerAddress21 { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerClockNo1 { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerOcupation1 { get; set; }
        public decimal? SEmployerNetSalery1 { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerHowLong1 { get; set; }
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerDepartment1 { get; set; }
        [StringLength(15)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerPayDate1 { get; set; }
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerNameOfSupervisor1 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? SEmployerHREmail1 { get; set; }

        // Additional Income
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? AdditionalIncome { get; set; }

        // Relatives
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveName1 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveRelationship1 { get; set; }
        // [Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress11 { get; set; }
        // [Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress12 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveEmployer1 { get; set; }
        //[Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveHome1 { get; set; }
        // [Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveWork1 { get; set; }

        //[Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveName2 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z\s.]*$", ErrorMessage = "Only alphabetical characters, spaces, and periods are allowed.")]
        public string? RelitiveRelationship2 { get; set; }
        // [Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress21 { get; set; }
        //[Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveAddress22 { get; set; }
        // [Required]
        [StringLength(80)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? RelitiveEmployer2 { get; set; }
        // [Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveHome2 { get; set; }
        //[Required]
        [RegularExpression(@"^[0-9\s]*$", ErrorMessage = "Only numbers and spaces are allowed.")]
        public string? RelitiveWork2 { get; set; }

        // Loan Details
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description1 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description2 { get; set; }
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Description3 { get; set; }
        public decimal? Total1 { get; set; }
        public decimal? Total2 { get; set; }
        public decimal? Total3 { get; set; }

        // Bank Details
        // [Required]
        [StringLength(150)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? BankName { get; set; }
        // [Required]
        [StringLength(20)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? Branch { get; set; }
        // [Required]
        public decimal? AccountNo { get; set; }
        // [Required]
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? AccountType { get; set; }
        // [Required]
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? MethodeOfPayment { get; set; }
        //[Required]
        [StringLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9\s.]*$", ErrorMessage = "Only alphanumeric characters, spaces, and periods are allowed.")]
        public string? DebitOrderDate { get; set; }

        // Signature and Agreement Fields (New from ApplicationData)
        public string? CustomerSig { get; set; }
        public string? SpouseSig { get; set; }
        public string? ConsSig { get; set; }
        public bool? DebitOrderAgree { get; set; }
        public bool? TandCAgree { get; set; }
        public bool? PreAgreement { get; set; }
        public bool? MarketingYes { get; set; }
        [StringLength(50)] public string? CustomerSigDate { get; set; }
        [StringLength(50)] public string? SpouseSigDate { get; set; }
        [StringLength(50)] public string? ConsSigDate { get; set; }
        public DateTime? SignedEmailSend { get; set; }
        [StringLength(50)] public string? SalesPerson { get; set; }
        public bool? PopiYes { get; set; }

        // Read-only/System Fields - Not typically for update but included for completeness in a full DTO
        public decimal? EntryID { get; set; }
        [StringLength(50)] public string? Status { get; set; }
        [StringLength(1)] public string? Appr_Decl { get; set; }
        [StringLength(50)] public string? Reason { get; set; }
        [StringLength(45)] public string? Dealer_ConsultantCode { get; set; }
        public decimal? PreApproveSurplus { get; set; }
        public decimal? IntrestRate { get; set; }
        public decimal? AgreedTerm { get; set; }
        public decimal AgreedLoanAmount { get; set; }
        public bool? AffordabilityApproved { get; set; }
        public decimal? AffordabilityAmount { get; set; }
        public decimal? FinalInstallment { get; set; }
        public decimal? FinalTerm { get; set; }
        public decimal? FinalLoanAmount { get; set; }
        public bool? EmploymentConfirmed { get; set; }
        public bool? ClientConfirmed { get; set; }
        public string? DoM { get; set; }
        public DateTime? FDD { get; set; }
        public decimal? MandateFequincy { get; set; }
    }

    public class AddClientRequest
    {
        public string client_no { get; set; }
        public string id_no { get; set; }
        public string first_name { get; set; }
        public string surname { get; set; }
        public string employer_cd { get; set; }
        public string cell_tel_no { get; set; }
        public string email_address { get; set; }
    }

    public class AmplifinApplicationEditDto
    {
        public long ApplicationID { get; set; }
        // Client Details
        public string Firstname1 { get; set; }
        public string Surname { get; set; }
        public string Id_number { get; set; }
        public string Phone_cell { get; set; }
        public string CustomerEmail { get; set; }

        // Employer Details (Needed for Amplifin Client Link)
        public string EmployerName { get; set; }

        // Banking Details (Needed for Mandate)
        public string BankName { get; set; }
        public string Branch { get; set; } // Branch Code
        public decimal? AccountNo { get; set; }
        public string AccountType { get; set; } // "Cheque", "Savings", etc.
    }

}
