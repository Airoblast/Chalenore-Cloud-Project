using DataBase;
using DevExpress.XtraPrinting.Native;
using DevExpress.XtraReports.UI;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedModels.DTO;
using SMSWizardREST.DTO;
using SMSWizardREST.Interfaces;
using SMSWizardREST.Model;
using System.Data;

namespace SMSWizardREST.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly IReportInterface _ReportService;
        public ReportsController(IReportInterface ReportService)
        {
            _ReportService = ReportService;
        }

        [Route("/GetStatement")]
        [HttpGet]
        public async Task<IActionResult> GetStatement(string BatchID, string AccountId, string ClientID)
        {
            ServiceResponse<bool> _responce = await _ReportService.GenerateStatement(BatchID, AccountId, ClientID);
            if (_responce.Success)
            {
                return Ok(_responce);
            }
            else
            {
                return BadRequest(_responce);
            }
                return Ok();
        }

        // GET api/RemoteSend/logs
        [Route("/Reports/WhatsAppSendLogs")]
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<RemoteSendResult>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetLogs()
        {
            try
            {
                var logs = await _ReportService.GetRemoteSendLogsAsync();
                return Ok(logs);
            }
            catch (Exception ex)
            {
                // Log the exception (use a real logging framework in production)
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving data.", details = ex.Message });
            }
        }

        [HttpGet("/Reports/SMSLogs")]
        [ProducesResponseType(typeof(IEnumerable<SMSLogDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetSMSLogs()
        {
            try
            {
                var logs = await _ReportService.GetSMSLogsAsync();
                return Ok(logs);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving SMS logs.", details = ex.Message });
            }
        }

        [HttpGet("DownloadMonthlyReport")]
        public async Task<IActionResult> DownloadMonthlyReport(string targetYear)
        {
            try
            {
                byte[] fileContents = await _ReportService.GenerateMonthlyApplicationsReportAsync(targetYear);
                string fileName = $"MonthlyApplicationsReport_{targetYear}.xlsx";
                return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while generating the report.", details = ex.Message });
            }
        }
    }
}
