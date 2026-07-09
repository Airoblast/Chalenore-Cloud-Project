using HeroHubRest.Interfaces.Application;
using SharedModels.DTO.Application;
using SharedModels.Modles;

namespace HeroHubRest.Services.Application
{
    public class TokenService : ITokenService
    {
        private readonly ITokenRepository _repository;

        public TokenService(ITokenRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ApplicationAccessToken>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<ApplicationAccessToken?> GetByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<ApplicationAccessToken> CreateAsync(CreateTokenRequest request)
        {
            // Map DTO to Model
            var newToken = new ApplicationAccessToken
            {
                ApplicationId = request.ApplicationId,
                ExpiryDate = request.ExpiryDate
            };

            return await _repository.CreateAsync(newToken);
        }

        public async Task<bool> UpdateAsync(int id, UpdateTokenRequest request)
        {
            // 1. Check if exists
            var existingToken = await _repository.GetByIdAsync(id);
            if (existingToken == null) return false;

            // 2. Map updates
            existingToken.IsCompleted = request.IsCompleted;

            if (request.ExpiryDate.HasValue)
            {
                existingToken.ExpiryDate = request.ExpiryDate.Value;
            }

            // 3. Persist
            var rowsAffected = await _repository.UpdateAsync(existingToken);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var rowsAffected = await _repository.DeleteAsync(id);
            return rowsAffected > 0;
        }

        public async Task<ApplicationAccessToken?> GetByTokenAsync(Guid token)
        {
            var accessToken = await _repository.GetByTokenAsync(token);

            // Optional: You could return null here if the token is expired, 
            // forcing the API to return 404 for expired tokens.
             if (accessToken != null && accessToken.ExpiryDate < DateTime.UtcNow) return null;

            return accessToken;
        }

    }
}
