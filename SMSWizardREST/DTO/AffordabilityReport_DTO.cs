namespace SMSWizardREST.DTO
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
        public decimal? VettedAmount { get; set; }
        public decimal? VettedInstallment { get; set; }
        public int? VettedTerm { get; set; }

        // Other
        public decimal LivingExpenses { get; set; }
        public decimal FinalSurplus { get; set; }
        public decimal FinalMaxInstallment { get; set; }

        // Audit
        public string VettedByUserId { get; set; }
        public string? VettingNotes { get; set; }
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
        public bool IsDebit { get; set; }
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
}
