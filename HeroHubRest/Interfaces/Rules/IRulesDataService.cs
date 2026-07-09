using SharedModels.DTO.Rules;
using SharedModels.Modles;

namespace HeroHubRest.Interfaces.Rules
{
    public interface IRulesDataService
    {
        Task<List<RuleDto>> GetAllRulesAsync();
        Task<RuleDto> GetRuleByIdAsync(int ruleId);
        Task<int> CreateRuleAsync(RuleDto rule);
        Task<bool> UpdateRuleAsync(RuleDto rule);
        // Task<bool> DeleteRuleAsync(int ruleId); // Optional Delete Method

        Task<RuleEngineResult> ProcessApplicationAsync(int applicationID, string CheckName);
    }
}
