using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Interfaces;

namespace SMSWizardREST.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DealerImportController : ControllerBase
    {
        private readonly IDealerImportInterface _dealerImportService;

        public DealerImportController(IDealerImportInterface dealerImportService)
        {
            _dealerImportService = dealerImportService;
        }

        // POST: api/DealerImport/upload
        [HttpPost("upload")]
        public async Task<IActionResult> UploadDealers(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file was uploaded.");

            var extension = Path.GetExtension(file.FileName);
            if (!string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Only .csv or .txt files are supported.");

            var response = await _dealerImportService.ImportDealersAsync(file);

            if (!response.Success && response.Data == null)
                return StatusCode(StatusCodes.Status500InternalServerError, response);

            return Ok(response);
        }

        // POST: api/DealerImport/sync-banking
        // Copies dealer banking details onto the linked PWords user records
        // (matched via vw_DealerCodes.ActiveRepresentative = Dealers.DealerCode).
        // Run this after a dealer file import to bring user banking up to date.
        [HttpPost("sync-banking")]
        public async Task<IActionResult> SyncBankingDetails()
        {
            var response = await _dealerImportService.SyncBankingDetailsToPWordsAsync();

            if (!response.Success)
                return StatusCode(StatusCodes.Status500InternalServerError, response);

            return Ok(response);
        }
    }
}
