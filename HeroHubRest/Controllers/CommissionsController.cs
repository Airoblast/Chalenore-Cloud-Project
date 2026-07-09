using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SharedModels.DTO.Commission;
using HeroHubRest.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace HeroHubRest.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CommissionsController : ControllerBase
    {
        private readonly ICommissionInterface _commissionService;

        public CommissionsController(ICommissionInterface commissionService)
        {
            _commissionService = commissionService;
        }

        [HttpGet("profiles")]
        public async Task<ActionResult<ServiceResponse<IEnumerable<CommissionProfileDto>>>> GetProfiles()
        {
            var response = await _commissionService.GetAllProfilesAsync();
            if (!response.Success) return StatusCode(500, response);
            return Ok(response);
        }

        [HttpGet("profiles/{id}")]
        public async Task<ActionResult<ServiceResponse<CommissionProfileDto>>> GetProfile(int id)
        {
            var response = await _commissionService.GetProfileByIdAsync(id);
            if (!response.Success) return NotFound(response);
            return Ok(response);
        }

        [HttpGet("profiles/recipient/{recipientId}")]
        public async Task<ActionResult<ServiceResponse<CommissionProfileDto>>> GetProfileByRecipient(string recipientId)
        {
            var response = await _commissionService.GetProfileByRecipientIdAsync(recipientId);
            if (!response.Success) return NotFound(response);
            return Ok(response);
        }

        [HttpPost("profiles")]
        public async Task<ActionResult<ServiceResponse<CommissionProfileDto>>> CreateProfile([FromBody] CommissionProfileDto profileDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ServiceResponse<CommissionProfileDto> { Success = false, Message = "Invalid model state." });
            }

            var response = await _commissionService.CreateProfileAsync(profileDto);
            if (!response.Success) return BadRequest(response);
            return CreatedAtAction(nameof(GetProfile), new { id = response.Data.ProfileID }, response);
        }

        [HttpPut("profiles/{id}")]
        public async Task<ActionResult<ServiceResponse<bool>>> UpdateProfile(int id, [FromBody] CommissionProfileDto profileDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid model state." });
            }

            var response = await _commissionService.UpdateProfileAsync(id, profileDto);
            if (!response.Success) return BadRequest(response);
            return Ok(response);
        }

        [HttpDelete("profiles/{id}")]
        public async Task<ActionResult<ServiceResponse<bool>>> DeleteProfile(int id)
        {
            var response = await _commissionService.DeleteProfileAsync(id);
            if (!response.Success) return NotFound(response);
            return Ok(response);
        }

        [HttpPost("calculate-deal")]
        public async Task<ActionResult<ServiceResponse<decimal>>> CalculateDealCommission([FromBody] CommissionCalculateRequestDto request)
        {
            if (request == null || request.ApplicationID <= 0)
            {
                return BadRequest(new ServiceResponse<decimal> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _commissionService.CalculateDealCommissionAsync(request.ApplicationID);
            if (!response.Success) return StatusCode(500, response);
            return Ok(response);
        }

        [HttpPost("month-end-run")]
        public async Task<ActionResult<ServiceResponse<bool>>> RunMonthEnd([FromBody] CommissionMonthEndRunRequestDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Period))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid period specified." });
            }

            var response = await _commissionService.RunMonthEndCommissionAsync(request.Period);
            if (!response.Success) return StatusCode(500, response);
            return Ok(response);
        }

        [HttpGet("ledger")]
        public async Task<ActionResult<ServiceResponse<IEnumerable<CommissionLedgerDto>>>> GetLedger([FromQuery] string period, [FromQuery] string? recipientId = null)
        {
            if (string.IsNullOrWhiteSpace(period))
            {
                return BadRequest(new ServiceResponse<IEnumerable<CommissionLedgerDto>> { Success = false, Message = "Period is required." });
            }

            var response = await _commissionService.GetLedgerAsync(period, recipientId);
            if (!response.Success) return StatusCode(500, response);
            return Ok(response);
        }

        [HttpGet("download-report")]
        public async Task<IActionResult> DownloadReport([FromQuery] string period)
        {
            if (string.IsNullOrWhiteSpace(period))
            {
                return BadRequest("Period is required.");
            }

            try
            {
                byte[] fileBytes = await _commissionService.GenerateMonthEndReportAsync(period);
                string fileName = $"CommissionReport_{period}.xlsx";
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error generating report: {ex.Message}");
            }
        }
    }
}
