using HeroHubRest.Interfaces.RepTargets;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;

namespace HeroHubRest.Controllers.RepTargets
{
    [Route("[controller]")]
    [ApiController]
    public class RepTargetsController : ControllerBase
    {
        private readonly IRepTargetsInterface _repTargetsService;

        public RepTargetsController(IRepTargetsInterface repTargetsService)
        {
            _repTargetsService = repTargetsService;
        }

        [HttpGet("{repCode}")]
        public async Task<ActionResult<List<RepTargetDto>>> GetTargets(string repCode)
        {
            var targets = await _repTargetsService.GetRepTargetsAsync(repCode);
            return Ok(targets);
        }

        [HttpGet("target/{targetId}")]
        public async Task<ActionResult<RepTargetDto>> GetTargetById(int targetId)
        {
            var target = await _repTargetsService.GetRepTargetByIdAsync(targetId);
            if (target == null) return NotFound();
            return Ok(target);
        }

        [HttpPost]
        public async Task<ActionResult<bool>> AddTarget(RepTargetDto target)
        {
            var success = await _repTargetsService.AddRepTargetAsync(target);
            if (!success) return BadRequest("Target already exists for this year or other error occurred.");
            return Ok(true);
        }

        [HttpPut]
        public async Task<ActionResult<bool>> UpdateTarget(RepTargetDto target)
        {
            var success = await _repTargetsService.UpdateRepTargetAsync(target);
            return Ok(success);
        }

        [HttpDelete("{targetId}")]
        public async Task<ActionResult<bool>> DeleteTarget(int targetId)
        {
            var success = await _repTargetsService.DeleteRepTargetAsync(targetId);
            return Ok(success);
        }
    }
}
