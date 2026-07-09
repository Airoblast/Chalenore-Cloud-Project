using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.DTO.InstallMentBihavior;
using SMSWizardREST.Interfaces.InstallmentBehavior;

namespace SMSWizardREST.Controllers.InstallmentBehavior
{
    [Route("[controller]")]
    [ApiController]
    public class LookupController : ControllerBase
    {
        private readonly ILookupInterface _service;
        public LookupController(ILookupInterface service) { _service = service; }

        // Generic pattern for all 6 tables

        [HttpGet("GetBehaviourLimits")]
        public async Task<IActionResult> GetBehaviourLimits() => Ok(await _service.GetBehaviourLimitsAsync());
        [HttpPost("SaveBehaviourLimit")]
        public async Task<IActionResult> SaveBehaviourLimit([FromBody] BehaviourLimitDto dto) => Ok(await _service.SaveBehaviourLimitAsync(dto));
        [HttpDelete("DeleteBehaviourLimit/{id}")]
        public async Task<IActionResult> DeleteBehaviourLimit(int id) => Ok(await _service.DeleteBehaviourLimitAsync(id));

        [HttpGet("GetIncomeResiliences")]
        public async Task<IActionResult> GetIncomeResiliences() => Ok(await _service.GetIncomeResiliencesAsync());
        [HttpPost("SaveIncomeResilience")]
        public async Task<IActionResult> SaveIncomeResilience([FromBody] IncomeResilienceDto dto) => Ok(await _service.SaveIncomeResilienceAsync(dto));
        [HttpDelete("DeleteIncomeResilience/{id}")]
        public async Task<IActionResult> DeleteIncomeResilience(int id) => Ok(await _service.DeleteIncomeResilienceAsync(id));

        [HttpGet("GetScoreMultipliers")]
        public async Task<IActionResult> GetScoreMultipliers() => Ok(await _service.GetScoreMultipliersAsync());
        [HttpPost("SaveScoreMultiplier")]
        public async Task<IActionResult> SaveScoreMultiplier([FromBody] ScoreMultiplierDto dto) => Ok(await _service.SaveScoreMultiplierAsync(dto));
        [HttpDelete("DeleteScoreMultiplier/{id}")]
        public async Task<IActionResult> DeleteScoreMultiplier(int id) => Ok(await _service.DeleteScoreMultiplierAsync(id));

        [HttpGet("GetPostLoanBuffers")]
        public async Task<IActionResult> GetPostLoanBuffers() => Ok(await _service.GetPostLoanBuffersAsync());
        [HttpPost("SavePostLoanBuffer")]
        public async Task<IActionResult> SavePostLoanBuffer([FromBody] PostLoanBufferDto dto) => Ok(await _service.SavePostLoanBufferAsync(dto));
        [HttpDelete("DeletePostLoanBuffer/{id}")]
        public async Task<IActionResult> DeletePostLoanBuffer(int id) => Ok(await _service.DeletePostLoanBufferAsync(id));

        [HttpGet("GetSalaryBands")]
        public async Task<IActionResult> GetSalaryBands() => Ok(await _service.GetSalaryBandsAsync());
        [HttpPost("SaveSalaryBand")]
        public async Task<IActionResult> SaveSalaryBand([FromBody] SalaryMultipleBandDto dto) => Ok(await _service.SaveSalaryBandAsync(dto));
        [HttpDelete("DeleteSalaryBand/{id}")]
        public async Task<IActionResult> DeleteSalaryBand(int id) => Ok(await _service.DeleteSalaryBandAsync(id));

        [HttpGet("GetRiskCaps")]
        public async Task<IActionResult> GetRiskCaps() => Ok(await _service.GetRiskCapsAsync());
        [HttpPost("SaveRiskCap")]
        public async Task<IActionResult> SaveRiskCap([FromBody] RiskCapDto dto) => Ok(await _service.SaveRiskCapAsync(dto));
        [HttpDelete("DeleteRiskCap/{id}")]
        public async Task<IActionResult> DeleteRiskCap(int id) => Ok(await _service.DeleteRiskCapAsync(id));

        [HttpPost("ApplyChangeId")]
        public async Task<IActionResult> ApplyChangeId() => Ok(await _service.ApplyChangeIdAsync());
    }
}
