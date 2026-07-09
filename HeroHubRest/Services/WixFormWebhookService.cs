using System;
using System.Data;
using System.Data.SqlClient;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces;
using SharedModels.DTO;

namespace HeroHubRest.Services
{
    /// <summary>
    /// Service implementation for managing Wix Form Webhook payloads.
    /// </summary>
    public class WixFormWebhookService : IWixFormWebhookService
    {
        private readonly clsDatabase _db;
        private readonly IApplicationsInterface _applicationsService;

        public WixFormWebhookService(clsDatabase db, IApplicationsInterface applicationsService)
        {
            _db = db;
            _applicationsService = applicationsService;
        }

        /// <summary>
        /// Saves the raw JSON payload and extracted metadata to the database.
        /// </summary>
        public async Task<ServiceResponse<bool>> SaveWixFormSubmissionAsync(JsonNode payload, string formType = "General")
        {
            var response = new ServiceResponse<bool>();
            if (payload == null)
            {
                response.Success = false;
                response.Message = "Payload cannot be null.";
                response.Data = false;
                return response;
            }

            string rawJson = payload.ToString();

            // 1. Log receipt in the server event log
            try
            {
                _db.WriteToEventLog($"Wix Form Webhook Payload: {rawJson}");
            }
            catch (Exception ex)
            {
                // Non-blocking log failure
                Console.WriteLine($"Failed to write to EventLog: {ex.Message}");
            }

            // 2. Extract metadata fields dynamically (supports flat and nested Wix payload structures)
            string? submissionId = null;
            string? formId = null;
            string? formName = null;

            try
            {
                // Try resolving from root, "submission", or "event" -> "submission"
                var submissionNode = payload["submission"] ?? payload["event"]?["submission"] ?? payload;

                if (submissionNode != null)
                {
                    submissionId = submissionNode["submissionId"]?.ToString() ?? submissionNode["id"]?.ToString();
                    formId = submissionNode["formId"]?.ToString();
                    formName = submissionNode["formName"]?.ToString();
                }
            }
            catch (Exception ex)
            {
                // Non-blocking metadata parsing failure
                _db.WriteToEventLog($"Wix Webhook Metadata Parse Warning: {ex.Message}");
            }

            // 3. Persist the raw JSON payload and metadata to the database
            const string sql = @"
                INSERT INTO [dbo].[WixFormSubmissions] 
                    (SubmissionId, FormId, FormName, Payload, ReceivedAt, Processed)
                VALUES 
                    (@SubmissionId, @FormId, @FormName, @Payload, GETDATE(), 0);
                SELECT SCOPE_IDENTITY();";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.Add("@SubmissionId", SqlDbType.NVarChar, 100).Value = (object)submissionId ?? DBNull.Value;
                        command.Parameters.Add("@FormId", SqlDbType.NVarChar, 100).Value = (object)formId ?? DBNull.Value;
                        command.Parameters.Add("@FormName", SqlDbType.NVarChar, 255).Value = (object)formName ?? formType;
                        command.Parameters.Add("@Payload", SqlDbType.NVarChar, -1).Value = rawJson; // -1 represents MAX

                        await connection.OpenAsync();
                        var insertResult = await command.ExecuteScalarAsync();
                        int insertedId = insertResult != null && insertResult != DBNull.Value ? Convert.ToInt32(insertResult) : 0;

                        if (insertedId > 0)
                        {
                            response.Success = true;
                            response.Data = true;
                            response.Message = "Wix Form webhook submission successfully logged to database.";

                            // Run processing asynchronously in the background to avoid blocking webhook response
                            _ = Task.Run(async () =>
                            {
                                try
                                {
                                    if (formType == "Dealer")
                                    {
                                        await SaveDealerSubmissionDetailsAsync(insertedId, rawJson);
                                        return;
                                    }
                                    var requestDto = new SubmitApplicationRequestDto
                                    {
                                        WixPayload = rawJson
                                    };
                                    var workflowResponse = await _applicationsService.ProcessApplicationWorkflowAsync(requestDto);
                                    if (workflowResponse.Success)
                                    {
                                        using (var updateConn = new SqlConnection(_db.ConnectionString()))
                                        {
                                            await updateConn.OpenAsync();
                                            string updateSql = "UPDATE [dbo].[WixFormSubmissions] SET Processed = 1 WHERE Id = @Id";
                                            using (var updateCmd = new SqlCommand(updateSql, updateConn))
                                            {
                                                updateCmd.Parameters.AddWithValue("@Id", insertedId);
                                                await updateCmd.ExecuteNonQueryAsync();
                                            }
                                        }
                                    }
                                    else
                                    {
                                        _db.WriteToEventLog($"Wix processing failed for ID {insertedId}: {workflowResponse.Message}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _db.WriteToEventLog($"Wix processing exception for ID {insertedId}: {ex.Message}");
                                }
                            });
                        }
                        else
                        {
                            response.Success = false;
                            response.Data = false;
                            response.Message = "Wix Form submission was not saved. No rows affected.";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _db.WriteToEventLog($"Wix Webhook Save DB Error: {ex.Message}");
                response.Success = false;
                response.Data = false;
                response.Message = $"An error occurred while saving the submission: {ex.Message}";
            }

            return response;
        }

        /// <summary>
        /// Reprocesses any unprocessed Wix form submissions in the database.
        /// </summary>
        public async Task ProcessUnprocessedWixSubmissionsAsync()
        {
            const string selectSql = "SELECT Id, FormName, Payload FROM [dbo].[WixFormSubmissions] WHERE Processed = 0";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                var submissions = new System.Collections.Generic.List<(int Id, string FormName, string Payload)>();
                using (var cmd = new SqlCommand(selectSql, connection))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            submissions.Add((
                                Convert.ToInt32(reader["Id"]), 
                                reader["FormName"]?.ToString() ?? string.Empty, 
                                reader["Payload"].ToString()
                            ));
                        }
                    }
                }

