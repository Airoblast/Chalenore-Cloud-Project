using System.Collections.Generic;
using System.Threading.Tasks;
using HeroHubRest.Interfaces.Dealer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SharedModels.DTO.Dealers;

namespace HeroHubRest.Controllers.Dealer
{
    [ApiController]
    [Route("api/dealer-submissions")]
    public class DealerFormSubmissionsController : ControllerBase
    {
        private readonly IDealerFormSubmissionsService _submissionsService;

        public DealerFormSubmissionsController(IDealerFormSubmissionsService submissionsService)
        {
            _submissionsService = submissionsService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<DealerFormSubmissionDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSubmissions([FromQuery] string? search = null, [FromQuery] int? page = null, [FromQuery] int? perPage = null)
        {
            var response = await _submissionsService.GetSubmissionsAsync(search, page, perPage);
            return Ok(response);
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ServiceResponse<DealerFormSubmissionDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<DealerFormSubmissionDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetSubmissionById(int id)
        {
            var response = await _submissionsService.GetSubmissionByIdAsync(id);
            if (!response.Success)
            {
                return NotFound(response);
            }
            return Ok(response);
        }

        [HttpPost("comment")]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> AppendComment([FromBody] AppendCommentDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.CommentText))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Comment text is required." });
            }

            // Fallback: If User is not passed, resolve from claims context
            if (string.IsNullOrWhiteSpace(request.User))
            {
                request.User = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value 
                               ?? User.Identity?.Name 
                               ?? "System";
            }

            var response = await _submissionsService.AppendCommentAsync(request);
            return Ok(response);
        }
    }
}
