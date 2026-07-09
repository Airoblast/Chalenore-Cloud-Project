using System.Threading.Tasks;
using HeroHubRest.Interfaces;
using SharedModels.DTO;
using HeroHubRest.Models.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HeroHubRest.Controllers.Notifications
{
    [Route("api/[controller]")]
    [ApiController]
    public class OutboundMessagingController : ControllerBase
    {
        private readonly IOutboundMessagingService _messagingService;

        public OutboundMessagingController(IOutboundMessagingService messagingService)
        {
            _messagingService = messagingService;
        }

        [HttpPost("Send")]
        public async Task<ActionResult<SharedModels.DTO.ServiceResponse<string>>> SendNotification([FromBody] SendNotificationRequest request)
        {
            var response = await _messagingService.SendNotificationAsync(request);
            if (!response.Success)
            {
                return BadRequest(response);
            }
            return Ok(response);
        }
    }
}
