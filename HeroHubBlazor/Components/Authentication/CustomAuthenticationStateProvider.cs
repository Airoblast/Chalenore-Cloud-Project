using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using SharedModels.Model;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HeroHubBlazor.Services;

namespace HeroHubBlazor.Components.Authentication
{
    public class CustomAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly ProtectedLocalStorage _localStorage;
        private readonly TokenManager _tokenManager;
        private readonly NavigationManager _navigationManager;
        private ClaimsPrincipal _anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        private LoginResponceModel? _session;

        public CustomAuthenticationStateProvider(ProtectedLocalStorage localStorage, TokenManager tokenManager, NavigationManager navigationManager)
        {
            _localStorage = localStorage;
            _tokenManager = tokenManager;
            _navigationManager = navigationManager;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                // Try to load the session from local storage only if it's not already in memory.
                if (_session == null)
                {
                    var sessionResult = await _localStorage.GetAsync<LoginResponceModel>("sessionState");
                    _session = sessionResult.Success ? sessionResult.Value : null;
                }

                if (_session == null || string.IsNullOrEmpty(_session.Token))
                {
                    return new AuthenticationState(_anonymous);
                }
                try
                {
                    var validSession = await CheckAccessTokenAsync();
                    if (validSession == null || string.IsNullOrEmpty(validSession.Token))
                    {
                        return new AuthenticationState(_anonymous);
                    }
                }
                catch
                {
                    return new AuthenticationState(_anonymous);
                }

                var claimsPrincipal = GetClaimsPrincipalFromToken(_session.Token);
                return new AuthenticationState(claimsPrincipal);
            }
            catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException ||
                                ex is InvalidOperationException)
            {
                // 1. InvalidOperationException handles Pre-rendering
                // 2. CryptographicException handles the "Key not found in keyring" error

                try
                {
                    // Attempt to clear the corrupted data so it doesn't loop the error
                    await _localStorage.DeleteAsync("sessionState");
                }
                catch { /* Ignore errors during deletion */ }

                return new AuthenticationState(_anonymous);
            }
        }

        public async Task<LoginResponceModel?> CheckAccessTokenAsync()
        {
            if (_session == null) return null;

            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(_session.Token);

            // If token is expiring in the next 2 minutes, refresh it.
            if (jwtToken.ValidTo < DateTime.UtcNow.AddMinutes(20))
            {
                var newSession = await _tokenManager.RefreshTokenAsync(_session.RefreshToken);
                if (newSession == null)
                {
                    // Refresh failed, log the user out.
                    await MarkUserAsLoggedOut();
                    return null;
                }
                _session = newSession;
                // Refresh succeeded, update the session.
                await MarkUserAsAuthenticated(newSession);
                //return newSession.Token;
            }

            return _session;
        }

        public async Task<string?> GetAccessTokenAsync()
        {
            if (_session == null) return null;

            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(_session.Token);

            // If token is expiring in the next 2 minutes, refresh it.
            if (jwtToken.ValidTo < DateTime.UtcNow.AddMinutes(2))
            {
                var newSession = await _tokenManager.RefreshTokenAsync(_session.RefreshToken);
                if (newSession == null)
                {
                    // Refresh failed, log the user out.
                    await MarkUserAsLoggedOut();
                    return null;
                }
                // Refresh succeeded, update the session.
                await MarkUserAsAuthenticated(newSession);
                return newSession.Token;
            }

            return _session.Token;
        }

        public async Task MarkUserAsAuthenticated(LoginResponceModel session)
        {
            _session = session;
            await _localStorage.SetAsync("sessionState", session);
            var claimsPrincipal = GetClaimsPrincipalFromToken(session.Token);
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(claimsPrincipal)));
        }

        public async Task MarkUserAsLoggedOut()
        {
            _session = null;
            await _localStorage.DeleteAsync("sessionState");
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_anonymous)));
            _navigationManager.NavigateTo("/Account/Login", true);
        }

        private ClaimsPrincipal GetClaimsPrincipalFromToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var identity = new ClaimsIdentity();
            if (tokenHandler.CanReadToken(token))
            {
                var jwtSecurityToken = tokenHandler.ReadJwtToken(token);
                identity = new ClaimsIdentity(jwtSecurityToken.Claims, "jwt");
            }
            return new ClaimsPrincipal(identity);
        }
    }
}