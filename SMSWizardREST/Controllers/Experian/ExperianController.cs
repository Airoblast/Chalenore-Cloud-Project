using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces;
using SMSWizardREST.Interfaces.Experian;
using SMSWizardREST.Services.Experian;

namespace SMSWizardREST.Controllers.Experian
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExperianController : ControllerBase
    {
        private readonly IExperianService _ExperianService;
        public ExperianController(IExperianService ExperianService)
        {
            _ExperianService = ExperianService;
        }

    

        [Route("/GetFullSavedCreditReport")]
        [HttpPost]
        public async Task<IActionResult> GetFullSavedCreditReport(string ApplicationID)
        {
            // Basic validation for required XML fields (matching documentation)
           
            try
            {
                // Call the new service method
                var result = await _ExperianService.GetSavedCreditReport(ApplicationID);

                // Return the clean C# DTO
                return Ok(result);
            }
            catch (Exception ex)
            {
                // Log the exception (best practice)
                return StatusCode(500, $"An error occurred during Full Credit Report retrieval: {ex.Message}");
            }
        }

        [Route("/GetFullSavedCreditENQUIRYReport")]
        [HttpPost]
        public async Task<IActionResult> GetFullSavedCreditENQUIRYReport(string CC_ENQUIRY_ID)
        {
            // Basic validation for required XML fields (matching documentation)

            try
            {
                // Call the new service method
                var result = await _ExperianService.GetFullSavedCreditENQUIRYReport(CC_ENQUIRY_ID);

                // Return the clean C# DTO
                return Ok(result);
            }
            catch (Exception ex)
            {
                // Log the exception (best practice)
                return StatusCode(500, $"An error occurred during Full Credit Report retrieval: {ex.Message}");
            }
        }

        [Route("/GetCreditReportHistory")]
        [HttpGet] // Using GET as we are retrieving a list
        public async Task<IActionResult> GetCreditReportHistory(string ApplicationID)
        {
            try
            {
                var result = await _ExperianService.GetCreditReportHistoryAsync(ApplicationID);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error retrieving history: {ex.Message}");
            }
        }
    }
}
