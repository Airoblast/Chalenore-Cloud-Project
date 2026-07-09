using HeroHubRest.Interfaces.Experian;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO.Experian;

namespace HeroHubRest.Controllers.Experian
{
    [Route("[controller]")]
    [ApiController]
    public class ExperianController : ControllerBase
    {
        private readonly IExperianService _ExperianService;
        public ExperianController(IExperianService ExperianService)
        {
            _ExperianService = ExperianService;
        }

        [Route("/CreditSnapShot")]
        [HttpPost]
        public async Task<IActionResult> GetCreditSnapshot([FromBody] CSSS_Request request)
        {
            if (request == null || string.IsNullOrEmpty(request.IdNumber))
            {
                return BadRequest("ID Number is required.");
            }

            try
            {
                // Call the service layer
                var result = await _ExperianService.GetCreditSnapshotAsync(request);

                // Return the clean C# DTO, which ASP.NET Core serializes to JSON by default
                return Ok(result);
            }
            catch (Exception ex)
            {
                // Log the exception (best practice)
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        [Route("/CreditGetPersonScore")]
        [HttpPost]
        public async Task<IActionResult> CreditGetPersonScore([FromBody] GetPersonScore_Request request)
        {
            if (request == null || string.IsNullOrEmpty(request.IdNumber))
            {
                return BadRequest("ID Number is required.");
            }

            try
            {
                // Call the service layer
                var result = await _ExperianService.GetPersonsScoreAsync(request);

                // Return the clean C# DTO, which ASP.NET Core serializes to JSON by default
                return Ok(result);
            }
            catch (Exception ex)
            {
                // Log the exception (best practice)
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }

        [Route("/FullCreditReport")]
        [HttpPost]
        public async Task<IActionResult> GetFullCreditReport([FromBody] NS_Request request, string ApplicationID, [FromQuery] string? userId = null)
        {
            // Basic validation for required XML fields (matching documentation)
            if (request == null || string.IsNullOrEmpty(request.Identity_number) || string.IsNullOrEmpty(request.Surname)
                || string.IsNullOrEmpty(request.Forename) || string.IsNullOrEmpty(request.Gender)
                || string.IsNullOrEmpty(request.DateOfBirth) || string.IsNullOrEmpty(request.Address1)
                || string.IsNullOrEmpty(request.Address2) || string.IsNullOrEmpty(request.PostalCode))
            {
                // List the required fields for clarity
                return BadRequest("Identity_number, Surname, Forename, Gender, DateOfBirth (YYYYMMDD), Address1, Address2, and PostalCode are required.");
            }

            try
            {
                // Call the new service method
                var result = await _ExperianService.GetFullCreditReportAsync(request, ApplicationID, userId);

                // Return the clean C# DTO
                return Ok(result);
            }
            catch (Exception ex)
            {
                // Log the exception (best practice)
                return StatusCode(500, $"An error occurred during Full Credit Report retrieval: {ex.Message}");
            }
        }

        [Route("/PingExperianServer")]
        [HttpGet]
        public async Task<IActionResult> PingExperianServer()
        {
            try
            {
                bool isOnline = await _ExperianService.PingServerAsync();

                if (isOnline)
                {
                    return Ok(new { message = "Experian Server is Online", success = true });
                }
                else
                {
                    return StatusCode(502, new { message = "Experian Server did not return true", success = false });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while pinging the server: {ex.Message}");
            }
        }

        [Route("/LoadSavedJson")]
        [HttpPost]
        public async Task<IActionResult> LoadSavedJson([FromBody] dynamic rawData, [FromQuery] string ApplicationID, [FromQuery] string? userId = null)
        {
            try
            {
                // Convert the dynamic body back to a string
                string jsonString = rawData.ToString();

                if (string.IsNullOrEmpty(ApplicationID))
                {
                    return BadRequest("ApplicationID is required as a query parameter.");
                }

                await _ExperianService.ProcessManualJsonReportAsync(jsonString, ApplicationID, userId);

                return Ok(new { message = "Data successfully re-processed and saved to database.", ApplicationID });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error processing manual JSON: {ex.Message}");
            }
        }

        [Route("/LatestCreditScore/{applicationId}")]
        [HttpGet]
        public async Task<IActionResult> GetLatestCreditScore(string applicationId)
        {
            if (string.IsNullOrEmpty(applicationId))
            {
                return BadRequest("ApplicationID is required.");
            }

            try
            {
                var result = await _ExperianService.GetLatestCreditScoreAsync(applicationId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred while fetching the credit score: {ex.Message}");
            }
        }

    }
}

