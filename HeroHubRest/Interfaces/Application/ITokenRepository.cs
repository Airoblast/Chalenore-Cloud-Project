using SharedModels.Modles;

namespace HeroHubRest.Interfaces.Application
{
    public interface ITokenRepository
    {
        Task<IEnumerable<ApplicationAccessToken>> GetAllAsync();
        Task<ApplicationAccessToken?> GetByIdAsync(int id);
        Task<ApplicationAccessToken> CreateAsync(ApplicationAccessToken token);
        Task<int> UpdateAsync(ApplicationAccessToken token);
        Task<int> DeleteAsync(int id);
        Task<ApplicationAccessToken?> GetByTokenAsync(Guid token);
    }
}
