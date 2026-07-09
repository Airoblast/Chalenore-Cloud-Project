using HeroHubRest.Interfaces.Amplifin;
using HeroHubRest.Interfaces.Gemini;
using HeroHubRest.Classes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO.Amplifin;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Data.SqlClient;
using Newtonsoft.Json;

namespace HeroHubRest.Controllers.Amplifin
{
    [Route("[controller]")]
    [ApiController]
    public class AmplifinController : ControllerBase
    {
        private readonly IAmplifinService _amplifinService;
        private readonly IGeminiExtractor _geminiExtractor;

        public AmplifinController(IAmplifinService amplifinService, IGeminiExtractor geminiExtractor)
        {
            _amplifinService = amplifinService;
            _geminiExtractor = geminiExtractor;
        }

        [HttpPost("GetOpenSession")]
        public async Task<IActionResult> GetSessionGuidAsync()
        {
            var result = await _amplifinService.GetGuidAsync();
            return Ok(result);
        }

        [HttpPost("InitiateDebiCheck/{applicationId}")]
        public async Task<IActionResult> InitiateDebiCheck(long applicationId, string mode, string userID)
        {
            var result = await _amplifinService.InitiateDebiCheckProcess(applicationId, mode, userID);
            return Ok(result);
        }

        [HttpGet("GetDebiCheckStatus/{applicationId}")]
        public async Task<IActionResult> GetStatus(long applicationId)
        {
            var result = await _amplifinService.GetDebiCheckStatus(applicationId);
            return Ok(result);
        }

        [HttpPost("PollReplies")]
        public async Task<IActionResult> PollReplies()
        {
            var result = await _amplifinService.CheckForRepliesAsync();
            return Ok(result);
        }

        [HttpPost("process-manual-log")]
        public async Task<IActionResult> ProcessManualLog([FromBody] dynamic rawLog)
        {
            // We use dynamic or JObject to capture the full raw JSON sent in the body
            string jsonString = Convert.ToString(rawLog);

            var result = await _amplifinService.ProcessManualJsonReplyAsync(jsonString);

            if (result.Success)
                return Ok(result);

            return BadRequest(result);
        }

        [HttpGet("GetClientData/{applicationId}")]
        public async Task<IActionResult> GetClientData(long applicationId)
        {
            var result = await _amplifinService.GetApplicationDataForAmplifinAsync(applicationId);
            if (!result.Success) return NotFound(result);
            return Ok(result);
        }

        [HttpPost("UpdateClientData")]
        public async Task<IActionResult> UpdateClientData([FromBody] AmplifinApplicationEditDto appData)
        {
            var result = await _amplifinService.UpdateApplicationAndSyncClientAsync(appData);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("SyncInstalments/{recordId}")]
        public async Task<IActionResult> SyncInstalments(string recordId)
        {
            if (string.IsNullOrEmpty(recordId))
                return BadRequest("Record ID is required");

            var result = await _amplifinService.SyncInstalmentsForMandateAsync(recordId);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("SyncMandateDetails/{recordId}")]
        public async Task<IActionResult> SyncMandateDetails(string recordId)
        {
            if (string.IsNullOrEmpty(recordId))
                return BadRequest("Record ID is required");

            var result = await _amplifinService.SyncMandateDetailsAsync(recordId);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("SyncAllMandates")]
        public async Task<IActionResult> SyncAllMandates()
        {
            // This may take a while depending on volume, consider using a background job in production
            var result = await _amplifinService.SyncAllMandatesAsync();

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("SyncAllInstallments")]
        public async Task<IActionResult> SyncAllInstallments()
        {
            // This may take a while depending on volume, consider using a background job in production
            var result = await _amplifinService.GetAllInstallmentsAsync();

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("GetMandates")]
        public async Task<IActionResult> GetMandates()
        {
            var result = await _amplifinService.GetMandatesAsync();
            return Ok(result);
        }

        [HttpGet("GetInstallments/{recordId}")]
        public async Task<IActionResult> GetInstallments(string recordId)
        {
            if (string.IsNullOrEmpty(recordId)) return BadRequest("Record ID required");

            var result = await _amplifinService.GetInstallmentsAsync(recordId);
            return Ok(result);
        }

