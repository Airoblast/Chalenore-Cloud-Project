using HeroHubRest.Interfaces.InstallmentBehavior;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SharedModels.DTO.InstallmentBehavior;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubRest.Controllers.InstallmentBehavior
{
    [Route("[controller]")]
    [ApiController]
    public class CreditCalculationController : ControllerBase
    {
        private readonly ICreditCalculationInterface _creditService;

        public CreditCalculationController(ICreditCalculationInterface creditService)
        {
            _creditService = creditService;
        }

        [Route("/CalculateCreditLimit")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<CreditCheckResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CalculateCreditLimit([FromBody] CreditCheckRequest request)
        {
            if (request == null)
                return BadRequest("Invalid request.");

            var response = await _creditService.CalculateCreditLimitAsync(request);
            return Ok(response);
        }

        [Route("Logs")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<CreditCalculationLogDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCreditCalculationLogs()
        {
            var response = await _creditService.GetCreditCalculationLogsAsync();
            return Ok(response);
        }

        [Route("VettingOffer")]
        [HttpPut]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateVettingOffer([FromBody] UpdateVettingOfferRequest request)
        {
            if (request == null)
                return BadRequest("Invalid request.");

            var response = await _creditService.UpdateVettingOfferAsync(request);
            return Ok(response);
        }
    }
}
