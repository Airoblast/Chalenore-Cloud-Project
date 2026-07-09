using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces;

namespace SMSWizardREST.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class ShortUrlController : ControllerBase
    {
        private readonly IShortUrlInterface _shortUrlService;

        public ShortUrlController(IShortUrlInterface shortUrlService)
        {
            _shortUrlService = shortUrlService;
        }

        [Route("/GetShortLinks")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<ShortLinkDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetShortLinks()
        {
            var response = await _shortUrlService.GetAllShortLinksAsync();
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        [Route("/GetShortLink/{code}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<ShortLinkDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetShortLink(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("Short code is required.");

            var response = await _shortUrlService.GetShortLinkByCodeAsync(code);

            if (!response.Success)
            {
                return NotFound(response);
            }
            return Ok(response);
        }

        [Route("/CreateShortLink")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateShortLink([FromBody] ShortLinkDto shortLinkDto)
        {
            if (shortLinkDto == null)
                return BadRequest("Invalid data.");

            var response = await _shortUrlService.CreateShortLinkAsync(shortLinkDto);

            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }

        [Route("/UpdateShortLink/{code}")]
        [HttpPut]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateShortLink(string code, [FromBody] ShortLinkDto shortLinkDto)
        {
            if (string.IsNullOrWhiteSpace(code) || shortLinkDto == null)
                return BadRequest("Invalid data provided.");

            var response = await _shortUrlService.UpdateShortLinkAsync(code, shortLinkDto);

            if (!response.Success)
            {
                // If it failed because it didn't exist, we might want to return NotFound, 
                // but checking the message is a simple way for now.
                if (response.Message.Contains("not found"))
                    return NotFound(response);

                return BadRequest(response);
            }
            return Ok(response);
        }

        [Route("/DeleteShortLink/{code}")]
        [HttpDelete]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteShortLink(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("Short code is required.");

            var response = await _shortUrlService.DeleteShortLinkAsync(code);

            if (!response.Success)
            {
                return NotFound(response);
            }
            return Ok(response);
        }
    }
}
