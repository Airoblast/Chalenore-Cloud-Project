using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Interfaces.Gemini;
using System.Threading.Tasks;

namespace SMSWizardREST.Controllers.Gemini
{
    [Route("api/[controller]")]
    [ApiController]
    public class GeminiDashboardController : ControllerBase
    {
        private readonly IGeminiDashboardService _dashboardService;

        public GeminiDashboardController(IGeminiDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("/GetGeminiDashboardData")]
        public async Task<IActionResult> GetGeminiDashboardData()
        {
            var data = await _dashboardService.GetDashboardDataAsync();
            return Ok(data);
        }

        [HttpGet("/GetGeminiPageProgress/{fileId}")]
        public async Task<IActionResult> GetGeminiPageProgress(int fileId)
        {
            var data = await _dashboardService.GetPageProgressAsync(fileId);
            return Ok(data);
        }

        [HttpGet("/GetGeminiApplicationProcessingStatus/{applicationId}")]
        public async Task<IActionResult> GetGeminiApplicationProcessingStatus(string applicationId)
        {
            var data = await _dashboardService.GetApplicationProcessingStatusAsync(applicationId);
            return Ok(data);
        }
    }
}
