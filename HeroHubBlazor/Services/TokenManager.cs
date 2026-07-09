
using SharedModels.DTO;
using SharedModels.Model;
using System.Net.Http.Json;

namespace HeroHubBlazor.Services
{
    public class TokenManager
    {

        private readonly HttpClient _httpClient;
        private static readonly SemaphoreSlim _semaphore = new(1, 1);

       public TokenManager(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

       
        public async Task<LoginResponceModel?> RefreshTokenAsync(string? refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken)) return null;

            await _semaphore.WaitAsync();
            try
            {
                var response = await _httpClient.PostAsJsonAsync("/RefreshToken", new RefreshTokenRequest { RefreshToken = refreshToken });                
                return response.IsSuccessStatusCode 
                    ? await response.Content.ReadFromJsonAsync<LoginResponceModel>() 
                    : null;
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }
}