                foreach (var sub in submissions)
                {
                    try
                    {
                        if (sub.FormName == "Dealer" || sub.FormName == "Partner Enquiry Form")
                        {
                            await SaveDealerSubmissionDetailsAsync(sub.Id, sub.Payload);
                            continue;
                        }

                        var requestDto = new SubmitApplicationRequestDto
                        {
                            WixPayload = sub.Payload
                        };
                        var workflowResponse = await _applicationsService.ProcessApplicationWorkflowAsync(requestDto);
                        if (workflowResponse.Success)
                        {
                            string updateSql = "UPDATE [dbo].[WixFormSubmissions] SET Processed = 1 WHERE Id = @Id";
                            using (var updateCmd = new SqlCommand(updateSql, connection))
                            {
                                updateCmd.Parameters.AddWithValue("@Id", sub.Id);
                                await updateCmd.ExecuteNonQueryAsync();
                            }

                            try
                            {
                                await _applicationsService.SendApplicationNotification(
                                    workflowResponse.Data.ToString(),
                                    "HUB APP quick check approved",
                                    "123",
                                    true,
                                    "1234",
                                    null,
                                    null,
                                    null
                                );
                            }
                            catch (Exception ex)
                            {
                                _db.WriteToEventLog($"Failed to send approval notification for Application ID {workflowResponse.Data} (Wix ID {sub.Id}): {ex.Message}");
                            }
                        }
                        else
                        {
                            string updateSql = "UPDATE [dbo].[WixFormSubmissions] SET Processed = 1, Error = @Error WHERE Id = @Id";
                            using (var updateCmd = new SqlCommand(updateSql, connection))
                            {
                                updateCmd.Parameters.AddWithValue("@Id", sub.Id);
                                updateCmd.Parameters.AddWithValue("@Error", workflowResponse.Message);
                                await updateCmd.ExecuteNonQueryAsync();
                            }
                            try
                            {
                                await _applicationsService.SendApplicationNotification(
                                    workflowResponse.Data.ToString(),
                                    "HUB APP Deal Declined",
                                    "123",
                                    true,
                                    "1234",
                                    null,
                                    null,
                                    null
                                );
                            }
                            catch (Exception ex)
                            {
                                _db.WriteToEventLog($"Failed to send approval notification for Application ID {workflowResponse.Data} (Wix ID {sub.Id}): {ex.Message}");
                            }
                            _db.WriteToEventLog($"Reprocessing failed for Wix ID {sub.Id}: {workflowResponse.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        _db.WriteToEventLog($"Reprocessing exception for Wix ID {sub.Id}: {ex.Message}");
                    }
                }
            }
        }

