using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.dto
{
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
        public string DebtReviewChoice { get; set; } = null;
        public string WhatsappChoice { get; set; } = null;
        public Guid? ReferrerGuid { get; set; } = null;
        public string Appr_Decl { get; set; } = string.Empty;
        public string ApplicationSource { get; set; } = "D";
        public bool isStaffLoan { get; set; } = false;
        public decimal? PreApproveSurplus { get; set; }
        public double? Loan_amount { get; set; }
    }

    public class SubmitApplicationRequestDto
    {
        public ClientApplicationModel ApplicationData { get; set; }
        public string UserID { get; set; }
        public string DealerCode { get; set; }
        public string WixPayload { get; set; }
    }
}
