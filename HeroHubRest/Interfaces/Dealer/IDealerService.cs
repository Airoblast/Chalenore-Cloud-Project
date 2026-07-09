using SharedModels.DTO;
using SharedModels.DTO.Dealers;

namespace HeroHubRest.Interfaces.Dealer
{
    public interface IDealerService
    {
        Task<ServiceResponse<DealerDto>> GetDealerByCodeAsync(string dealerCode);

        // POST: Create a new dealer
        Task<ServiceResponse<bool>> CreateDealerAsync(DealerDto dealer);

        // PUT: Update an existing dealer
        Task<ServiceResponse<bool>> UpdateDealerAsync(DealerDto dealer);
    }
}