        private async Task SaveDealerSubmissionDetailsAsync(int wixSubmissionId, string rawJson)
        {
            try
            {
                var payload = JsonNode.Parse(rawJson);
                if (payload == null) return;

                var dataNode = payload["data"] ?? payload;
                string? submissionId = dataNode["submissionId"]?.ToString() ?? payload["submissionId"]?.ToString();
                string? formId = dataNode["formId"]?.ToString() ?? payload["formId"]?.ToString();
                string? formName = dataNode["formName"]?.ToString() ?? payload["formName"]?.ToString();
                string? submissionTimeStr = dataNode["submissionTime"]?.ToString() ?? payload["submissionTime"]?.ToString();
                
                DateTime? submissionTime = null;
                if (DateTime.TryParse(submissionTimeStr, out var parsedTime))
                {
                    submissionTime = parsedTime;
                }

                // Extracted fields
                string? fullName = dataNode["field:full_name"]?.ToString();
                string? companyName = dataNode["field:business_company_name"]?.ToString();
                string? phone = dataNode["field:phone_number"]?.ToString();
                string? email = dataNode["field:email_address"]?.ToString();
                string? interest = dataNode["field:i_am_interested_in"]?.ToString();
                string? message = dataNode["field:message_optional"]?.ToString();

                // Fallback: check submissions array
                var submissionsArray = dataNode["submissions"]?.AsArray();
                if (submissionsArray != null)
                {
                    foreach (var field in submissionsArray)
                    {
                        if (field == null) continue;
                        string? label = field["label"]?.ToString();
                        string? val = field["value"]?.ToString();
                        if (string.IsNullOrEmpty(label) || string.IsNullOrEmpty(val)) continue;

                        if (label.Equals("Full Name", StringComparison.OrdinalIgnoreCase))
                            fullName = val;
                        else if (label.Equals("Business / Company Name", StringComparison.OrdinalIgnoreCase) || label.Equals("Company Name", StringComparison.OrdinalIgnoreCase))
                            companyName = val;
                        else if (label.Equals("Phone Number", StringComparison.OrdinalIgnoreCase) || label.Equals("Phone", StringComparison.OrdinalIgnoreCase))
                            phone = val;
                        else if (label.Equals("Email Address", StringComparison.OrdinalIgnoreCase) || label.Equals("Email", StringComparison.OrdinalIgnoreCase))
                            email = val;
                        else if (label.Equals("I am interested in", StringComparison.OrdinalIgnoreCase) || label.Equals("Interest", StringComparison.OrdinalIgnoreCase))
                            interest = val;
                        else if (label.Equals("Message (Optional)", StringComparison.OrdinalIgnoreCase) || label.Equals("Message", StringComparison.OrdinalIgnoreCase))
                            message = val;
                    }
                }

                // Insert into DealerFormSubmissions
                const string sql = @"
                    INSERT INTO [dbo].[DealerFormSubmissions] 
                        (SubmissionId, FormId, FormName, FullName, CompanyName, Phone, Email, Interest, Message, SubmissionTime, Payload, CreatedAt)
                    VALUES 
                        (@SubmissionId, @FormId, @FormName, @FullName, @CompanyName, @Phone, @Email, @Interest, @Message, @SubmissionTime, @Payload, GETDATE());";

                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@SubmissionId", (object)submissionId ?? DBNull.Value);
                        command.Parameters.AddWithValue("@FormId", (object)formId ?? DBNull.Value);
                        command.Parameters.AddWithValue("@FormName", (object)formName ?? DBNull.Value);
                        command.Parameters.AddWithValue("@FullName", (object)fullName ?? DBNull.Value);
                        command.Parameters.AddWithValue("@CompanyName", (object)companyName ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Phone", (object)phone ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Interest", (object)interest ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Message", (object)message ?? DBNull.Value);
                        command.Parameters.AddWithValue("@SubmissionTime", (object)submissionTime ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Payload", rawJson);

                        await connection.OpenAsync();
                        int rows = await command.ExecuteNonQueryAsync();

                        if (rows > 0)
                        {
                            // Mark processed in WixFormSubmissions
                            string updateSql = "UPDATE [dbo].[WixFormSubmissions] SET Processed = 1 WHERE Id = @Id";
                            using (var updateCmd = new SqlCommand(updateSql, connection))
                            {
                                updateCmd.Parameters.AddWithValue("@Id", wixSubmissionId);
                                await updateCmd.ExecuteNonQueryAsync();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _db.WriteToEventLog($"Error processing Dealer Wix Form: {ex.Message}");
            }
        }
    }
}
