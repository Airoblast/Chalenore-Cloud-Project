using HeroHubRest.Interfaces.Application;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO.Application;

namespace HeroHubRest.Controllers.Applications
{
    [Route("[controller]")]
    [ApiController]
    public class ApplicationAccessTokensController : ControllerBase
    {
        private readonly ITokenService _service;

        public ApplicationAccessTokensController(ITokenService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _service.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateTokenRequest request)
        {
            var result = await _service.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, UpdateTokenRequest request)
        {
            var success = await _service.UpdateAsync(id, request);
            if (!success) return NotFound();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _service.DeleteAsync(id);
            if (!success) return NotFound();
            return NoContent();
        }

        [HttpGet("{token:guid}")]
        public async Task<IActionResult> GetByToken(Guid token)
        {
            var result = await _service.GetByTokenAsync(token);

            if (result == null)
            {
                return NotFound(new { Message = "Token not found or invalid." });
            }

            // Optional: Return 410 Gone if expired, or let the client handle the date check
            if (result.ExpiryDate < DateTime.UtcNow)
            {
                return StatusCode(410, new { Message = "Token has expired." });
            }

            return Ok(result);
        }

    }
}
