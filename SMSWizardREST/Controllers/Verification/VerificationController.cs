using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Interfaces.Verification;
using static SMSWizardREST.DTO.Verification;

namespace SMSWizardREST.Controllers.Verification
{
    [Route("[controller]")]
    [ApiController]
    public class VerificationController : ControllerBase
    {
        private readonly IIdentityVerificationService _verificationService;

        public VerificationController(IIdentityVerificationService verificationService)
        {
            _verificationService = verificationService;
        }

        [HttpGet("GetQuestions/{applicationId}")]
        public async Task<IActionResult> GetQuestions(string applicationId, [FromQuery] bool isSuspicious = false)
        {
            try
            {
                // This generates questions dynamically based on the specific customer's Experian report
                var questions = await _verificationService.GenerateQuestionsAsync(applicationId, isSuspicious);
                return Ok(questions);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("Verify")]
        public IActionResult VerifyCustomer([FromBody] VerificationRequest request)
        {
            var result = _verificationService.VerifyAnswers(request);
            return Ok(result);
        }
    }
}
