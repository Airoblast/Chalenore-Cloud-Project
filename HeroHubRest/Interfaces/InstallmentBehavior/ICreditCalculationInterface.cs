using SharedModels.DTO;
using SharedModels.DTO.InstallmentBehavior;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Interfaces.InstallmentBehavior
{
    public interface ICreditCalculationInterface
    {
        Task<ServiceResponse<CreditCheckResponse>> CalculateCreditLimitAsync(CreditCheckRequest request);
        Task<ServiceResponse<List<CreditCalculationLogDto>>> GetCreditCalculationLogsAsync();
        Task<ServiceResponse<bool>> UpdateVettingOfferAsync(UpdateVettingOfferRequest request);
    }
}
