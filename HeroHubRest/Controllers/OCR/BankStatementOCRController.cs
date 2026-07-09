using HeroHubRest.Interfaces.OCR;
using HeroHubRest.Interfaces.Rules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SharedModels.DTO.Rules;

namespace HeroHubRest.Controllers.OCR
{
    [Route("[controller]")]
    [ApiController]
    public class BankStatementOCRController : ControllerBase
    {
        private readonly IBankStatementOCRService _bankStatementOCRService;

        // Dependency Injection: The concrete data service (e.g., SqlRulesDataService) 
        // is injected via the interface (IRulesDataService).
        public BankStatementOCRController(IBankStatementOCRService bankStatementOCRService)
        {
            _bankStatementOCRService = bankStatementOCRService;
        }

        [Route("/GetBankStatements")]
        [HttpGet]
        public async Task<ActionResult<List<BankStatementFiles>>> GetBankStatements()
        {
            var Statements = await _bankStatementOCRService.GetAllUnprocessedBankStatementsAsync();
            if (Statements == null)
            {
                return NotFound(new { Message = "No Statements found." });
            }
            return Ok(Statements);
        }

        [Route("/ProcessBankStatementOCR")]
        [HttpPost]
        public async Task<ActionResult> ProcessBankStatementOCR(string PDFFilePath, string ApplicationID, string Id)
        {
            if (PDFFilePath == null || PDFFilePath == "")
            {
                return BadRequest(new { Message = "Invalid File Path" });
            }

            // Call the service layer, which now handles data retrieval internally
            var result = await _bankStatementOCRService.ProcessBankStatementAsync(PDFFilePath, ApplicationID, Id);

            

            // Return HTTP 200 OK with the result (Continue or Refer)
            return Ok(result);
        }

        [Route("/GetPayslips")]
        [HttpGet]
        public async Task<ActionResult<List<BankStatementFiles>>> GetPayslips()
        {
            var Statements = await _bankStatementOCRService.GetAllUnprocessedPayslipsAsync();
            if (Statements == null)
            {
                return NotFound(new { Message = "No Statements found." });
            }
            return Ok(Statements);
        }

        [Route("/GetIDs")]
        [HttpGet]
        public async Task<ActionResult<List<BankStatementFiles>>> GetIDs()
        {
            var Statements = await _bankStatementOCRService.GetAllUnprocessedIDAsync();
            if (Statements == null)
            {
                return NotFound(new { Message = "No Statements found." });
            }
            return Ok(Statements);
        }

    }
}
