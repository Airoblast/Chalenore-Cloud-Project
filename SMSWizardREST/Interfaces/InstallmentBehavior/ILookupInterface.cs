using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.DTO.InstallMentBihavior;

namespace SMSWizardREST.Interfaces.InstallmentBehavior
{
    public interface ILookupInterface
    {
        // Behaviour Limit
        Task<ServiceResponse<IEnumerable<BehaviourLimitDto>>> GetBehaviourLimitsAsync();
        Task<ServiceResponse<bool>> SaveBehaviourLimitAsync(BehaviourLimitDto dto);
        Task<ServiceResponse<bool>> DeleteBehaviourLimitAsync(int id);

        // Income Resilience
        Task<ServiceResponse<IEnumerable<IncomeResilienceDto>>> GetIncomeResiliencesAsync();
        Task<ServiceResponse<bool>> SaveIncomeResilienceAsync(IncomeResilienceDto dto);
        Task<ServiceResponse<bool>> DeleteIncomeResilienceAsync(int id);

        // Score Multiplier
        Task<ServiceResponse<IEnumerable<ScoreMultiplierDto>>> GetScoreMultipliersAsync();
        Task<ServiceResponse<bool>> SaveScoreMultiplierAsync(ScoreMultiplierDto dto);
        Task<ServiceResponse<bool>> DeleteScoreMultiplierAsync(int id);

        // Post Loan Buffer
        Task<ServiceResponse<IEnumerable<PostLoanBufferDto>>> GetPostLoanBuffersAsync();
        Task<ServiceResponse<bool>> SavePostLoanBufferAsync(PostLoanBufferDto dto);
        Task<ServiceResponse<bool>> DeletePostLoanBufferAsync(int id);

        // Salary Bands
        Task<ServiceResponse<IEnumerable<SalaryMultipleBandDto>>> GetSalaryBandsAsync();
        Task<ServiceResponse<bool>> SaveSalaryBandAsync(SalaryMultipleBandDto dto);
        Task<ServiceResponse<bool>> DeleteSalaryBandAsync(int id);

        // Risk Cap
        Task<ServiceResponse<IEnumerable<RiskCapDto>>> GetRiskCapsAsync();
        Task<ServiceResponse<bool>> SaveRiskCapAsync(RiskCapDto dto);
        Task<ServiceResponse<bool>> DeleteRiskCapAsync(int id);

        Task<ServiceResponse<bool>> ApplyChangeIdAsync();
    }
}
