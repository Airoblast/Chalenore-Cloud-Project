using HeroHubBlazor.Components.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using System.Net.Http.Headers;

namespace HeroHubBlazor.Services
{
    public class AuthHeaderHandler : DelegatingHandler
    {
        private readonly CustomAuthenticationStateProvider _authenticationStateProvider;

        public AuthHeaderHandler(AuthenticationStateProvider authenticationStateProvider)
        {
            // We need the specific implementation to access the GetAccessTokenAsync method.
            _authenticationStateProvider = (CustomAuthenticationStateProvider)authenticationStateProvider;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = await _authenticationStateProvider.GetAccessTokenAsync();
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}