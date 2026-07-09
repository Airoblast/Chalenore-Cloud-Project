using HeroHubRest.DTO;
using HeroHubRest.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System.Text.Json;

namespace HeroHubRest.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TutorialsController : ControllerBase
    {
        private readonly ITutorialService _tutorialService;

        public TutorialsController(ITutorialService tutorialService)
        {
            _tutorialService = tutorialService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var tutorials = await _tutorialService.GetAllTutorialsAsync();
            return Ok(tutorials);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var tutorial = await _tutorialService.GetTutorialByIdAsync(id);
            if (tutorial == null) return NotFound();
            return Ok(tutorial);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTutorialDto createDto)
        {
            var result = await _tutorialService.CreateTutorialAsync(createDto);
            return CreatedAtAction(nameof(GetById), new { id = result.TutorialId }, result);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _tutorialService.DeleteTutorialAsync(id);
            if (!deleted) return NotFound();
            return NoContent();
        }

        [HttpGet("sections")]
        public async Task<IActionResult> GetAllSections()
        {
            var sections = await _tutorialService.GetAllSectionsAsync();
            return Ok(sections);
        }

        [HttpPost("sections")]
        [Consumes("multipart/form-data")]
        [DisableRequestSizeLimit]
        public async Task<IActionResult> AddSection([FromForm] string modelJson, IFormFile? thumbnailFile, IFormFile? videoFile)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var sectionDto = JsonSerializer.Deserialize<CreateTutorialSectionDto>(modelJson, options);
            if (sectionDto == null) return BadRequest("Invalid section payload.");

            System.IO.Stream? thumbnailStream = null;
            string? thumbnailName = null;
            System.IO.Stream? videoStream = null;
            string? videoName = null;

            if (thumbnailFile != null)
            {
                thumbnailStream = thumbnailFile.OpenReadStream();
                thumbnailName = thumbnailFile.FileName;
            }

            if (videoFile != null)
            {
                videoStream = videoFile.OpenReadStream();
                videoName = videoFile.FileName;
            }

            var result = await _tutorialService.AddSectionAsync(sectionDto, thumbnailStream, thumbnailName, videoStream, videoName);
            return CreatedAtAction(null, result);
        }

        [HttpDelete("sections/{sectionId:int}")]
        public async Task<IActionResult> DeleteSection(int sectionId)
        {
            var deleted = await _tutorialService.DeleteSectionAsync(sectionId);
            if (!deleted) return NotFound();
            return NoContent();
        }

        [HttpPost("sections/{sectionId:int}/progress")]
        public async Task<IActionResult> UpdateProgress(int sectionId, [FromQuery] string userId, [FromQuery] int positionSeconds, [FromQuery] bool isCompleted)
        {
            var success = await _tutorialService.UpdateProgressAsync(userId, sectionId, positionSeconds, isCompleted);
            if (!success) return BadRequest("Failed to update progress.");
            return Ok();
        }

        [HttpGet("sections/{sectionId:int}/progress")]
        public async Task<IActionResult> GetProgress(int sectionId, [FromQuery] string userId)
        {
            var progress = await _tutorialService.GetProgressAsync(userId, sectionId);
            return Ok(progress);
        }
    }
}
