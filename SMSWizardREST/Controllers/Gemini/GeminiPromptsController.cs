using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces.Gemini;

namespace SMSWizardREST.Controllers.Gemini
{
    [Route("api/[controller]")]
    [ApiController]
    public class GeminiPromptsController : ControllerBase
    {
        private readonly IGeminiPromptService _promptService;

        public GeminiPromptsController(IGeminiPromptService promptService)
        {
            _promptService = promptService;
        }

        [HttpGet("/GetAllPrompts")]
        public async Task<IActionResult> GetAllPrompts()
        {
            var prompts = await _promptService.GetAllPromptsAsync();
            return Ok(prompts);
        }

        [HttpGet("/GetPrompt{promptKey}")]
        public async Task<IActionResult> GetPrompt(string promptKey)
        {
            var prompt = await _promptService.GetPromptAsync(promptKey);
            if (prompt == null) return NotFound();
            return Ok(prompt);
        }

        [HttpPut("/UpdatePrompt{promptKey}")]
        public async Task<IActionResult> UpdatePrompt(string promptKey, [FromBody] UpdatePromptDto promptDto)
        {
            if (promptDto == null) return BadRequest("Invalid data.");

            var success = await _promptService.UpdatePromptAsync(promptKey, promptDto);
            if (!success) return NotFound("Prompt key not found.");

            return NoContent(); // Standard for a successful PUT
        }

        [HttpPost("/CreatePrompt")]
        public async Task<IActionResult> CreatePrompt([FromBody] GeminiPrompt prompt)
        {
            if (prompt == null) return BadRequest("Invalid data.");

            var existing = await _promptService.GetPromptAsync(prompt.PromptKey);
            if (existing != null) return Conflict("A prompt with this key already exists.");

            var createdPrompt = await _promptService.CreatePromptAsync(prompt);

            // Return a 201 Created response with a link to the new resource
            return CreatedAtAction(nameof(GetPrompt), new { promptKey = createdPrompt.PromptKey }, createdPrompt);
        }
    }
}
