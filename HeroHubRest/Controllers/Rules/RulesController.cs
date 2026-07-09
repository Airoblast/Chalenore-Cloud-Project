using HeroHubRest.Interfaces.Rules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO.Rules;

namespace HeroHubRest.Controllers.Rules
{
    [Route("[controller]")]
    [ApiController]
    public class RulesController : ControllerBase
    {
        private readonly IRulesDataService _rulesDataService;

        // Dependency Injection: The concrete data service (e.g., SqlRulesDataService) 
        // is injected via the interface (IRulesDataService).
        public RulesController(IRulesDataService rulesDataService)
        {
            _rulesDataService = rulesDataService;
        }

        // GET: Rules
        [Route("/GetRules")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<RuleDto>>> GetRules()
        {
            var rules = await _rulesDataService.GetAllRulesAsync();
            if (rules == null || rules.Count == 0)
            {
                return NotFound(new { Message = "No rules found." });
            }
            return Ok(rules);
        }

        // GET: Rules/5

        [Route("/GetRule/{id}")]
        [HttpGet]
        public async Task<ActionResult<RuleDto>> GetRule(int id)
        {
            var rule = await _rulesDataService.GetRuleByIdAsync(id);
            if (rule == null)
            {
                return NotFound(new { Message = $"Rule with ID {id} not found." });
            }
            return Ok(rule);
        }

        [Route("/CreateRule")]
        [HttpPost]
        public async Task<ActionResult<RuleDto>> CreateRule([FromBody] RuleDto newRule)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            int newId = await _rulesDataService.CreateRuleAsync(newRule);
            newRule.RuleID = newId;

            // Returns HTTP 201 with the location of the new resource
            return CreatedAtAction(nameof(GetRule), new { id = newId }, newRule);
        }

        // PUT: Rules/5
        [Route("/UpdateRule/{id}")]
        [HttpPut]
        public async Task<IActionResult> UpdateRule(int id, [FromBody] RuleDto updatedRule)
        {
            if (id != updatedRule.RuleID)
            {
                return BadRequest(new { Message = "Rule ID mismatch." });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            bool success = await _rulesDataService.UpdateRuleAsync(updatedRule);
            if (!success)
            {
                // If update fails (e.g., rule not found)
                return NotFound(new { Message = $"Rule with ID {id} not found or update failed." });
            }

            // HTTP 204 No Content for successful update
            return NoContent();
        }

        [Route("/ProcessApplication")]
        [HttpPost]
        public async Task<ActionResult> ProcessApplication(int applicationID, string CheckName)
        {
            if (applicationID <= 0)
            {
                return BadRequest(new { Message = "A valid Application ID is required for processing." });
            }

            // Call the service layer, which now handles data retrieval internally
            RuleEngineResult result = await _rulesDataService.ProcessApplicationAsync(applicationID, CheckName);

            if (result.Outcome == "Decline")
            {
                // Status has already been updated to 'D' in the service layer
                return StatusCode(403, result);
            }

            // Return HTTP 200 OK with the result (Continue or Refer)
            return Ok(result);
        }
    }
}
