using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using SharedModels.Model;
using SMSWizard_Cloud.Components.Model;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SMSWizard_Cloud.Components.Authentication
{
    public class CustomAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly ProtectedSessionStorage _sessionStorage;
        private readonly ProtectedLocalStorage _localStorage;
        private readonly NavigationManager _navigationManager;
        private ClaimsPrincipal _anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        public CustomAuthenticationStateProvider(ProtectedSessionStorage sessionStorage, ProtectedLocalStorage localStorage, NavigationManager navigationManager)
        {
            _sessionStorage = sessionStorage;
            _localStorage = localStorage;
            _navigationManager = navigationManager;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            //try
            //{
            //    var userSessionStorageResult = await _sessionStorage.GetAsync<UserSession>("UserSession");
            //    var userSession = userSessionStorageResult.Success ? userSessionStorageResult.Value : null;
            //    if (userSession == null)
            //        return await Task.FromResult(new AuthenticationState(_anonymous));
            //    var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new List<Claim>
            //{
            //    new Claim(ClaimTypes.Name, userSession.PName),
            //    new Claim(ClaimTypes.Role, userSession.Role)
            //}, "CustomAuth"));
            //    return await Task.FromResult(new AuthenticationState(claimsPrincipal));
            //}
            //catch
            //{
            //    return await Task.FromResult(new AuthenticationState(_anonymous));
            //}
            try
            {
                var sessionModel = (await _localStorage.GetAsync<LoginResponceModel>("sessionState")).Value;
                var identity = sessionModel == null ? new ClaimsIdentity() : GetClaimIdentity(sessionModel.Token);
                var user = new ClaimsPrincipal(identity);
                return new AuthenticationState(user);
            }
            catch (Exception ex) 
            {
               await MarkUserAsLoggedOut();
                return new AuthenticationState(_anonymous);
            }


        }

        public async Task UpdateAuthenticationState(UserSession userSession)
        {
            try
            {
                ClaimsPrincipal claimsPrincipal;
                if (userSession != null)
                {
                    await _sessionStorage.SetAsync("UserSession", userSession);
                    claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new List<Claim>
                {
                    new Claim(ClaimTypes.Name, userSession.PName),
                    new Claim(ClaimTypes.Role, userSession.Role)
                }));
                }
                else
                {
                    await _sessionStorage.DeleteAsync("UserSession");
                    claimsPrincipal = _anonymous;
                }
                NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(claimsPrincipal)));
            }
            catch
            {

            }

        }


        public async Task MarkUserAsAuthenticated(LoginResponceModel model)
        {
            await _localStorage.SetAsync("sessionState", model);
            var identity = GetClaimIdentity(model.Token);
            var user = new ClaimsPrincipal(identity);
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
        }

        private ClaimsIdentity GetClaimIdentity(string token)
        {
            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(token);
            var claims = jwtToken.Claims;
            return new ClaimsIdentity(claims, "jwt");
        }

        public async Task MarkUserAsLoggedOut()
        {
            try
            {
                await _localStorage.DeleteAsync("sessionState");
                var identity = new ClaimsIdentity();
                var user = new ClaimsPrincipal(identity);
                NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
                _navigationManager.NavigateTo("/Account/Login", true);
            }
            catch
            {

            }

        }
    }
}
