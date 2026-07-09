namespace SMSWizard_Cloud.Components.Dto
{
    public class BankTransactionDto
    {
        public int ApplicationID { get; set; }
        public DateTime TransactionDate { get; set; }
        public string? Description { get; set; }
        public decimal AmountIn { get; set; }
        public decimal AmountOut { get; set; }
        public decimal Fee { get; set; }
        public decimal RunningTotal { get; set; }
    }

    public class CreditReportAccountDto
    {
        public string SUBSCRIBER_NAME { get; set; }
        public string ACCOUNT_TYPE_DESC { get; set; }
        public string STATUS_CODE_DESC { get; set; }
        public decimal INSTALMENT_AMOUNT { get; set; }
        public decimal CURRENT_BAL { get; set; }
        public decimal OPEN_BAL { get; set; }
        public DateTime? LAST_PAYMENT_DATE { get; set; }
        public string PAYMENT_HISTORY_STATUS { get; set; }
    }
}
