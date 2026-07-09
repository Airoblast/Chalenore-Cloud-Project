using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Newtonsoft.Json;
using RestSharp;
using SharedModels.Model;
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

    }
}
