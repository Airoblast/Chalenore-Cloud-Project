using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using HeroHubRest.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HeroHubRest.Controllers
{
    [ApiController]
    [Route("api/webhooks")]
    public class WixFormWebhookController : ControllerBase
    {
        private readonly IWixFormWebhookService _webhookService;

        public WixFormWebhookController(IWixFormWebhookService webhookService)
        {
            _webhookService = webhookService;
        }

        /// <summary>
        /// Receives Wix Form webhook events and logs them to the database.
        /// </summary>
        /// <param name="payload">The raw JSON payload from Wix Form submission.</param>
        /// <returns>HTTP response indicating success or failure status.</returns>
        [HttpPost]
        [Route("wix-form")]
        public async Task<IActionResult> ReceiveWixFormWebhook([FromBody] JsonNode payload)
        {
            if (payload == null)
            {
                return BadRequest(new { Success = false, Message = "Payload cannot be null." });
            }

            var response = await _webhookService.SaveWixFormSubmissionAsync(payload, "Application");

            if (response.Success)
            {
                return Ok(response);
            }

            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }

        /// <summary>
        /// Receives Wix Form webhook events and logs them to the database.
        /// </summary>
        /// <param name="payload">The raw JSON payload from Wix Form submission.</param>
        /// <returns>HTTP response indicating success or failure status.</returns>
        [HttpPost]
        [Route("wix-form/dealer")]
        public async Task<IActionResult> ReceiveWixDealerFormWebhook([FromBody] JsonNode payload)
        {
            if (payload == null)
            {
                return BadRequest(new { Success = false, Message = "Payload cannot be null." });
            }

            var response = await _webhookService.SaveWixFormSubmissionAsync(payload, "Dealer");

            if (response.Success)
            {
                return Ok(response);
            }

            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }

        [HttpPost]
        [Route("alsHerdware")]
        public async Task<IActionResult> ReceiveAlsFormWebhook([FromBody] JsonNode payload, string Token)
        {
            if(Token != "0w56bCf8bQgwZCMPZhQmSg69zMux14DCo4xrqbpyDo6UlFMMvEZdkBY1u6JbFzWd")
            {
                return Unauthorized(new { Success = false, Message = "Invalid token." });
            }
            if (payload == null)
            {
                return BadRequest(new { Success = false, Message = "Payload cannot be null." });
            }

            var response = await _webhookService.SaveWixFormSubmissionAsync(payload, "AlsHardware");

            if (response.Success)
            {
                return Ok(response);
            }

            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }

        [HttpPost]
        [Route("/ProcessUnprocessedWixSubmissions")]
        public async Task<IActionResult> ProcessUnprocessed()
        {
            await _webhookService.ProcessUnprocessedWixSubmissionsAsync();
            return Ok(new { Success = true, Message = "Reprocessing completed." });
        }
    }
}
