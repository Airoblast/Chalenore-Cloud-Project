using HeroHubRest.Interfaces;
using HeroHubRest.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SharedModels.DTO;
using SharedModels.Model;
using SharedModels.Modles;
using System;

namespace HeroHubRest.Controllers.Applications
{
    [Route("[controller]")]
    [ApiController]
    public class ApplicationsController : ControllerBase
    {

        private readonly AppSettings _mySettings;
        private readonly IApplicationsInterface _applicationsService;
        private readonly IMemoryCache _cache;
        public ApplicationsController(IOptions<AppSettings> mySettings, IApplicationsInterface applicationsService, IMemoryCache cache)
        {
            _mySettings = mySettings.Value;
            _applicationsService = applicationsService;
            _cache = cache;
        }


        [Route("/GetSuburbs")]
        [HttpGet]
        public async Task<ActionResult<List<string>>> GetSuburbs()
        {
            return await _applicationsService.getSuburbs();
           
        }

        [Route("/GetSuburbsFull")]
        [HttpGet]
        public async Task<ActionResult<List<dto_SuburbCity>>> GetSuburbsFull()
        {
            return await _applicationsService.getSuburbsFull();

        }

        [Route("/GetCity")]
        [HttpGet]
        public async Task<ActionResult<List<string>>> GetCity(string Suburb)
        {
            return await _applicationsService.getCitys(Suburb);

        }

        [Route("/GetPostalCode")]
        [HttpGet]
        public async Task<ActionResult<List<string>>> GetPostalCode(string Suburb)
        {
            return await _applicationsService.getPostalCode(Suburb);

        }

        [Route("/getHomescreenStats")]
        [HttpGet]
        public async Task<ActionResult<dto_ApplicationsHomeScreenStats>> getHomescreenStats(string UserID)
        {
            return await _applicationsService.getHomeScreen(UserID);

        }

        [Route("/getHomescreenStatsPreviousMonth")]
        [HttpGet]
        public async Task<ActionResult<dto_ApplicationsHomeScreenStats>> getHomescreenStatsPreviousMonth(string UserID, [FromQuery] string? monthEnd = null)
        {
            return await _applicationsService.getHomeScreenPreviousMonth(UserID, monthEnd);

        }

        [Route("/GetApplicationStatus")]
        [HttpGet()]
        public async Task<IActionResult> GetApplicationStatus(string userId)
        {
            var status = await _applicationsService.GetApplicationStatusAsync(userId);
            if (status == null || !status.Any())
            {
                return NotFound("No application status found for the specified user.");
            }
            return Ok(status);
        }

        [Route("/GetApplicationDetails")]
        [HttpGet()]
        public async Task<ActionResult<AdditionalInfoFormDto>> GetApplicationDetails(int applicationId)
        {
            var applicationDetails = await _applicationsService.GetApplicationDetailsAsync(applicationId);

            if (applicationDetails == null)
            {
                return NotFound();
            }

            return Ok(applicationDetails);
        }

        [Route("/GetApplicationDetailsWizard")]
        [HttpGet()]
        public async Task<ActionResult<AdditionalInfoFormDtoWizard>> GetApplicationDetailsWizard(int applicationId)
        {
            var applicationDetails = await _applicationsService.GetApplicationDetailsWizardAsync(applicationId);

            if (applicationDetails == null)
            {
                return NotFound();
            }

            return Ok(applicationDetails);
        }

        [Route("/UpdateApplicationDetails")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationDetails(AdditionalInfoFormDto applicationDetails, [FromQuery] string userId)
        {
            if (applicationDetails == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.UpdateApplicationDetailsAsync(applicationDetails, userId);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/UpdateIntrestRate")]
        [HttpPost]
        public async Task<IActionResult> UpdateIntrestRate(string applicationId, string DealerCode, decimal Salary)
        {
            try
            {
                await _applicationsService.UpdateIntrestRate(applicationId, DealerCode, Salary);

            }
            catch (Exception ex)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = $"Error updating interest rate: {ex.Message}" });
            }
           
           

            return Ok(true);
        }

