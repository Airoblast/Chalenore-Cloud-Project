using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.DTO.Refferals;
using static SMSWizardREST.Model.Messages;

namespace SMSWizardREST.Interfaces.Refferals
{
    public interface IReferralInterface
    {
        Task<IEnumerable<ReferrerDto>> GetAllReferrersAsync();
        Task<ReferrerDto> GetReferrerByIdAsync(int referrerId);
        Task<ReferrerDto> GetReferrerByGuidAsync(Guid referrerGuid);
        Task<ServiceResponse<int>> RegisterReferrerAsync(ReferrerDto referrer);
        Task<ServiceResponse<bool>> UpdateReferrerAsync(ReferrerDto referrer);
        Task<IEnumerable<ForemanCommissionDto>> GetCommissionOverviewAsync();

        Task<ServiceResponse<bool>> SendWhatsappTemplateAsync(MetaTemplateImage messageDetails);
    }
}