        [HttpGet("GetAllTrackingManifests")]
        public async Task<IActionResult> GetAllTrackingManifests()
        {
            var result = await _amplifinService.GetAllTrackingManifestsAsync();

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("GetIncompleteInstallments")]
        public async Task<IActionResult> GetIncompleteInstallments()
        {
            var result = await _amplifinService.GetIncompleteInstallmentsAsync();

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("PostCheckandsendIncomplete")]
        public async Task<IActionResult> PostCheckandsendIncomplete(string RecordID)
        {
            var result = await _amplifinService.CheckandsendIncomplete(RecordID);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("PostSavetoDB")]
        public async Task<IActionResult> PostSavetoDB([FromBody] Amplifinresult req, long applicationId)
        {
            var result = await _amplifinService.SaveToDB(req, applicationId);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }
        [HttpPost("AddManualManifest/{applicationId}")]
        public async Task<IActionResult> AddManualManifest([FromBody] Amplifinresult req, long applicationId, string userID = null)
        {
            var result = await _amplifinService.AddManualManifestAsync(req, applicationId, userID);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("SyncAllEmployers")]
        public async Task<IActionResult> SyncAllEmployers()
        {
            var result = await _amplifinService.SyncAllEmployersAsync();

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("GetLocalEmployers")]
        public async Task<IActionResult> GetLocalEmployers()
        {
            var result = await _amplifinService.GetLocalEmployersAsync();

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("UploadSignedMandate/{applicationId}/{recordId}")]
        public async Task<IActionResult> UploadSignedMandate(long applicationId, string recordId)
        {
            var result = await _amplifinService.UploadSignedMandateAsync(applicationId, recordId);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpGet("GetNextAuthNo")]
        public async Task<IActionResult> GetNextAuthNo()
        {
            var result = await _amplifinService.GetNextAuthNoAsync();
            return Ok(result);
        }

        [HttpPost("CancelMandate/{applicationId}/{recordId}")]
        public async Task<IActionResult> CancelMandate(long applicationId, string recordId, string? userId = null)
        {
            var result = await _amplifinService.CancelMandateAsync(applicationId, recordId, userId);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("RetryPendingCancellations")]
        public async Task<IActionResult> RetryPendingCancellations()
        {
            var result = await _amplifinService.RetryPendingCancellationsAsync();
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("SuspendInstalment/{recordId}/{instNum}")]
        public async Task<IActionResult> SuspendInstalment(string recordId, string instNum)
        {
            var result = await _amplifinService.SuspendInstalmentAsync(recordId, instNum);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("AddInstalment")]
        public async Task<IActionResult> AddInstalment(string recordId, string clientNo, string actionDt, string instAmtCents, string trackCd)
        {
            var result = await _amplifinService.AddInstalmentAsync(recordId, clientNo, actionDt, instAmtCents, trackCd);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("ReactivateInstalment/{recordId}/{instNum}")]
        public async Task<IActionResult> ReactivateInstalment(string recordId, string instNum, string newActionDt)
        {
            var result = await _amplifinService.ReactivateInstalmentAsync(recordId, instNum, newActionDt);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("update-tracking-from-file")]
        public async Task<IActionResult> UpdateTrackingFromFile(IFormFile file, [FromQuery] string currentTrackingCode = "03", [FromQuery] string newTrackingCode = "15")
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No file uploaded.");
            }

            var extension = Path.GetExtension(file.FileName).ToLower();
            List<ExtractedInstalment> instalments = new List<ExtractedInstalment>();

            string targetCode = newTrackingCode?.Trim().PadLeft(2, '0');
            string currentCode = currentTrackingCode?.Trim().PadLeft(2, '0');

            var validCodes = new HashSet<string> { "01", "02", "03", "04", "05", "06", "07", "12", "13", "14", "15", "16", "17", "18" };
            if (!validCodes.Contains(targetCode))
            {
                return BadRequest("Invalid target tracking code.");
            }
            if (!validCodes.Contains(currentCode))
            {
                return BadRequest("Invalid current tracking code.");
            }