        [Route("/UpdateApplicationAgreeDetails")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationAgreeDetails(AdditionalInfoFormDto applicationDetails)
        {
            if (applicationDetails == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.UpdateApplicationAgreeDetailsAsync(applicationDetails);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/UpdateApplicationFinalLoanDetails")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationFinalLoanDetails(AdditionalInfoFormDto applicationDetails)
        {
            if (applicationDetails == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.UpdateApplicationFinalLoanDetailsAsync(applicationDetails);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/UpdateApplicationCancel")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationCancel(AdditionalInfoFormDto applicationDetails)
        {
            if (applicationDetails == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.UpdateApplicationCancelDetailsAsync(applicationDetails);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

         [Route("OverrideFileError/{fileId}")]
         [HttpPost]
         public async Task<IActionResult> OverrideFileError(long fileId, string? userId = null)
         {
             var response = await _applicationsService.OverrideFileErrorAsync(fileId, userId);
             return Ok(response);
         }

        [Route("DeleteFile/{fileId}")]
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

        [Route("ResubmitOCR/{fileId}")]
        [HttpDelete]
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

        [Route("/GetApplicationSteps")]
        [HttpGet()]
        public async Task<ActionResult<ApplicationStepsDto>> GetApplicationSteps(int applicationId)
        {
            var applicationDetails = await _applicationsService.GetApplicationStepsAsync(applicationId);

            if (applicationDetails == null)
            {
                return NotFound();
            }

            return Ok(applicationDetails);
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

        [Route("/GetApplicationFilesClient/{applicationId}/files")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<UploadedFileDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<IEnumerable<UploadedFileDto>>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ServiceResponse<IEnumerable<UploadedFileDto>>>> GetApplicationFilesClient(int applicationId)
        {
            var response = await _applicationsService.GetApplicationFilesClientAsync(applicationId);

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
            if (noteDto == null  || string.IsNullOrWhiteSpace(noteDto.Message))
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid note data provided." });
            }

            var response = await _applicationsService.PostApplicationNoteAsync(noteDto);

            // Return 200 OK with the response object
            return Ok(response);
        }

        [Route("/PostNewApplication")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<int>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> PostNewApplication([FromBody] ClientApplicationModel applicationDto)
        {
            // Basic validation check
            if (applicationDto == null)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid data provided." });
            }

            var response = await _applicationsService.CreateNewApplicationAsync(applicationDto);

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

        [Route("/GetLastApplicationByClientID")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<ClientApplicationModel>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<ClientApplicationModel>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult> GetLastApplicationByClientID(string ClientID)
        {
            var response = await _applicationsService.GetLastApplicationByClientIDAsync(ClientID);

            return Ok(response);
        }

        [Route("/GetApplicationUpdates")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<ApplicationUpdatesDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<ApplicationUpdatesDto>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult> GetApplicationUpdates(int applicationId)
        {
            var response = await _applicationsService.GetApplicationUpdatesAsync(applicationId);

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

        // -------------------------------------------------------------
        // REPO RATE ENDPOINTS
        // -------------------------------------------------------------

        [Route("/GetActiveRepoRate")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<ApplicationRepoRateDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetActiveRepoRate()
        {
            var response = await _applicationsService.GetActiveRepoRateAsync();
            return Ok(response);
        }

        [Route("/GetAllRepoRates")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<List<ApplicationRepoRateDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllRepoRates()
        {
            var response = await _applicationsService.GetAllRepoRatesAsync();
            return Ok(response);
        }

        [Route("/GetRepoRateById/{id}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<ApplicationRepoRateDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetRepoRateById(long id)
        {
            var response = await _applicationsService.GetRepoRateByIdAsync(id);
            return Ok(response);
        }

        [Route("/CreateRepoRate")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<long>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<long>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateRepoRate([FromBody] ApplicationRepoRateDto rateDto)
        {
            if (rateDto == null || rateDto.Rate <= 0)
            {
                return BadRequest(new ServiceResponse<long> { Success = false, Message = "Invalid repo rate data provided." });
            }

            var response = await _applicationsService.CreateRepoRateAsync(rateDto);
            return Ok(response);
        }

        [Route("/UpdateRepoRate")]
        [HttpPut]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateRepoRate([FromBody] ApplicationRepoRateDto rateDto)
        {
            if (rateDto == null || rateDto.ID <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid repo rate data or ID provided." });
            }

            var response = await _applicationsService.UpdateRepoRateAsync(rateDto);
            return Ok(response);
        }

        [Route("/DeactivateRepoRate/{id}")]
        [HttpPut]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DeactivateRepoRate(long id)
        {
            if (id <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid ID provided." });
            }

            var response = await _applicationsService.DeactivateRepoRateAsync(id);
            return Ok(response);
        }

        [Route("/UpdatePreApprovalSurplus/{applicationId:int}/{income}")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdatePreApprovalSurplus(int applicationId, decimal income)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID provided." });
            }

            var response = await _applicationsService.UpdatePreApprovalSurplusAsync(applicationId, income);

            // Return Ok with the response object, client will check response.Success
            return Ok(response);
        }

        [Route("/UpdatePreApproveSurplusDirect")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdatePreApproveSurplusDirect([FromQuery] int applicationId, [FromQuery] decimal amount)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.UpdatePreApproveSurplusDirectAsync(applicationId, amount);
            return Ok(response);
        }

        [Route("/GetInterestRate")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<decimal>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<decimal>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetInterestRate([FromQuery] string dlrType, [FromQuery] decimal nettIncome, string ApplicationID)
        {
            if (string.IsNullOrEmpty(dlrType))
            {
                return BadRequest(new ServiceResponse<decimal> { Success = false, Message = "Dlr_Type is required." });
            }

            var response = await _applicationsService.GetInterestRateAsync(dlrType, nettIncome, ApplicationID);

            // Return OK (200) with the response object, 
            // the client can check response.Success to see if the calculation worked.
            return Ok(response);
        }

        [Route("/GetExperianInstallment")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<decimal>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<decimal>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetExperianInstallment( string ApplicationID)
        {
            if (string.IsNullOrEmpty(ApplicationID))
            {
                return BadRequest(new ServiceResponse<decimal> { Success = false, Message = "ApplicationID is required." });
            }

            var response = await _applicationsService.GetExperianInstallments( ApplicationID);

            // Return OK (200) with the response object, 
            // the client can check response.Success to see if the calculation worked.
            return Ok(response);
        }

        [Route("/UpdateApplicationEmploymentAsync")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationEmploymentAsync(AdditionalInfoFormDto applicationDetails)
        {
            if (applicationDetails == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.UpdateApplicationEmploymentAsync(applicationDetails);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/UpdateApplicationClientAsync")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationClientAsync(AdditionalInfoFormDto applicationDetails)
        {
            if (applicationDetails == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.UpdateApplicationClientAsync(applicationDetails);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/GetVettingReport")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<List<AffordabilityReportDto>>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetVettingReport([FromQuery] string applicationId)
        {
            

            var response = await _applicationsService.GetVettingReport(applicationId);

            // Return 200 OK regardless of success/fail, as the ServiceResponse handles the status internally.
            // This is a common pattern when using a unified ServiceResponse wrapper.
            return Ok(response);
        }

        [Route("/UpdateApplicationSignature")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationSignature(Signature applicationDetails)
        {
            if (applicationDetails == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.PostSignature(applicationDetails);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/GetInProgressApplications")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<ApplicationGridDto>))]
        public async Task<IActionResult> GetInProgressApplications(string userId)
        {
            var result = await _applicationsService.GetInProgressApplicationsAsync(userId);

            if (result == null || !result.Any())
            {
                // Return empty list instead of 404 to keep grid happy
                return Ok(new List<ApplicationGridDto>());
            }

            return Ok(result);
        }

        [Route("/GetInProgressApplicationsPreviousMonth")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<ApplicationGridDto>))]
        public async Task<IActionResult> GetInProgressApplicationsPreviousMonth(string userId, [FromQuery] string? monthEnd = null)
        {
            var result = await _applicationsService.GetInProgressApplicationsPreviousMonthAsync(userId, monthEnd);

            if (result == null || !result.Any())
            {
                // Return empty list instead of 404 to keep grid happy
                return Ok(new List<ApplicationGridDto>());
            }

            return Ok(result);
        }

        [Route("/GetPreviousMonthEnds")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<string>))]
        public async Task<IActionResult> GetPreviousMonthEnds()
        {
            var result = await _applicationsService.GetPreviousMonthEndsAsync();
            return Ok(result ?? new List<string>());
        }

        [Route("/GetAllExpensys")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<ApplicationGridDto>))]
        public async Task<IActionResult> GetAllExpensys(string ApplitcationID)
        {
            var result = await _applicationsService.GetAllExperianExpensysAsync(ApplitcationID);

            return Ok(result);
        }

        [Route("/DeclineOvercommitted")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ServiceResponse<DeclineOvercommittedResultDto>))]
        public async Task<IActionResult> DeclineOvercommitted()
        {
            var result = await _applicationsService.DeclineOvercommittedApplicationsAsync();
            return Ok(result);
        }

        [Route("/GetCreditScore")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<ApplicationGridDto>))]
        public async Task<IActionResult> GetCreditScore(string ApplitcationID)
        {
            var result = await _applicationsService.GetCreditScoreAsync(ApplitcationID);

            return Ok(result);
        }

        [Route("/GetHeroHubApplications")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<HeroHubApplicationGridDto>))]
        public async Task<IActionResult> GetHeroHubApplications(string userId)
        {
            var result = await _applicationsService.GetHeroHubApplicationsAsync(userId);
            return Ok(result ?? new List<HeroHubApplicationGridDto>());
        }

        [Route("/GetHeroHubVettingStats")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(HeroHubVettingStatsDto))]
        public async Task<IActionResult> GetHeroHubVettingStats(string userId)
        {
            var result = await _applicationsService.GetHeroHubVettingStatsAsync(userId);
            return Ok(result);
        }

        [Route("/GetReassignableApplications")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<HeroHubApplicationGridDto>))]
        public async Task<IActionResult> GetReassignableApplications(string userId)
        {
            var result = await _applicationsService.GetReassignableApplicationsAsync(userId);
            return Ok(result ?? new List<HeroHubApplicationGridDto>());
        }

        [Route("/GetHeroHubApplicationsbyApplication")]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<HeroHubApplicationGridDto>))]
        public async Task<IActionResult> GetHeroHubApplicationsbyApplication(string ApplicationID)
        {
            var result = await _applicationsService.GetHeroHubApplicationsByApplicationAsync(ApplicationID);
            return Ok(result ?? new List<HeroHubApplicationGridDto>());
        }

        [Route("/GetMaxLoanAmount")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<decimal>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<decimal>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetMaxLoanAmount([FromQuery] int score)
        {
            // Basic validation
            if (score < 0)
            {
                return BadRequest(new ServiceResponse<decimal> { Success = false, Message = "Score cannot be negative." });
            }

            var response = await _applicationsService.GetMaxLoanAmountAsync(score);

            return Ok(response);
        }

        [Route("/GetApplicantCreditScore")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<int>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<int>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetApplicantCreditScore(string ApplicationID)
        {
            if (string.IsNullOrEmpty(ApplicationID))
            {
                return BadRequest(new ServiceResponse<decimal> { Success = false, Message = "Score cannot be negative." });
            }

            var response = await _applicationsService.GetApplicationScore(ApplicationID);

            return Ok(response);
        }

        [Route("/SubmitFullApplication")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<int>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<int>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> SubmitFullApplication([FromBody] SubmitApplicationRequestDto request)
        {
            if (request == null || request.ApplicationData == null)
            {
                return BadRequest(new ServiceResponse<int> { Success = false, Message = "Invalid data." });
            }

            string lockKey = $"lock_{request.UserID}_{request.ApplicationData.IDNo}";

            if (_cache.TryGetValue(lockKey, out _))
            {
                return Ok(new ServiceResponse<int>
                {
                    Success = false,
                    Message = "Request is already being processed. Please wait."
                });
            }

            // Set a "Lock" in memory for 30 seconds
            _cache.Set(lockKey, true, TimeSpan.FromSeconds(30));

            // Call the new monolithic service method
            var response = await _applicationsService.ProcessApplicationWorkflowAsync(request);

            if (!response.Success)
            {
                // You might want to return OK with success=false so the UI can show the specific rule failure message
                return Ok(response);
            }

            return Ok(response);
        }

        [Route("/CancelApplication")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CancelApplication(int applicationId, string reason, string? category = null, string? userId = null)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.CancelApplicationAsync(applicationId, reason, category, userId);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("/DeclineApplication")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DeclineApplication(int applicationId, string reason, string? category = null, string? secondaryReason = null, string? userId = null, string? declineBy = null)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.DeclineApplicationAsync(applicationId, reason, category, secondaryReason, userId, declineBy);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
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

        [Route("/GetExportCsv")]
        [HttpGet]
        public async Task<IActionResult> GetExportCsv(Guid Token)
        {
            if (Token == Guid.Empty || Token.ToString() != "6c4297bf-c550-4d24-aca8-5085728bb3cf") 
            {
                return Unauthorized();
            }

            try
            {
                var fileContent = await _applicationsService.GetApplicationExportCsvAsync();
                string fileName = $"Export_Applications_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                // Return as a file download
                return File(fileContent, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Success = false, Message = ex.Message });
            }
        }

        [Route("/GetExportCsvLegacy")]
        [HttpGet]
        public async Task<IActionResult> GetExportCsvLegacy(Guid Token)
        {
            if (Token == Guid.Empty || Token.ToString() != "6c4297bf-c550-4d24-aca8-5085728bb3cf") 
            {
                return Unauthorized();
            }

            try
            {
                var fileContent = await _applicationsService.GetApplicationExportCsvLegacyAsync();
                string fileName = $"Export_Applications_Legacy_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                // Return as a file download
                return File(fileContent, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Success = false, Message = ex.Message });
            }
        }

        [Route("/PostApplicationNotification")]
        [HttpPost]
        public async Task<IActionResult> PostApplicationNotification(string ApplicationID, string TemplateName, string CellNo, bool Button, string Par1, string? Par2, string? Par3, string? Par4)
        {
            //if (applicationDetails == null)
            //{
            //    return BadRequest();
            //}

            var success = await _applicationsService.SendApplicationNotification(ApplicationID, TemplateName, CellNo, Button, Par1, Par2, Par3, Par4);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/PostApplicationNotificationConsultant")]
        [HttpPost]
        public async Task<IActionResult> PostApplicationNotificationConsultant(string ApplicationID, string TemplateName, string CellNo, bool Button, string Par1, string? Par2, string? Par3, string? Par4)
        {
            //if (applicationDetails == null)
            //{
            //    return BadRequest();
            //}

            var success = await _applicationsService.SendApplicationNotificationConsultent(ApplicationID, TemplateName, CellNo, Button, Par1, Par2, Par3, Par4);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/UpdateCustomerConfirmationFinals")]
        [HttpPost]
        public async Task<IActionResult> UpdateCustomerConfirmationFinals(AdditionalInfoFormDto applicationDetails)
        {
            var success = await _applicationsService.UpdateCustomerConfirmationFinalsAsync(applicationDetails);
            return success.Success ? Ok(success) : BadRequest(success);
        }

        [Route("/RequestNewCreditReport")]
        [HttpPost]
        public async Task<ActionResult> RequestNewCreditReport(string ApplicationID, [FromQuery] string? userId = null)
        {
            var response = await _applicationsService.RequestNewCreditReport(ApplicationID, userId);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
           

        }

        [Route("/ReinstateApplication")]
        [HttpPost]
        public async Task<IActionResult> ReinstateApplication(int applicationId, decimal additionalIncome, string notes, string? userId = null)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.ReinstateApplicationAsync(applicationId, additionalIncome, notes, userId);
            return Ok(response);
        }

        [Route("/AutomateReinstateApplication")]
        [HttpPost]
        public async Task<IActionResult> AutomateReinstateApplication(int applicationId, decimal additionalIncome, string notes, string? userId = null)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.AutomateReinstateApplicationAsync(applicationId, additionalIncome, notes, userId);
            return Ok(response);
        }

        [Route("/UpdateApplicationReInstate")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationReInstate(AdditionalInfoFormDto applicationDetails)
        {
            if (applicationDetails == null)
            {
                return BadRequest();
            }

            var success = await _applicationsService.UpdateReinstateApplicationAsync(applicationDetails);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/UpdateApplicationDealercode")]
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationDealercode([FromBody] ReassignApplicationDto dto)
        {
            if (dto == null)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid reassignment data." });
            }

            var success = await _applicationsService.ChangeDealerCodeAsync(dto.ApplicationID, dto.NewDealerCode);

            if (success.Success == false)
            {
                return BadRequest(success); // Or some other appropriate status code
            }

            return Ok(success);
        }

        [Route("/SubmitRegistrationRequest")]
        [HttpPost]
        public async Task<IActionResult> SubmitRegistrationRequest([FromBody] NewUserProfileDto request)
        {
            if (request == null)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid request data." });
            }

            var result = await _applicationsService.SubmitRegistrationRequestAsync(request);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        [Route("/ResetSignatures")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ResetSignatures(int applicationId)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.ResetApplicationSignaturesAsync(applicationId);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("/IncludeSpouse")]
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> IncludeSpouse(int applicationId)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.IncludeSpouseAsync(applicationId);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [Route("/IsRepeatCustomer/{applicationId}")]
        [HttpGet]
        [ProducesResponseType(typeof(ServiceResponse<bool>), StatusCodes.Status200OK)]
        public async Task<IActionResult> IsRepeatCustomer(int applicationId)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid Application ID." });
            }

            var response = await _applicationsService.IsRepeatCustomerAsync(applicationId);
            return Ok(response);
        }

        [Route("/CheckDataCaptured/{applicationId}")]
        [HttpGet]
        public async Task<IActionResult> CheckDataCaptured(string applicationId)
        {
            await _applicationsService.CheckAndSetDataCapturedAsync(applicationId);
            return Ok();
        }

        [Route("/PostLoanAgreementAudit")]
        [HttpPost]
        public async Task<IActionResult> PostLoanAgreementAudit([FromBody] LoanAgreementAuditDto auditDto)
        {
            if (auditDto == null || auditDto.ApplicationId <= 0)
            {
                return BadRequest(new ServiceResponse<bool> { Success = false, Message = "Invalid audit data provided." });
            }

            var response = await _applicationsService.PostLoanAgreementAuditAsync(auditDto);

            return Ok(response);
        }

        [Route("/GetLoanAgreementAudits/{applicationId}")]
        [HttpGet]
        public async Task<IActionResult> GetLoanAgreementAudits(int applicationId)
        {
            if (applicationId <= 0)
            {
                return BadRequest(new ServiceResponse<List<LoanAgreementAuditDto>> { Success = false, Message = "Invalid application ID." });
            }

            var response = await _applicationsService.GetLoanAgreementAuditsAsync(applicationId);
            return Ok(response);
        }

        [Route("/ProcessAllInProgressApplications")]
        [HttpPost]
        public async Task<IActionResult> ProcessAllInProgressApplications()
        {
            var result = await _applicationsService.ProcessAllInProgressApplicationsAsync();
            return Ok(result);
        }

        [Route("/GetApplicationsHistory")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ApplicationHistoryDto>>> GetApplicationsHistory()
        {
            var result = await _applicationsService.GetApplicationsHistoryAsync();
            return Ok(result);
        }

        [Route("/GetStaffLoanApplications")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ApplicationGridDto>>> GetStaffLoanApplications()
        {
            var result = await _applicationsService.GetStaffLoanApplicationsAsync();
            return Ok(result);
        }

        [Route("/SaveStaffLoanAffordabilityReport")]
        [HttpPost]
        public async Task<IActionResult> SaveStaffLoanAffordabilityReport([FromBody] AffordabilityReportDto reportDto)
        {
            var response = await _applicationsService.SaveStaffLoanAffordabilityReportAsync(reportDto);
            return Ok(response);
        }

        [Route("/SubmitStaffLoanApplication")]
        [HttpPost]
        public async Task<IActionResult> SubmitStaffLoanApplication([FromBody] SubmitApplicationRequestDto request)
        {
            var response = await _applicationsService.ProcessStaffLoanWorkflowAsync(request);
            return Ok(response);
        }
    }
}
