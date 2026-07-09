using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.DTO.InstallmentCalculation;
using SMSWizardREST.Interfaces.InstallmentCalculation;

namespace SMSWizardREST.Controllers.InstallmentCalculation
{
    [Route("[controller]")]
    [ApiController]
    public class CreditCalculationController : ControllerBase
    {
        private readonly ICreditCalculationInterface _creditService;

        public CreditCalculationController(ICreditCalculationInterface creditService)
        {
            _creditService = creditService;
        }

        [Route("/CalculateCreditLimit")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<CreditCheckResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> CalculateCreditLimit([FromBody] CreditCheckRequest request)
        {
            if (request == null)
                return BadRequest("Invalid request.");

            var response = await _creditService.CalculateCreditLimitAsync(request);
            return Ok(response);
        }
    }
}