            try
            {
                if (extension == ".xlsx" || extension == ".xls")
                {
                    using (var stream = file.OpenReadStream())
                    {
                        instalments = ParseExcelFile(stream);
                    }
                }
                else if (extension == ".csv" || extension == ".txt")
                {
                    using (var stream = file.OpenReadStream())
                    {
                        instalments = ParseCsvFile(stream);
                    }
                }
                else if (extension == ".png" || extension == ".jpg" || extension == ".jpeg" || extension == ".pdf")
                {
                    // Ensure our Gemini prompt exists in the database
                    await EnsurePromptExistsAsync();

                    using (var stream = file.OpenReadStream())
                    {
                        // Use Gemini to extract the tracking data
                        string jsonResult = await _geminiExtractor.ExtractDataFromStream(
                            stream, 
                            file.ContentType, 
                            "AmplifinTrackingExcelExtract", 
                            "0", 
                            "0"
                        );

                        if (!string.IsNullOrEmpty(jsonResult))
                        {
                            var parsed = JsonConvert.DeserializeObject<ExtractedInstalmentList>(jsonResult);
                            if (parsed?.instalments != null)
                            {
                                instalments = parsed.instalments;
                            }
                        }
                    }
                }
                else
                {
                    return BadRequest($"Unsupported file type: {extension}. Allowed types are: Excel (.xlsx, .xls), CSV, Images (.png, .jpg, .jpeg) or PDF.");
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error parsing file: {ex.Message}");
            }

            if (instalments == null || instalments.Count == 0)
            {
                return BadRequest("No valid instalment records could be extracted from the file.");
            }

            var uniqueRecordIds = instalments
                .Select(i => i.record_id?.Trim())
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct()
                .ToList();

            var results = new List<TrackingUpdateResult>();
            var resultsLock = new object();
            int successfulUpdates = 0;
            int failedUpdates = 0;

            var db = HttpContext.RequestServices.GetRequiredService<clsDatabase>();
            string connectionString = db.ConnectionString();

            var semaphore = new SemaphoreSlim(10); // Process up to 10 mandates concurrently
            var tasks = uniqueRecordIds.Select(async recordId =>
            {
                await semaphore.WaitAsync();
                try
                {
                    // 1. Get all instalments for this mandate
                    var localInstalments = new List<dynamic>();
                    using (var conn = new SqlConnection(connectionString))
                    {
                        await conn.OpenAsync();
                        string sql = "SELECT InstalmentNumber, TrackingCode, Status FROM Amplifin_Instalments WHERE RecordID = @RecordID";
                        using (var cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@RecordID", recordId);
                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    localInstalments.Add(new {
                                        InstalmentNumber = reader["InstalmentNumber"].ToString(),
                                        TrackingCode = reader["TrackingCode"]?.ToString() ?? "",
                                        Status = reader["Status"]?.ToString() ?? ""
                                    });
                                }
                            }
                        }
                    }

                    // 2. If no instalments found, sync from Amplifin first
                    if (localInstalments.Count == 0)
                    {
                        await _amplifinService.SyncInstalmentsForMandateAsync(recordId);

                        using (var conn = new SqlConnection(connectionString))
                        {
                            await conn.OpenAsync();
                            string sql = "SELECT InstalmentNumber, TrackingCode, Status FROM Amplifin_Instalments WHERE RecordID = @RecordID";
                            using (var cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.AddWithValue("@RecordID", recordId);
                                using (var reader = await cmd.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        localInstalments.Add(new {
                                            InstalmentNumber = reader["InstalmentNumber"].ToString(),
                                            TrackingCode = reader["TrackingCode"]?.ToString() ?? "",
                                            Status = reader["Status"]?.ToString() ?? ""
                                        });
                                    }
                                }
                            }
                        }
                    }

                    if (localInstalments.Count == 0)
                    {
                        lock (resultsLock)
                        {
                            results.Add(new TrackingUpdateResult
                            {
                                record_id = recordId,
                                instalment_number = "All",
                                original_tracking = "Unknown",
                                success = false,
                                message = "No instalments found in local DB or synced from Amplifin API."
                            });
                            failedUpdates++;
                        }
                        return;
                    }

                    // 3. Process each instalment that has tracking code matching currentCode
                    int updatedForThisMandate = 0;
                    int skippedAlreadyUpdated = 0;
                    int ignoredOtherTracking = 0;
                    var mandateResults = new List<TrackingUpdateResult>();

                    foreach (var localInst in localInstalments)
                    {
                        string instNum = localInst.InstalmentNumber;
                        string tracking = localInst.TrackingCode?.Trim();

                        string localTrackingCode = GetTrackingCodeFromText(tracking);
                        bool isCurrentTrack = localTrackingCode == currentCode;
                        bool isAlreadyTarget = localTrackingCode == targetCode;

                        if (isAlreadyTarget)
                        {
                            skippedAlreadyUpdated++;
                            mandateResults.Add(new TrackingUpdateResult
                            {
                                record_id = recordId,
                                instalment_number = instNum,
                                original_tracking = tracking,
                                success = true,
                                message = $"Instalment {instNum} tracking is already {targetCode}."
                            });
                        }
                        else if (isCurrentTrack)
                        {
                            var updateRes = await _amplifinService.UpdateTrackingCodeAsync(recordId, instNum, targetCode);
                            if (updateRes.Success)
                            {
                                updatedForThisMandate++;
                                mandateResults.Add(new TrackingUpdateResult
                                {
                                    record_id = recordId,
                                    instalment_number = instNum,
                                    original_tracking = tracking,
                                    success = true,
                                    message = $"Updated tracking from {currentCode} to {targetCode} successfully."
                                });
                            }
                            else
                            {
                                mandateResults.Add(new TrackingUpdateResult
                                {
                                    record_id = recordId,
                                    instalment_number = instNum,
                                    original_tracking = tracking,
                                    success = false,
                                    message = $"Amplifin update failed: {updateRes.Message}"
                                });
                            }
                        }
                        else
                        {
                            ignoredOtherTracking++;
                            mandateResults.Add(new TrackingUpdateResult
                            {
                                record_id = recordId,
                                instalment_number = instNum,
                                original_tracking = tracking,
                                success = false,
                                message = $"Ignored: Instalment {instNum} tracking is {tracking} (resolved to {localTrackingCode}), not {currentCode}."
                            });
                        }
                    }

                    lock (resultsLock)
                    {
                        results.AddRange(mandateResults);
                        if (updatedForThisMandate > 0)
                        {
                            successfulUpdates++;
                        }
                        else if (skippedAlreadyUpdated > 0 && ignoredOtherTracking == 0)
                        {
                            successfulUpdates++;
                        }
                        else
                        {
                            failedUpdates++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    lock (resultsLock)
                    {
                        results.Add(new TrackingUpdateResult
                        {
                            record_id = recordId,
                            instalment_number = "All",
                            original_tracking = "Unknown",
                            success = false,
                            message = $"Error processing mandate: {ex.Message}"
                        });
                        failedUpdates++;
                    }
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);

            return Ok(new BulkTrackingUpdateResponse
            {
                total_processed = uniqueRecordIds.Count,
                successful_updates = successfulUpdates,
                failed_updates = failedUpdates,
                results = results
            });
        }

        private List<ExtractedInstalment> ParseExcelFile(Stream fileStream)
        {
            var list = new List<ExtractedInstalment>();
            using (var workbook = new ClosedXML.Excel.XLWorkbook(fileStream))
            {
                var worksheet = workbook.Worksheets.FirstOrDefault();
                if (worksheet == null) return list;

                var rows = worksheet.RowsUsed().ToList();
                if (rows.Count <= 1) return list;

                // Find header row (usually row 1)
                var headerRow = rows.First();
                int recordIdCol = -1;
                int instNumCol = -1;
                int trackingCol = -1;

                for (int col = 1; col <= headerRow.LastCellUsed().Address.ColumnNumber; col++)
                {
                    var headerText = headerRow.Cell(col).GetString().Trim().ToLower();
                    if (headerText.Contains("promissory id") || headerText.Contains("promissoryid") || headerText.Contains("record id") || headerText.Contains("recordid") || headerText.Contains("mandate id") || headerText.Contains("mandateid"))
                    {
                        recordIdCol = col;
                    }
                    else if (headerText.Equals("inst.") || headerText.Contains("instalment number") || headerText.Contains("instalment no") || headerText.Contains("instnum") || headerText.Contains("inst_num") || headerText.Contains("instalmentnumber"))
                    {
                        instNumCol = col;
                    }
                    else if (headerText.Contains("track") || headerText.Contains("tracking"))
                    {
                        trackingCol = col;
                    }
                }

                // Fallbacks (matching the user's Excel column order if headers are absent or renamed)
                if (recordIdCol == -1) recordIdCol = 9;  // Column I is 9
                if (instNumCol == -1) instNumCol = 11;  // Column K is 11
                if (trackingCol == -1) trackingCol = 14; // Column N is 14

                // Process data rows
                foreach (var row in rows.Skip(1))
                {
                    var recordId = row.Cell(recordIdCol).GetString()?.Trim();
                    var instNumStr = row.Cell(instNumCol).GetString()?.Trim();
                    var trackingVal = trackingCol != -1 ? row.Cell(trackingCol).GetString()?.Trim() : null;

                    if (!string.IsNullOrEmpty(recordId))
                    {
                        list.Add(new ExtractedInstalment
                        {
                            record_id = recordId,
                            instalment_number = instNumStr,
                            tracking_code = trackingVal
                        });
                    }
                }
            }
            return list;
        }

        private List<ExtractedInstalment> ParseCsvFile(Stream fileStream)
        {
            var list = new List<ExtractedInstalment>();
            using (var reader = new StreamReader(fileStream))
            {
                string? headerLine = reader.ReadLine();
                if (headerLine == null) return list;

                var headers = headerLine.Split(',').Select(h => h.Trim().ToLower()).ToList();
                int recordIdCol = -1;
                int instNumCol = -1;
                int trackingCol = -1;

                for (int i = 0; i < headers.Count; i++)
                {
                    var h = headers[i];
                    if (h.Contains("promissory id") || h.Contains("promissoryid") || h.Contains("record id") || h.Contains("recordid") || h.Contains("mandate id") || h.Contains("mandateid"))
                    {
                        recordIdCol = i;
                    }
                    else if (h.Equals("inst.") || h.Contains("instalment number") || h.Contains("instalment no") || h.Contains("instnum") || h.Contains("inst_num") || h.Contains("instalmentnumber"))
                    {
                        instNumCol = i;
                    }
                    else if (h.Contains("track") || h.Contains("tracking"))
                    {
                        trackingCol = i;
                    }
                }

                if (recordIdCol == -1) recordIdCol = 8;  // Column I is 9 (0-indexed 8)
                if (instNumCol == -1) instNumCol = 10;  // Column K is 11 (0-indexed 10)
                if (trackingCol == -1) trackingCol = 13; // Column N is 14 (0-indexed 13)

                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    var parts = line.Split(',');
                    if (parts.Length > recordIdCol)
                    {
                        var recordId = parts[recordIdCol].Trim();
                        var instNumStr = parts.Length > instNumCol ? parts[instNumCol].Trim() : "";
                        var trackingVal = trackingCol != -1 && parts.Length > trackingCol ? parts[trackingCol].Trim() : "";

                        if (!string.IsNullOrEmpty(recordId))
                        {
                            list.Add(new ExtractedInstalment
                            {
                                record_id = recordId,
                                instalment_number = instNumStr,
                                tracking_code = trackingVal
                            });
                        }
                    }
                }
            }
            return list;
        }

