using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SMSWizardREST.Controllers
{
    /// <summary>
    /// Read-only diagnostics for the SystemEvents audit logger.
    /// GET /SystemEventsDiag            -> logger state (also proves the new build is deployed)
    /// GET /SystemEventsDiag?fire=test  -> queues one DIAG_TEST event, then re-check state / the table
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class SystemEventsDiagController : ControllerBase
    {
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Get(string? fire = null)
        {
            if (fire == "test")
            {
                SharedModels.Classes.SystemEventLogger.Log(
                    "DIAG_TEST",
                    "Diagnostics Test Event",
                    "SMSWizardREST",
                    details: "{\"source\":\"SystemEventsDiagController\",\"utc\":\"" + DateTime.UtcNow.ToString("o") + "\"}");
            }

            return Ok(new
            {
                deployedLoggerPresent = true,
                enabled = SharedModels.Classes.SystemEventLogger.Enabled,
                successCount = SharedModels.Classes.SystemEventLogger.SuccessCount,
                failureCount = SharedModels.Classes.SystemEventLogger.FailureCount,
                lastError = SharedModels.Classes.SystemEventLogger.LastError,
                hint = fire == "test"
                    ? "Test event queued (fire-and-forget). Refresh without ?fire=test in a few seconds: successCount should increase by 1, or lastError will show why not."
                    : "Add ?fire=test to queue a test event."
            });
        }
    }
}
