namespace SMSWizardREST.DTO
{
    public class AffordabilityDashboardDto_Old
    {

        // Credit Bureau Metrics (First SQL Query)
        public int TotalNumberOfOpenAccounts { get; set; }
        public decimal TotalInstallmentsAmount { get; set; }
        public int TotalAccountsInArrears { get; set; }
        public int AccountsWithAnyMissedPayments { get; set; }
        public int MaxMissedPaymentsInPortfolio { get; set; }

        // Salary/Income Metrics (Second & Third SQL Queries)
        public int NumberOfSalaryPayments { get; set; }
        public decimal TotalSalaryPaymentsAmount { get; set; }
        public decimal AverageSalaryPaymentAmount { get; set; }
        public int NumberOfOtherIncome { get; set; }
        public decimal TotalOtherIncomeAmount { get; set; }
        public decimal AverageOtherIncomeAmount { get; set; }

        // Expense/Debit Order Metrics (Fourth SQL Query)
        public int NumberOfDebitOrder { get; set; }
        public decimal TotalDebitOrderAmount { get; set; }
        public decimal AverageDebitOrderAmountPerMonth { get; set; }

        // Report Summary Metrics (Fifth SQL Query - Assuming singular result)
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
}
