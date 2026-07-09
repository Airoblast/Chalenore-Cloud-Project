using HeroHubRest.Interfaces;
using HeroHubRest.Interfaces.Dealer;
using HeroHubRest.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;
using SharedModels.Model;

namespace HeroHubRest.Controllers.Dealer
{
    [Route("[controller]")]
    [ApiController]
    public class DealersController : ControllerBase
    {
        private readonly AppSettings _mySettings;
        private readonly IDealerService _applicationsService;
        public DealersController(IOptions<AppSettings> mySettings, IDealerService applicationsService)
        {
            _mySettings = mySettings.Value;
            _applicationsService = applicationsService;
        }

        [Route("/GetDealer")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<DealerDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<DealerDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetDealer([FromQuery] string dealerCode)
        {
            if (string.IsNullOrWhiteSpace(dealerCode))
            {
                return BadRequest(new ServiceResponse<DealerDto> { Success = false, Message = "Dealer Code is required." });
            }

            var response = await _applicationsService.GetDealerByCodeAsync(dealerCode);

            if (!response.Success)
            {
                return NotFound(response);
            }

            return Ok(response);
        }

        [Route("/CreateDealer")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreateDealer([FromBody] DealerDto dealer)
        {
            if (dealer == null || string.IsNullOrWhiteSpace(dealer.DealerCode))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Dealer Data. Dealer Code is required." });
            }

            var response = await _applicationsService.CreateDealerAsync(dealer);
            return Ok(response);
        }

        [Route("/UpdateDealer")]
        [HttpPut]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateDealer([FromBody] DealerDto dealer)
        {
            if (dealer == null || string.IsNullOrWhiteSpace(dealer.DealerCode))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Dealer Data. Dealer Code is required." });
            }

            var response = await _applicationsService.UpdateDealerAsync(dealer);
            return Ok(response);
        }
    }
}
