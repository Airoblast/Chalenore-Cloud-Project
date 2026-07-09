using DataBase;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

namespace SMSWizardREST.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class DeliveryReportController : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> Get(
            [FromQuery] string? FN, 
            [FromQuery] string? TN, 
            [FromQuery] int? SC, 
            [FromQuery] string? ST, 
            [FromQuery] string? RF, 
            [FromQuery] string? TS)
        {
            clsDatabase _db = new clsDatabase();
            _db.WriteToEventLogREST($"DeliveryReport callback received: FN={FN}, TN={TN}, SC={SC}, ST={ST}, RF={RF}, TS={TS}");

            if (string.IsNullOrEmpty(RF))
            {
                return BadRequest("Reference number (RF) is required.");
            }

            try
            {
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    // Check if the record already exists in SendLog
                    string checkSql = "SELECT COUNT(1) FROM SendLog WHERE [Key] = @Key";
                    int count = 0;
                    using (SqlCommand checkCmd = new SqlCommand(checkSql, connection))
                    {
                        checkCmd.Parameters.Add("@Key", SqlDbType.NVarChar).Value = RF;
                        count = (int)(await checkCmd.ExecuteScalarAsync() ?? 0);
                    }

                    if (count > 0)
                    {
                        // Update existing record
                        string updateSql = @"
                            UPDATE SendLog
                            SET timedelivered = @TimeDel,
                                statusdescription = @Status
                            WHERE [Key] = @Key";

                        using (SqlCommand updateCmd = new SqlCommand(updateSql, connection))
                        {
                            updateCmd.Parameters.Add("@Key", SqlDbType.NVarChar).Value = RF;
                            updateCmd.Parameters.Add("@TimeDel", SqlDbType.NVarChar).Value = (object?)TS ?? DBNull.Value;
                            updateCmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = (object?)ST ?? DBNull.Value;
                            await updateCmd.ExecuteNonQueryAsync();
                        }
                    }
                    else
                    {
                        // Insert new record
                        string insertSql = @"
                            INSERT INTO SendLog ([Key], tonumber, message, timesent, timedelivered, statusdescription)
                            VALUES (@Key, @ToNo, @Msg, @TimeSend, @TimeDel, @Status)";

                        using (SqlCommand insertCmd = new SqlCommand(insertSql, connection))
                        {
                            insertCmd.Parameters.Add("@Key", SqlDbType.NVarChar).Value = RF;
                            insertCmd.Parameters.Add("@ToNo", SqlDbType.NVarChar).Value = (object?)FN ?? DBNull.Value;
                            insertCmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = $"Delivery Callback received (SC={SC})";
                            insertCmd.Parameters.Add("@TimeSend", SqlDbType.NVarChar).Value = (object?)TS ?? DBNull.Value;
                            insertCmd.Parameters.Add("@TimeDel", SqlDbType.NVarChar).Value = (object?)TS ?? DBNull.Value;
                            insertCmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = (object?)ST ?? DBNull.Value;
                            await insertCmd.ExecuteNonQueryAsync();
                        }
                    }
                }

                SharedModels.Classes.SystemEventLogger.Log(
                    "SMS_DLR",
                    "SMS Delivery Receipt",
                    "SMSWizardREST",
                    details: $"{{\"ref\":\"{RF}\",\"to\":\"{TN}\",\"status\":\"{ST}\",\"statusCode\":{SC?.ToString() ?? "null"}}}",
                    ipAddress: HttpContext?.Connection?.RemoteIpAddress?.ToString(),
                    cellNo: FN ?? TN);

                return Ok("Delivery report saved successfully.");
            }
            catch (Exception ex)
            {
                _db.WriteToEventLogREST($"Error saving delivery report: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
