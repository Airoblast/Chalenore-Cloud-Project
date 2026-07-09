using HeroHubRest.Interfaces;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SharedModels.DTO;
using SharedModels.Model;

namespace HeroHubRest.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class LoginController : ControllerBase
    {

        private readonly AppSettings _mySettings;
        private readonly ILoginInterface _loginService;
        public LoginController(IOptions<AppSettings> mySettings, ILoginInterface loginService)
        {
            _mySettings = mySettings.Value;
            _loginService = loginService;
        }

        [Route("/LoginJwt")]
        [HttpPost]
        public async Task<ActionResult<LoginResponceModel>> GetLoginJwt(AccountsLogin _account)
        {
            var token = await _loginService.GetLoginJwtAsync(_account);
            if (token == null)
            {
                // On failure, return a clear 401 Unauthorized result.
                // This prevents the client from misinterpreting the response as a success.
                return Unauthorized("Invalid email or password.");
            }
            else
            {
                _loginService.SetTokeninsideCookie(token, HttpContext);
                return Ok(token);
            }
        }

        [Route("/RefreshToken")]
        [HttpPost]
        public async Task<ActionResult<LoginResponceModel>> RefreshToken(RefreshTokenRequest refreshTokenRequest)
        {
            if (refreshTokenRequest is null || string.IsNullOrEmpty(refreshTokenRequest.RefreshToken))
            {
                return BadRequest("Refresh token is required.");
            }

            var token = await _loginService.RefreshJtwAsync(refreshTokenRequest.RefreshToken);

            if (token == null)
            {
                return Unauthorized("Invalid refresh token.");
            }
            return Ok(token);
        }
    }
}
