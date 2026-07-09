using System;

namespace SharedModels.DTO.InstallmentBehavior
{
    public class CreditCalculationLogDto
    {
        public int LogID { get; set; }
        public string ApplicationID { get; set; }
        public DateTime CalculationDateTime { get; set; }
        
        // Request Parameters
        public decimal NetIncome { get; set; }
        public decimal LivingExpenses { get; set; }
        public decimal ExistingDebtInstalments { get; set; }
        public decimal Rent { get; set; }
        public int CreditScore { get; set; }
        public int Term { get; set; }
        public string RequestType { get; set; }
        public string EmploymentType { get; set; }
        
        // Response Outcome
        public bool IsQualified { get; set; }
        public string QualificationMessage { get; set; }
        public decimal CalculatedFreeCash { get; set; }
        public decimal SurplusRatio { get; set; }
        public decimal MaxTotalInstallment { get; set; }
        public decimal MaxLoanInstallment { get; set; }
        public decimal AnnualInterestRate { get; set; }
        public decimal MonthlyInterestRate { get; set; }
        public decimal MaxLoanAmountCap { get; set; }
        public string CapReason { get; set; }
        
        // Vetting Offer/Suggestion
        public decimal? VettingOffer { get; set; }
        public DateTime? VettingDate { get; set; }
        public string VettingUser { get; set; }
        public int? ChangeID { get; set; }
    }

    public class UpdateVettingOfferRequest
    {
        public int LogID { get; set; }
        public decimal VettingOffer { get; set; }
        public string VettingUser { get; set; }
    }
}
