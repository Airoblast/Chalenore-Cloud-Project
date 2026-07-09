using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Interfaces;
using SharedModels.Model;
using System;
using System.Threading.Tasks;

namespace SMSWizardREST.Controllers
{
    [Route("api/ReportQuery")]
    [ApiController]
    public class ReportQueryController : ControllerBase
    {
        private readonly IReportDataService _reportDataService;

        public ReportQueryController(IReportDataService reportDataService)
        {
            _reportDataService = reportDataService;
        }

        [HttpGet("fetch")]
        public async Task<IActionResult> FetchReportData([FromQuery] ReportQueryParameters parameters)
        {
            try
            {
                if (string.IsNullOrEmpty(parameters.ReportName))
                {
                    return BadRequest("Report name is required.");
                }

                var data = await _reportDataService.GetReportDataAsync(parameters);
                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
