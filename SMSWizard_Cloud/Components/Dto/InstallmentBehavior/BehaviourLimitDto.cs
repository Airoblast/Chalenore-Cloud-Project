namespace SMSWizard_Cloud.Components.Dto.InstallmentBehavior
{
    public class BehaviourLimitDto
    {
        public int LimitID { get; set; }
        public decimal SurplusRatio_LB { get; set; }
        public decimal BehaviourLimit { get; set; }
    }

    // 2. Income Resilience
    public class IncomeResilienceDto
    {
        public int ResilienceID { get; set; }
        public decimal Income_LB { get; set; }
        public decimal ResilienceLimit { get; set; }
    }

    // 3. Score Multiplier
    public class ScoreMultiplierDto
    {
        public int MultiplierID { get; set; }
        public int Score_LB { get; set; }
        public decimal ScoreMultiplier { get; set; }
    }

    // 4. Post Loan Buffer
    public class PostLoanBufferDto
    {
        public int BufferID { get; set; }
        public decimal Income_LB { get; set; }
        public decimal Buffer_Min { get; set; }
    }

    // 5. Salary Bands
    public class SalaryMultipleBandDto
    {
        public int BandID { get; set; }
        public decimal Income_LB { get; set; }
        public decimal Income_UB { get; set; }
        public int Multiple { get; set; }
    }

    // 6. Risk Cap
    public class RiskCapDto
    {
        public int CapID { get; set; }
        public int Score_LB { get; set; }
        public decimal MaxLoan_R { get; set; }
    }
}
