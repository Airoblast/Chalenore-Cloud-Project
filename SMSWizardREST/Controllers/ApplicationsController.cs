using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces;
using SMSWizardREST.Model;

namespace SMSWizardREST.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ApplicationsController : ControllerBase
    {
        private readonly AppSettings _mySettings;
        private readonly IApplicationsInterface _applicationsService;
        public ApplicationsController(IOptions<AppSettings> mySettings, IApplicationsInterface applicationsService)
        {
            _mySettings = mySettings.Value;
            _applicationsService = applicationsService;
        }

        [Route("/GetApplicationStatus")]
        [HttpGet()]
        public async Task<IActionResult> GetApplicationStatus()
        {
            var status = await _applicationsService.GetApplicationStatusAsync();
            if (status == null || !status.Any())
            {
                return NotFound("No application status found for the specified user.");
            }
            return Ok(status);
        }

        [Route("/getHomescreenStats")]
        [HttpGet]
        public async Task<ActionResult<dto_ApplicationsHomeScreenStats>> getHomescreenStats()
        {
            return await _applicationsService.getHomeScreen();

        }

        [Route("/GetApplicationStatusTest")]
        [HttpGet()]
        public async Task<IActionResult> GetApplicationStatusTest()
        {
            var status = await _applicationsService.GetApplicationStatusAsyncTest();
            if (status == null || !status.Any())
            {
                return NotFound("No application status found for the specified user.");
            }
            return Ok(status);
        }

        [Route("/getHomescreenStatsTest")]
        [HttpGet]
        public async Task<ActionResult<dto_ApplicationsHomeScreenStats>> getHomescreenStatsTest()
        {
            return await _applicationsService.getHomeScreenTest();

        }

        [Route("/GetNotes")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<List<ApplicationNoteDto>>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetNotes([FromQuery] int applicationId)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<List<ApplicationNoteDto>> { Success = false, Message = "Application ID must be greater than zero." });
            }

            var response = await _applicationsService.GetApplicationNotesAsync(applicationId);

            // Return 200 OK regardless of success/fail, as the ServiceResponse handles the status internally.
            // This is a common pattern when using a unified ServiceResponse wrapper.
            return Ok(response);
        }

        [Route("/PostNote")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<bool>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> PostNote([FromBody] ApplicationNoteDto noteDto)
        {
            // Basic validation check
            if (noteDto == null || string.IsNullOrWhiteSpace(noteDto.Message))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid note data provided." });
            }

            var response = await _applicationsService.PostApplicationNoteAsync(noteDto);

            // Return 200 OK with the response object
            return Ok(response);
        }


        // -------------------------------------------------------------
        // APPLICATION PROGRESS LOG ENDPOINTS
        // -------------------------------------------------------------

        [Route("/GetProgressLog")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<List<ApplicationProgressLogDto>>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetProgressLog([FromQuery] int applicationId)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<List<ApplicationProgressLogDto>> { Success = false, Message = "Application ID must be greater than zero." });
            }

            var response = await _applicationsService.GetProgressLogAsync(applicationId);

            return Ok(response);
        }

        [Route("/CreateProgressLog")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<bool>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateProgressLog([FromBody] ApplicationProgressLogDto logEntry)
        {
            if (logEntry == null || logEntry.ApplicationID <= 0 || string.IsNullOrWhiteSpace(logEntry.StepName))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid log data provided." });
            }

            var response = await _applicationsService.CreateProgressLogEntryAsync(logEntry);

            return Ok(response);
        }

        [Route("/UpdateProgressLog/{logId}")]
        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<bool>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateProgressLog(long logId, [FromBody] ApplicationProgressLogDto logEntry)
        {
            if (logEntry == null || logId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid log ID or data provided." });
            }

            // Note: logEntry is used to carry the update data, but logId from the route is used for WHERE clause
            var response = await _applicationsService.UpdateProgressLogEntryAsync(logId, logEntry);

            if (response.Success == false)
            {
                return NotFound(response);
            }

            return Ok(response);
        }

        [Route("/GetApplicationLogs/{applicationId:int}")]
        [HttpGet]
        [ProducesResponseType(typeof(List<ApplicationLogDto>), 200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> GetApplicationLogs(int applicationId)
        {
            var logs = await _applicationsService.GetApplicationLogsAsync(applicationId);

            // Check for null or empty list
            if (logs == null || !logs.Any())
            {
                // Return 404 if the application ID exists but has no logs, or if the ID is invalid
                return NotFound($"No logs found for Application ID {applicationId}.");
            }

            return Ok(logs);
        }

        [Route("/GetEmplymentConfirmation/{applicationId:int}")]
        [HttpGet]
        [ProducesResponseType(typeof(EmploymentDetailsDto), 200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> GetEmplymentConfirmation(int applicationId)
        {
            var logs = await _applicationsService.GetEmploymentConfirmation(applicationId);

            // Check for null or empty list
            if (logs == null)
            {
                // Return 404 if the application ID exists but has no logs, or if the ID is invalid
                return NotFound($"No logs found for Application ID {applicationId}.");
            }

            return Ok(logs);
        }

        [Route("/GetAffordabilityDashboard/{applicationId:int}")]
        [HttpGet]
        [ProducesResponseType(typeof(AffordabilityDashboardDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetAffordabilityDashboard(int applicationId)
        {
            if (applicationId <= 0)
            {
                return BadRequest("Application ID must be greater than zero.");
            }

            var dashboardData = await _applicationsService.GetAffordabilityDashboardAsync(applicationId);

            // Check if the returned DTO is null or, if an empty one is returned on error, check a key metric
            if (dashboardData == null || dashboardData.TotalNumberOfOpenAccounts == 0)
            {
                // This assumes 0 open accounts means no data, or a better check can be made.
                return NotFound($"Affordability data not found for Application ID {applicationId}.");
            }

            return Ok(dashboardData);
        }

        // === NEW AFFORDABILITY ENDPOINTS ===

        /// <summary>
        /// GET: Gets all data needed for the affordability vetting screen.
        /// </summary>
        [Route("/GetAffordabilityVetting/{applicationId:int}", Name = "GetAffordabilityVetting")]
        [HttpGet]
        [ProducesResponseType(typeof(AffordabilityVettingDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetAffordabilityVetting(int applicationId)
        {
            var response = await _applicationsService.GetAffordabilityVettingAsync(applicationId);

            if (!response.Success || response.Data == null)
            {
                return NotFound(response.Message);
            }

            return Ok(response.Data);
        }

        /// <summary>
        /// PUT: Updates the main affordability report with vetted values.
        /// </summary>
        [Route("/UpdateAffordabilityReport/{reportId:int}")]
        [HttpPut]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateAffordabilityReport(int reportId, [FromBody] AffordabilityReportDto reportDto)
        {
            if (reportId != reportDto.AffordabilityReportId)
            {
                return BadRequest("Report ID mismatch between route and body.");
            }

            var response = await _applicationsService.UpdateAffordabilityReportAsync(reportId, reportDto);

            if (!response.Success)
            {
                // Differentiate between "not found" and other errors if possible
                if (response.Message.Contains("not found"))
                    return NotFound(response.Message);

                return BadRequest(response.Message);
            }

            return NoContent(); // Standard for a successful PUT
        }

        /// <summary>
        /// POST: Adds a new manual line item (e.g., manual expense) to the report.
        /// </summary>
        [Route("/AddAffordabilityItem")]
        [HttpPost]
        [ProducesResponseType(typeof(AffordabilityItemDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AddAffordabilityItem([FromBody] AffordabilityItemDto itemDto)
        {
            if (itemDto == null || itemDto.AffordabilityReportId <= 0)
            {
                return BadRequest("Invalid item data. AffordabilityReportId is required.");
            }

            var response = await _applicationsService.AddAffordabilityItemAsync(itemDto);

            if (!response.Success || response.Data.newItem == null)
            {
                return BadRequest(response.Message);
            }

            // Return a 201 Created with a link to the main vetting report and the new item
            return CreatedAtRoute(
                "GetAffordabilityVetting",
                new { applicationId = response.Data.applicationId },
                response.Data.newItem
            );
        }

        /// <summary>
        /// DELETE: Deletes a specific line item (e.g., an incorrect expense).
        /// </summary>
        [Route("/DeleteAffordabilityItem/{affordabilityItemId:int}")]
        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DeleteAffordabilityItem(int affordabilityItemId)
        {
            if (affordabilityItemId <= 0)
            {
                return BadRequest("Invalid item ID.");
            }

            var response = await _applicationsService.DeleteAffordabilityItemAsync(affordabilityItemId);

            if (!response.Success)
            {
                if (response.Message.Contains("not found"))
                    return NotFound(response.Message);

                return BadRequest(response.Message);
            }

            return NoContent(); // Standard for a successful DELETE
        }

        [Route("/GetBankStatement/{applicationId:int}")]
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<BankTransactionDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetBankStatement(int applicationId)
        {
            var transactions = await _applicationsService.GetBankStatementAsync(applicationId);

            if (transactions == null || !transactions.Any())
            {
                return NotFound($"No bank statement transactions found for Application ID {applicationId}.");
            }

            return Ok(transactions);
        }

        [Route("/GetCreditReportAccounts/{applicationId:int}")]
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<CreditReportAccountDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetCreditReportAccounts(int applicationId)
        {
            var accounts = await _applicationsService.GetCreditReportAccountsAsync(applicationId);

            if (accounts == null || !accounts.Any())
            {
                return NotFound($"No credit report accounts found for Application ID {applicationId}.");
            }

            return Ok(accounts);
        }

        [Route("/GetApplicationFiles/{applicationId}/files")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<UploadedFileDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<UploadedFileDto>>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ServiceResponse<IEnumerable<UploadedFileDto>>>> GetApplicationFiles(int applicationId)
        {
            var response = await _applicationsService.GetApplicationFilesAsync(applicationId);

            if (!response.Success)
            {
                if (response.Message.Contains("No files found"))
                {
                    return NotFound(response);
                }
                return StatusCode(StatusCodes.Status500InternalServerError, response);
            }

            return Ok(response);
        }

        [Route("/GetApplicationBankStatementFiles/{applicationId}/files")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<UploadedFileDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<UploadedFileDto>>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ServiceResponse<IEnumerable<UploadedFileDto>>>> GetApplicationBankStatementFiles(int applicationId)
        {
            var response = await _applicationsService.GetApplicationBankStatementFileAsync(applicationId);

            if (!response.Success)
            {
                if (response.Message.Contains("No files found"))
                {
                    return NotFound(response);
                }
                return StatusCode(StatusCodes.Status500InternalServerError, response);
            }

            return Ok(response);
        }

        [Route("/GetApplicationPayslipFiles/{applicationId}/files")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<UploadedFileDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<UploadedFileDto>>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ServiceResponse<IEnumerable<UploadedFileDto>>>> GetApplicationPayslipFiles(int applicationId)
        {
            var response = await _applicationsService.GetApplicationPayslipFileAsync(applicationId);

            if (!response.Success)
            {
                if (response.Message.Contains("No files found"))
                {
                    return NotFound(response);
                }
                return StatusCode(StatusCodes.Status500InternalServerError, response);
            }

            return Ok(response);
        }

        [Route("/PostNewApplicationTest")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<int>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> PostNewApplication()
        {
            // Basic validation check

            var response = await _applicationsService.CreateNewApplicationTestAsync();

            // Return 200 OK with the response object
            return Ok(response);
        }

        [Route("/CreateApplicationImgAsync")]
        [HttpPost]
        public async Task<IActionResult> CreateApplicationImgAsync(ApplicationImageDto applicationFile)
        {
            if (applicationFile == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.CreateApplicationImgAsync(applicationFile);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/DeleteFile/{fileId}")]
        [HttpDelete] // Or [HttpPost] if you prefer
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DeleteFile(long fileId, string UserID)
        {
            if (fileId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid File ID." });
            }

            var response = await _applicationsService.DeleteApplicationFileAsync(fileId, UserID);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("/ResubmitOCR/{fileId}")]
        [HttpDelete] // Or [HttpPost] if you prefer
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ResubmitOCR(long fileId)
        {
            if (fileId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid File ID." });
            }

            var response = await _applicationsService.ResubmitApplicationFileAsync(fileId);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        [Route("/ResetError/{fileId}")]
        [HttpPost] // Or [HttpPost] if you prefer
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ResetError(long fileId)
        {
            if (fileId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid File ID." });
            }

            var response = await _applicationsService.ResetError(fileId);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("/UpdateProFlash/{fileId}/{proFlash}")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateProFlash(long fileId, string proFlash)
        {
            if (fileId <= 0 || string.IsNullOrWhiteSpace(proFlash))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid parameters." });
            }

            var response = await _applicationsService.UpdateProFlashAsync(fileId, proFlash);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("/CreateManualAffordabilityReport/{applicationId}")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateManualAffordabilityReport(long applicationId)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.CreateManualAffordabilityReportAsync(applicationId);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("/SubmitApproval")]
        [HttpPost]
        public async Task<IActionResult> SubmitApproval([FromBody] ApprovalRequestDto request)
        {
            var result = await _applicationsService.SubmitApprovalAsync(request);
            return Ok(result);
        }

        [Route("/GetApprovalStatus/{applicationId}/{userId}")]
        [HttpGet]
        public async Task<IActionResult> GetApprovalStatus(int applicationId, string userId)
        {
            var result = await _applicationsService.GetApprovalStatusAsync(applicationId, userId);
            return Ok(result);
        }

       

        [Route("/UpdateAffordabilityItemIsDebit/{itemId}/{isDebit}")]
        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<bool>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateAffordabilityItemIsDebit(int itemId, bool isDebit)
        {
            if (itemId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Item ID." });
            }

            var response = await _applicationsService.UpdateAffordabilityItemIsDebitAsync(itemId, isDebit);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("/UpdateAffordabilityItemIsDebit_New/{itemId}/{isDebit}")]
        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<bool>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateAffordabilityItemIsDebit_New(int itemId, bool isDebit)
        {
            if (itemId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Item ID." });
            }

            var response = await _applicationsService.UpdateAffordabilityItemIsDebitAsync_New(itemId, isDebit);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("UpdateApplicationFile")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationFile([FromForm] UpdateApplicationFileRequest request)
        {
            if (request.FileId <= 0 || request.File == null)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid data." });
            }

            var result = await _applicationsService.UpdateApplicationFileAsync(request.FileId, request.ApplicationId, request.File);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        [Route("/GetApplicationWizardDetails")]
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ApplicationWizardDetailDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetApplicationWizardDetails([FromQuery] string dateFrom, [FromQuery] string dateTo)
        {
            // Parse dates with a fallback to last 30 days if null/invalid
            if (!DateTime.TryParse(dateFrom, out DateTime from)) from = DateTime.Now.AddDays(-30);
            if (!DateTime.TryParse(dateTo, out DateTime to)) to = DateTime.Now;

            var result = await _applicationsService.GetApplicationWizardDetailsAsync(from, to);

            if (result == null || !result.Any())
            {
                return NotFound($"No applications found between {from:yyyy-MM-dd} and {to:yyyy-MM-dd}.");
            }

            return Ok(result);
        }

        // --- Month End Management Endpoints ---

        [Route("/GetMonthEndSummaries")]
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<dto_MonthEndSummary>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMonthEndSummaries()
        {
            var result = await _applicationsService.GetMonthEndSummariesAsync();
            return Ok(result);
        }

        [Route("/GetApplicationsByMonthEnd")]
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<HeroHubApplicationGridDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetApplicationsByMonthEnd([FromQuery] string monthEnd)
        {
            if (string.IsNullOrEmpty(monthEnd))
            {
                return BadRequest("MonthEnd parameter is required.");
            }
            var result = await _applicationsService.GetApplicationsByMonthEndAsync(monthEnd);
            return Ok(result);
        }

        [Route("/PerformMonthEndClosure")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> PerformMonthEndClosure([FromQuery] string monthEnd, [FromBody] List<int> excludedIds)
        {
            if (string.IsNullOrEmpty(monthEnd))
            {
                return BadRequest("MonthEnd value (e.g., 03-2026) is required.");
            }
            var response = await _applicationsService.PerformMonthEndClosureAsync(monthEnd, excludedIds);
            return Ok(response);
        }

        [Route("/GetAffordabilityReportsList/{applicationId:int}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<AffordabilityReportDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAffordabilityReportsList(int applicationId)
        {
            var response = await _applicationsService.GetAffordabilityReportsListAsync(applicationId);
            return Ok(response);
        }

        [Route("/ActivateAffordabilityReport/{applicationId:int}/{reportId:int}")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> ActivateAffordabilityReport(int applicationId, int reportId)
        {
            var response = await _applicationsService.ActivateAffordabilityReportAsync(applicationId, reportId);
            return Ok(response);
        }

        [Route("/DeactivateAffordabilityReport/{reportId:int}")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeactivateAffordabilityReport(int reportId)
        {
            var response = await _applicationsService.DeactivateAffordabilityReportAsync(reportId);
            return Ok(response);
        }

        [Route("/GetApplicationsHistory")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ApplicationHistoryDto>>> GetApplicationsHistory()
        {
            var result = await _applicationsService.GetApplicationsHistoryAsync();
            return Ok(result);
        }

        [Route("/GetApplicationReasons")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<dto_ApplicationReason>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetApplicationReasons([FromQuery] string? type = null)
        {
            var response = await _applicationsService.GetApplicationReasonsAsync(type);
            return Ok(response);
        }

        [Route("/GetAllApplicationReasons")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<dto_ApplicationReason>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllApplicationReasons()
        {
            var response = await _applicationsService.GetAllApplicationReasonsAsync();
            return Ok(response);
        }

        [Route("/SaveApplicationReason")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> SaveApplicationReason([FromBody] dto_ApplicationReason reason)
        {
            var response = await _applicationsService.SaveApplicationReasonAsync(reason);
            return Ok(response);
        }

        [Route("/ToggleApplicationReasonStatus/{id:int}")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> ToggleApplicationReasonStatus(int id)
        {
            var response = await _applicationsService.ToggleApplicationReasonStatusAsync(id);
            return Ok(response);
        }

        [Route("/DeleteApplicationReason/{id:int}")]
        [HttpDelete]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteApplicationReason(int id)
        {
            var response = await _applicationsService.DeleteApplicationReasonAsync(id);
            return Ok(response);
        }
    }
}