        private async Task EnsurePromptExistsAsync()
        {
            var db = HttpContext.RequestServices.GetRequiredService<clsDatabase>();
            using (var conn = new SqlConnection(db.ConnectionString()))
            {
                await conn.OpenAsync();
                string sql = @"
                    IF NOT EXISTS (SELECT 1 FROM GeminiPrompts WHERE PromptKey = 'AmplifinTrackingExcelExtract')
                    BEGIN
                        INSERT INTO GeminiPrompts (PromptKey, PromptInstruction, JsonSchemaDefinition, Description)
                        VALUES (
                            'AmplifinTrackingExcelExtract',
                            'You are an expert data scraper and analyzer.
Your task is to process an image or document of an Excel spreadsheet containing Amplifin instalment or mandate tracking records.
Please extract all rows and columns into a structured JSON format.

Specifically, for each row, extract:
- record_id (from the Promissory Id or Mandate ID column, e.g. 000952B9E5)
- instalment_number (from the Inst. or Instalment column, e.g. 2)
- tracking_code (from the Track. or Tracking column, e.g. 5 Day)

Only return a minified JSON object matching the schema.',
                            '{""type"": ""object"", ""properties"": {""instalments"": {""type"": ""array"", ""items"": {""type"": ""object"", ""properties"": {""record_id"": {""type"": ""string""}, ""instalment_number"": {""type"": ""string""}, ""tracking_code"": {""type"": ""string""}}, ""required"": [""record_id""]}}}, ""required"": [""instalments""]}',
                            'Extracts Record ID, Instalment Number, and Tracking Code from Amplifin Excel/Image sheets.'
                        );
                    END";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }

        private string GetTrackingCodeFromText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var normalized = text.ToLower().Trim();
            if (normalized.Contains("0 day")) return "12";
            if (normalized.Contains("1 day")) return "13";
            if (normalized.Contains("2 day")) return "01";
            if (normalized.Contains("3 day")) return "14";
            if (normalized.Contains("4 day")) return "02";
            if (normalized.Contains("5 day")) return "03";
            if (normalized.Contains("6 day")) return "04";
            if (normalized.Contains("7 day")) return "15";
            if (normalized.Contains("8 day")) return "05";
            if (normalized.Contains("9 day")) return "06";
            if (normalized.Contains("10 day")) return "07";
            if (normalized.Contains("14 day")) return "16";
            if (normalized.Contains("21 day")) return "17";
            if (normalized.Contains("32 day")) return "18";
            
            // Fallback for numeric tracking codes
            var cleanNum = text.Trim().PadLeft(2, '0');
            if (cleanNum == "01" || cleanNum == "02" || cleanNum == "03" || cleanNum == "04" || cleanNum == "05" || 
                cleanNum == "06" || cleanNum == "07" || cleanNum == "12" || cleanNum == "13" || cleanNum == "14" || 
                cleanNum == "15" || cleanNum == "16" || cleanNum == "17" || cleanNum == "18")
            {
                return cleanNum;
            }
            return "";
        }
    }
}
