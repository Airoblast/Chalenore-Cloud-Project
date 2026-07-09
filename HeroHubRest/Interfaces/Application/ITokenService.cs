using SharedModels.DTO.Application;
using SharedModels.Modles;

namespace HeroHubRest.Interfaces.Application
{
    public interface ITokenService
    {
        Task<IEnumerable<ApplicationAccessToken>> GetAllAsync();
        Task<ApplicationAccessToken?> GetByIdAsync(int id);
        Task<ApplicationAccessToken> CreateAsync(CreateTokenRequest request);
        Task<bool> UpdateAsync(int id, UpdateTokenRequest request);
        Task<bool> DeleteAsync(int id); 
        Task<ApplicationAccessToken?> GetByTokenAsync(Guid token);
    }
}
