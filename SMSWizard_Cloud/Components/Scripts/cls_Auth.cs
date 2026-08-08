using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Newtonsoft.Json;
using RestSharp;
using SharedModels.Model;
using SharedModels.DTO;
using SMSWizard_Cloud.Components.Authentication;
using SMSWizard_Cloud.Components.Model;

namespace SMSWizard_Cloud.Components.Scripts
{
    public class cls_Auth(ProtectedLocalStorage localStorage, AuthenticationStateProvider authStateProvider, IConfiguration Configuration)
    {
        public async Task SetAuthorizeHeader()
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

        public async Task<string> GetValidTokenAsync()
        {
            try
            {
                var sessionState = (await localStorage.GetAsync<LoginResponceModel>("sessionState")).Value;
                if (sessionState != null && !string.IsNullOrEmpty(sessionState.Token))
                {
                    if (sessionState.TokenExpired < DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
                        sessionState.TokenExpired < DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds())
                    {
                        var success = await RefreshToken(sessionState.RefreshToken, sessionState.TokenExpired < DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                        if (success)
                        {
                            var updatedSessionState = (await localStorage.GetAsync<LoginResponceModel>("sessionState")).Value;
                            return updatedSessionState?.Token ?? string.Empty;
                        }
                    }
                    return sessionState.Token;
                }
            }
            catch
            {
                // Handle case where localStorage is not available (e.g. during prerendering)
            }
            return string.Empty;
        }

        private async Task<bool> RefreshToken(string RefreshToken, bool forceLogoutOnFailure)
        {
            var serverUrl = Configuration["SiteConfiguration:WizardServerUrl"];
            var options = new RestClientOptions(serverUrl + "RefreshToken");
            var client = new RestClient(options);
            var request = new RestRequest("", Method.Post);

            request.AddHeader("accept", "application/json");
            request.AddJsonBody(new RefreshTokenRequest { RefreshToken = RefreshToken });
            try
            {
                var response = await client.PostAsync(request);
                if (response.IsSuccessful)
                {
                    var MyData = JsonConvert.DeserializeObject<LoginResponceModel>(response.Content);
                    await ((CustomAuthenticationStateProvider)authStateProvider).MarkUserAsAuthenticated(MyData);
                    return true;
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
            return false;
        }

    }
}
