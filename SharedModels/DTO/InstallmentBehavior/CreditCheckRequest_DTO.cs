using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.InstallmentBehavior
{
    public class CreditCheckRequest
    {
        public string ApplicationID { get; set; }
        public decimal NetIncome { get; set; }
        public decimal LivingExpenses { get; set; }
        public decimal ExistingDebtInstalments { get; set; }
        public decimal Rent { get; set; }
        public int CreditScore { get; set; }
        public int Term { get; set; } = 24; // Default to 24 months if not provided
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
