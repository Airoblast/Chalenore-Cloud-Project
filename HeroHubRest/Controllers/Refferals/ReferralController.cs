using HeroHubRest.Interfaces.Refferals;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO.Refferals;

namespace HeroHubRest.Controllers.Refferals
{
    [Route("[controller]")]
    [ApiController]
    public class ReferralController : ControllerBase
    {
        private readonly IReferralInterface _referralService;

        public ReferralController(IReferralInterface referralService)
        {
            _referralService = referralService;
        }

        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll() => Ok(await _referralService.GetAllReferrersAsync());

        [HttpGet("GetByGuid/{guid}")]
        public async Task<IActionResult> GetByGuid(Guid guid)
        {
            var result = await _referralService.GetReferrerByGuidAsync(guid);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost("Register")]
        public async Task<IActionResult> Register([FromBody] ReferrerDto referrer)
        {
            var response = await _referralService.RegisterReferrerAsync(referrer);
            return Ok(response);
        }

        [HttpPut("Update")]
        public async Task<IActionResult> Update([FromBody] ReferrerDto referrer)
        {
            var response = await _referralService.UpdateReferrerAsync(referrer);
            return Ok(response);
        }

        [HttpGet("CommissionOverview")]
        public async Task<IActionResult> GetOverview() => Ok(await _referralService.GetCommissionOverviewAsync());
    }
}
