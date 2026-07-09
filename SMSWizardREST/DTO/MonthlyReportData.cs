namespace SMSWizardREST.DTO
{
    public class MonthlyReportData
    {
        public string MonthEnd { get; set; } = string.Empty;
        public decimal TotalRandValuePaidOut { get; set; }
        public int NumberOfApplicationsCaptured { get; set; }
        public int StoresSubmittingApplications { get; set; }
        public int NumberOfApplicationsPaidOut { get; set; }
        public int NumberOfActiveStores { get; set; }
    }
}
