using SharedModels.DTO;
using SharedModels.DTO.Refferals;

namespace HeroHubRest.Interfaces.Refferals
{
    public interface IReferralInterface
    {
        Task<IEnumerable<ReferrerDto>> GetAllReferrersAsync();
        Task<ReferrerDto> GetReferrerByIdAsync(int referrerId);
        Task<ReferrerDto> GetReferrerByGuidAsync(Guid referrerGuid);
        Task<ServiceResponse<int>> RegisterReferrerAsync(ReferrerDto referrer);
        Task<ServiceResponse<bool>> UpdateReferrerAsync(ReferrerDto referrer);
        Task<IEnumerable<ForemanCommissionDto>> GetCommissionOverviewAsync();
    }
}
