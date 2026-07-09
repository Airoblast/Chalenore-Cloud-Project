using HeroHubBlazor.Components.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Newtonsoft.Json;
using RestSharp;
using SharedModels.Classes;
using SharedModels.DTO;
using SharedModels.Model;
using System.IdentityModel.Tokens.Jwt;

namespace HeroHubBlazor.Components.Scripts
{
    public class cls_Auth(ProtectedLocalStorage localStorage, AuthenticationStateProvider authStateProvider, IConfiguration Configuration, RestClient _restClient)
    {
        public async Task SetAuthorizeHeader()
        {
            try
            {
                var sessionState = (await localStorage.GetAsync<LoginResponceModel>("sessionState")).Value;
                if (sessionState != null && !string.IsNullOrEmpty(sessionState.Token))
                {
                    if (sessionState.TokenExpired < DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
                        sessionState.TokenExpired < DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds())
                    {
                        await RefreshToken(sessionState.RefreshToken, sessionState.TokenExpired < DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    }
                }
            }
            catch
            {

            }


        }

        private async Task RefreshToken(string RefreshToken, bool forceLogoutOnFailure)
        {

            var options = new RestClientOptions(@Configuration["SiteConfiguration:RESTConnection"] + "RefreshToken?RefreshToken=" + RefreshToken);
            var client = new RestClient(options);
            var request = new RestRequest("", Method.Post);

            request.AddHeader("accept", "application/json");
            try
            {
                var response = await client.PostAsync(request);
                if (response.IsSuccessful)
                {
                    var MyData = JsonConvert.DeserializeObject<LoginResponceModel>(response.Content);
                    await ((CustomAuthenticationStateProvider)authStateProvider).MarkUserAsAuthenticated(MyData);
                }
                else if (forceLogoutOnFailure)
                {
                    await ((CustomAuthenticationStateProvider)authStateProvider).MarkUserAsLoggedOut();
                }
            }
            catch
            {
                if (forceLogoutOnFailure)
                {
                    await ((CustomAuthenticationStateProvider)authStateProvider).MarkUserAsLoggedOut();
                }
            }
        }

        public async Task<string?> GetTokenAsync()
        {
            ProtectedBrowserStorageResult<LoginResponceModel> sessionResult;
            try
            {
                sessionResult = await localStorage.GetAsync<LoginResponceModel>("sessionState");
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("JavaScript interop calls cannot be issued at this time"))
            {
                // This exception is thrown during the prerendering phase or before the circuit is fully connected.
                // We cannot access local storage, so we'll proceed without a token.
                return null;
            }

            // If the session doesn't exist, is null, or has no token, we cannot proceed.
            if (!sessionResult.Success || sessionResult.Value == null || string.IsNullOrEmpty(sessionResult.Value.Token))
            {
                return null;
            }

            var session = sessionResult.Value;
            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(session.Token);
            var expiryTime = jwtToken.ValidTo;

            // Proactively refresh if the token is expiring in the next 2 minutes
            if (expiryTime < DateTime.UtcNow.AddMinutes(5))
            {
                RefreshTokenRequest _refresh = new RefreshTokenRequest();
                _refresh.RefreshToken = session.RefreshToken;
                return await RefreshTokenAsync(_refresh);
            }

            return session.Token;
        }

        private async Task<string> RefreshTokenAsync(RefreshTokenRequest _refresh)
        {
            // NOTE: This class (AccountsLogin) and its methods (CalculateMD5Hash) are missing in the provided context,
            // but the API call structure is maintained for your backend.
            //clsDatabase _db = new clsDatabase();
           

            var request = new RestRequest("RefreshToken", Method.Post);
            request.AddHeader("accept", "application/json");
            request.AddJsonBody(_refresh);
            try
            {
                var response = await _restClient.ExecuteAsync(request);
                if (response.IsSuccessful)
                {
                    var MyData = JsonConvert.DeserializeObject<LoginResponceModel>(response.Content);
                    await localStorage.SetAsync("sessionState", MyData);
                    return MyData.Token;
                }
                else
                {
                    // Set the error message for display
                    //var content = response.Content;
                    //errorMessage = "Login failed. Invalid username or password.";
                    //Console.WriteLine($"API Error: {response.StatusCode} - {response.ErrorMessage}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                //errorMessage = "A network error occurred. Please try again.";
                //Console.WriteLine($"Network error: {ex.Message}");
                return null;
            }
        }

    }
}
