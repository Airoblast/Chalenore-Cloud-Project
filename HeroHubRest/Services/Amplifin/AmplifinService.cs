using Dapper;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Vml.Office;
using Google.Cloud.AIPlatform.V1;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces;
using HeroHubRest.Interfaces.Amplifin;
using HeroHubRest.Interfaces.Experian;
using HeroHubRest.Interfaces.Rules;
using Microsoft.AspNetCore.Components.Authorization;
using System.Data.SqlClient;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Bcpg;
using RestSharp;
using HeroHubRest.Classes;
using SharedModels.DTO;
using SharedModels.DTO.Amplifin;
using SharedModels.DTO.Rules;
using SharedModels.Model;
using SharedModels.Modles;
using System;
using System.Data;
using System.ServiceModel.Channels;
using static Google.Cloud.AIPlatform.V1.FeatureViewDirectWriteResponse.Types;
using static Google.Cloud.AIPlatform.V1.PublisherModel.Types.CallToAction.Types;

namespace HeroHubRest.Services.Amplifin
{
    public class AmplifinService : IAmplifinService
    {
        private readonly string _connectionString;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly AppSettings _settings;
        private readonly RestClient _client;
        private static string _currentSessionGuid = "";
        private static string _org = "";
        private static string _branch = "";
        private static DateTime _sessionExpiry = DateTime.MinValue;
        private readonly IConfiguration configuration;
        private static string DefaultOrgCode;
        private static string DefaultBranchCode;
        private const string DEBIT_FAILED_TEMPLATE_NAME = "AMP D_Order Still Tracking";
        private const string DEBIT_FAILED_TEMPLATE_NAME_Incomplete = "Unpaid Debit Order AMP";

        private readonly clsDatabase _db;

        public AmplifinService(IConfiguration _configuration, IServiceScopeFactory scopeFactory, clsDatabase db)
        {
            configuration = _configuration;
            _scopeFactory = scopeFactory;
            _db = db;
            //clsDatabase _db = new clsDatabase();
            _connectionString = _db.ConnectionString();

            var options = new RestClientOptions(configuration.GetConnectionString("Amplifinbaseurl"));
            _client = new RestClient(options);
        }

        public async Task<string> GetGuidAsync()
        {
            if (!string.IsNullOrEmpty(_currentSessionGuid) && DateTime.Now < _sessionExpiry)
                return _currentSessionGuid;

            var request = new RestRequest("session/open", Method.Post);
            request.AddJsonBody(new OpenSessionRequest
            {
                uid = configuration.GetConnectionString("Amplifinuid"),
                pwd = configuration.GetConnectionString("Amplifinpwd"),
                machine = configuration.GetConnectionString("Amplifinmachine"),
                integrator = configuration.GetConnectionString("Amplifinintegrator")
                // Add other fields from settings
            });

            var response = await _client.ExecuteAsync(request);
            if (response.IsSuccessful)
            {
                var data = JsonConvert.DeserializeObject<OpenSessionResponse>(response.Content);
                if (data.reply_cd == "207") // Success
                {
                    _currentSessionGuid = data.guid;
                    DefaultOrgCode = data.org;
                    DefaultBranchCode = data.branch;
                    _sessionExpiry = DateTime.Now.AddHours(20);
                    return $"guid:{_currentSessionGuid} org:{DefaultOrgCode} branch:{DefaultBranchCode}";
                }
            }
            throw new Exception("Failed to authenticate with Amplifin.");
        }

        public async Task<string> GetSessionGuidAsync()
        {
            if (!string.IsNullOrEmpty(_currentSessionGuid) && DateTime.Now < _sessionExpiry)
                return _currentSessionGuid;

            var request = new RestRequest("session/open", Method.Post);
            request.AddJsonBody(new OpenSessionRequest
            {
                uid = configuration.GetConnectionString("Amplifinuid"),
                pwd = configuration.GetConnectionString("Amplifinpwd"),
                machine = configuration.GetConnectionString("Amplifinmachine"),
                integrator = configuration.GetConnectionString("Amplifinintegrator")
                // Add other fields from settings
            });

            var response = await _client.ExecuteAsync(request);
            if (response.IsSuccessful)
            {
                var data = JsonConvert.DeserializeObject<OpenSessionResponse>(response.Content);
                if (data.reply_cd == "207") // Success
                {
                    _currentSessionGuid = data.guid;
                    DefaultOrgCode = data.org;
                    DefaultBranchCode = data.branch;
                    _sessionExpiry = DateTime.Now.AddHours(20);
                    return _currentSessionGuid;
                }
            }
            throw new Exception("Failed to authenticate with Amplifin.");
        }

        public async Task<ServiceResponse<string>> CreateEmployerAsync(AddEmployerRequest req, string Branch)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    // 1. Check Local DB First
                    var existingId = await conn.QueryFirstOrDefaultAsync<int?>("SELECT ID FROM Amplifin_Employers WHERE EmployerCode = @Ec AND (BranchCode = '" + Branch + "')", new { Ec = req.employer_cd });
                    if (existingId.HasValue)
                    {
                        return new ServiceResponse<string> { Success = true, Message = "Employer already exists locally." };
                    }

                    // 2. Prepare API Call
                    req.guid = await GetSessionGuidAsync();
                    if (string.IsNullOrEmpty(req.org_cd)) req.org_cd = DefaultOrgCode;
                    if (string.IsNullOrEmpty(req.branch_cd)) req.branch_cd = DefaultBranchCode;

                    var request = new RestRequest("employer/add", Method.Post);
                    request.AddJsonBody(req);

                    // 3. Execute API Call
                    var response = await _client.ExecuteAsync(request);
                    var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(response.Content);

                    // 4. Check Success (207 = Success, 3006 = Already Exists on Amplifin side)
                    bool isSuccess = result.reply_cd == "207" || result.reply_cd == "3006" || result.reply_str.Contains("already exists", StringComparison.OrdinalIgnoreCase);

                    if (isSuccess)
                    {
                        // 5. Insert into Local DB
                        string sql = @"INSERT INTO Amplifin_Employers (EmployerCode, EmployerDesc, BranchCode, AmplifinReplyString) 
                                       VALUES (@Ec, @Desc, @Bc, @Rep)";
                        await conn.ExecuteAsync(sql, new
                        {
                            Ec = req.employer_cd,
                            Desc = req.employer_desc,
                            Bc = req.branch_cd,
                            Rep = result.reply_str
                        });

                        return new ServiceResponse<string> { Success = true, Message = result.reply_str };
                    }

                    return new ServiceResponse<string> { Success = false, Message = result.reply_str };
                }
            }
            catch (Exception ex) { return new ServiceResponse<string> { Success = false, Message = ex.Message }; }
        }

        // UPDATED: Added applicationId parameter to link client in DB
        public async Task<ServiceResponse<string>> CreateClientAsync(AddClientRequest req, long applicationId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    // 1. Check Local DB First
                    var existingId = await conn.QueryFirstOrDefaultAsync<int?>("SELECT ID FROM Amplifin_Clients WHERE ClientNo = @Cn", new { Cn = req.client_no });
                    if (existingId.HasValue)
                    {
                        return new ServiceResponse<string> { Success = true, Message = "Client already exists locally." };
                    }

                    // 2. Prepare API Call
                    req.guid = await GetSessionGuidAsync();
                    if (string.IsNullOrEmpty(req.org_cd)) req.org_cd = DefaultOrgCode;
                    if (string.IsNullOrEmpty(req.branch_cd)) req.branch_cd = DefaultBranchCode;

                    var request = new RestRequest("client/add", Method.Post);
                    request.AddJsonBody(req);

                    // 3. Execute API Call
                    var response = await _client.ExecuteAsync(request);
                    var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(response.Content);

                    // 4. Check Success (207 = Success, 3015 = Already Exists on Amplifin side)
                    bool isSuccess = result.reply_cd == "207" || result.reply_cd == "3015" || result.reply_str.Contains("already exists", StringComparison.OrdinalIgnoreCase);

                    if (isSuccess)
                    {
                        // 5. Insert into Local DB
                        string sql = @"INSERT INTO Amplifin_Clients (ApplicationID, ClientNo, IDNumber, FirstName, Surname, CellNo, EmployerCode, AmplifinReplyString) 
                                       VALUES (@App, @Cn, @Id, @Fn, @Sn, @Cell, @Emp, @Rep)";

                        await conn.ExecuteAsync(sql, new
                        {
                            App = applicationId,
                            Cn = req.client_no,
                            Id = req.id_no,
                            Fn = req.first_name,
                            Sn = req.surname,
                            Cell = req.cell_tel_no,
                            Emp = req.employer_cd,
                            Rep = result.reply_str
                        });

                        return new ServiceResponse<string> { Success = true, Message = result.reply_str };
                    }

                    return new ServiceResponse<string> { Success = false, Message = result.reply_str };
                }
            }
            catch (Exception ex) { return new ServiceResponse<string> { Success = false, Message = ex.Message }; }
        }

        public async Task<ServiceResponse<CreateMandateResponse>> CreateMandateAsync(CreateMandateRequest req, long applicationId)
        {
            try
            {
                req.guid = await GetSessionGuidAsync();
                if (string.IsNullOrEmpty(req.org_cd)) req.org_cd = DefaultOrgCode;
                if (string.IsNullOrEmpty(req.branch_cd)) req.branch_cd = DefaultBranchCode;

                // --- STEP 1: Save Initial Record to DB (Pre-API) ---
                using (var conn = new SqlConnection(_connectionString))
                {
                    string initialSql = @"
                IF NOT EXISTS (SELECT 1 FROM Amplifin_Mandates WHERE ApplicationID = @AppID AND LoanRefNo = @Ref AND Status NOT IN ('CANCELLED', 'INVALID', 'Cancled'))
                BEGIN
                    INSERT INTO Amplifin_Mandates (ApplicationID, ClientNo, LoanRefNo, InstalmentAmount, TotalAmount, Status, AuthenticationStatus, FirstDate, Frequency, BankBranchCode, BankAccountNo, AccountType, DateCreated, CreatedUserID)
                    VALUES (@AppID, @ClientNo, @Ref, @InstAmt, @TotAmt, 'Submitted', 'Submitted', @FirstDate, @Frequency, @BankBranchCode, @BankAccountNo, @AccountType, GETDATE(), @UserID)
                END";

                    await conn.ExecuteAsync(initialSql, new
                    {
                        AppID = applicationId,
                        ClientNo = req.client_no,
                        Ref = req.loan_ref_no,
                        InstAmt = Convert.ToDecimal(req.inst_amt) / 100,
                        TotAmt = Convert.ToDecimal(req.total_amt) / 100,
                        FirstDate = req.first_dt,
                        Frequency = req.frequency,
                        BankBranchCode = req.bank_branch_cd,
                        BankAccountNo = req.bank_acc_no,
                        AccountType = req.account_type,
                        UserID = req.UserID ?? "System" // Use "System" if UserID is null

                    });
                }
                try
                {
                    // --- STEP 2: Execute API Call with Timeout Handling ---
                    var request = new RestRequest("mandate/create", Method.Post);
                    request.AddJsonBody(req);
                    request.Timeout = TimeSpan.FromSeconds(30); // Set a reasonable timeout
                    string output = JsonConvert.SerializeObject(req,
                    Newtonsoft.Json.Formatting.None,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                    var response = await _client.ExecuteAsync(request);

                    // If it times out or fails, we return success anyway because the DB record exists
                    if (!response.IsSuccessful || string.IsNullOrEmpty(response.Content))
                    {
                        return new ServiceResponse<CreateMandateResponse>
                        {
                            Success = true,
                            Message = "Request sent, but Amplifin timed out. Status will update automatically via polling."
                        };
                    }

                    var result = JsonConvert.DeserializeObject<CreateMandateResponse>(response.Content);

                    SharedModels.Classes.SystemEventLogger.Log(
                        "MANDATE_CREATED",
                        result.reply_cd == "207" ? "DebiCheck Mandate Created" : "DebiCheck Mandate Create Rejected",
                        "HeroHubRest",
                        applicationId,
                        user: req.UserID ?? "System",
                        details: JsonConvert.SerializeObject(new { req.loan_ref_no, result.reply_cd, result.reply_str, result.record_id }));

                    // --- STEP 3: Update with RecordID if API succeeded immediately ---
                    if (result.reply_cd == "207")
                    {
                        using (var conn = new SqlConnection(_connectionString))
                        {
                            // Update the LATEST submitted record for this app/ref that doesn't have a record ID yet, or just the latest one.
                            string updateSql = @"UPDATE Amplifin_Mandates 
                                   SET RecordID = @RecID, Status = 'Submitted', AmplifinReplyCode = @RepCode, LastUpdated = GETDATE() 
                                   WHERE ApplicationID = @AppID AND LoanRefNo = @Ref AND (RecordID IS NULL OR Status = 'Submitted')";

                            await conn.ExecuteAsync(updateSql, new
                            {
                                RecID = result.record_id,
                                RepCode = result.reply_cd,
                                AppID = applicationId,
                                Ref = req.loan_ref_no
                            });
                        }
                    }
                    return new ServiceResponse<CreateMandateResponse>
                    {
                        Success = result.reply_cd == "207",
                        Data = result,
                        Message = result.reply_str
                    };
                }
                catch (Exception ex) when (ex is TaskCanceledException || ex is TimeoutException)
                {
                    // 5. Explicitly catch the Timeout exception if RestSharp throws it
                    return new ServiceResponse<CreateMandateResponse>
                    {
                        Success = true,
                        Message = "Request timed out, but the mandate has been queued locally."
                    };
                }

               
            }
            catch (Exception ex)
            {
                return new ServiceResponse<CreateMandateResponse> { Success = false, Message = "Local Save Succeeded, but API encountered an error: " + ex.Message };
            }
        }

        public async Task<ServiceResponse<string>> GetDebiCheckStatus(long applicationId)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                string sql = @"
                    SELECT LoanRefNo, AuthenticationStatus, LastUpdated, InstalmentAmount, TotalAmount 
                    FROM Amplifin_Mandates 
                    WHERE ApplicationID = @AppID 
                      AND AuthenticationStatus NOT IN ('CANCELLED', 'INVALID', 'Cancled', 'STOPPED')
                    ORDER BY DateCreated DESC";

                var mandates = (await conn.QueryAsync<dynamic>(sql, new { AppID = applicationId })).ToList();

                if (!mandates.Any())
                {
                    return new ServiceResponse<string> { Data = "Not Started|0|0|0" };
                }

                var mandateA = mandates.FirstOrDefault(m => ((string)m.LoanRefNo).EndsWith("A"));
                var mandateB = mandates.FirstOrDefault(m => ((string)m.LoanRefNo).EndsWith("B"));

                if (mandateA != null && mandateB != null)
                {
                    string statusA = mandateA.AuthenticationStatus ?? "Not Started";
                    DateTime lastUpdateA = mandateA.LastUpdated ?? DateTime.MinValue;
                    decimal instAmtA = mandateA.InstalmentAmount ?? 0;
                    decimal totAmtA = mandateA.TotalAmount ?? 0;

                    string statusB = mandateB.AuthenticationStatus ?? "Not Started";
                    DateTime lastUpdateB = mandateB.LastUpdated ?? DateTime.MinValue;
                    decimal instAmtB = mandateB.InstalmentAmount ?? 0;
                    decimal totAmtB = mandateB.TotalAmount ?? 0;

                    return new ServiceResponse<string>
                    {
                        Success = true,
                        Data = $"{statusA}|{lastUpdateA.Ticks}|{instAmtA}|{totAmtA}|{statusB}|{lastUpdateB.Ticks}|{instAmtB}|{totAmtB}"
                    };
                }
                else
                {
                    var latest = mandates.First();
                    string status = latest.AuthenticationStatus ?? "Not Started";
                    DateTime lastUpdate = latest.LastUpdated ?? DateTime.MinValue;
                    decimal instAmt = latest.InstalmentAmount ?? 0;
                    decimal totAmt = latest.TotalAmount ?? 0;

                    return new ServiceResponse<string>
                    {
                        Success = true,
                        Data = $"{status}|{lastUpdate.Ticks}|{instAmt}|{totAmt}"
                    };
                }
            }
        }

        public async Task<ServiceResponse<CreateMandateResponse>> CreateMandateAsync_Old(CreateMandateRequest req, long applicationId)
        {
            try
            {
                req.guid = await GetSessionGuidAsync();
                if (string.IsNullOrEmpty(req.org_cd)) req.org_cd = DefaultOrgCode;
                if (string.IsNullOrEmpty(req.branch_cd)) req.branch_cd = DefaultBranchCode;
                // req.wait_response = (req.mode == "Realtime") ? "F" : null;
                var request = new RestRequest("mandate/create", Method.Post);
                request.AddJsonBody(req);
                request.Timeout = TimeSpan.FromMinutes(2);
                string output = JsonConvert.SerializeObject(req,
                    Newtonsoft.Json.Formatting.None,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                try
                {
                    WriteToEventLogAmplifinMandate(output);
                }
                catch
                {

                }
                var response = await _client.ExecuteAsync(request);
                var result = JsonConvert.DeserializeObject<CreateMandateResponse>(response.Content);
                string resultJson = JsonConvert.SerializeObject(response.Content,
                   Newtonsoft.Json.Formatting.None,
                   new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                try
                {
                    WriteToEventLogAmplifinMandate(resultJson);

                }
                catch
                {

                }
                if (result.reply_cd == "207")
                {
                    // Save to Amplifin_Mandates table
                    using (var conn = new SqlConnection(_connectionString))
                    {
                        string sql = @"
                        INSERT INTO Amplifin_Mandates (ApplicationID, ClientNo, LoanRefNo, RecordID, InstalmentAmount, TotalAmount, Status, AuthenticationStatus, AmplifinReplyCode, AmplifinReplyString, FirstDate, Frequency, BankBranchCode, BankAccountNo, AccountType )
                        VALUES (@AppID, @ClientNo, @Ref, @RecID, @InstAmt, @TotAmt, @Status, @AuthenticationStatus, @RepCode, @RepStr, @FirstDate, @Frequency, @BankBranchCode, @BankAccountNo, @AccountType )";

                        await conn.ExecuteAsync(sql, new
                        {
                            AppID = applicationId,
                            ClientNo = req.client_no,
                            Ref = req.loan_ref_no,
                            RecID = result.record_id,
                            InstAmt = Convert.ToDecimal(req.inst_amt) / 100, // Cents to Rand
                            TotAmt = Convert.ToDecimal(req.total_amt) / 100,
                            Status = result.reply_cd == "207" ? "Submitted" : "Failed",
                            AuthenticationStatus = result.reply_cd == "207" ? "Submitted" : "Failed",
                            RepCode = result.reply_cd,
                            RepStr = result.reply_str,
                            FirstDate = req.first_dt,
                            Frequency = req.frequency,
                            BankBranchCode = req.bank_branch_cd,
                            BankAccountNo = req.bank_acc_no,
                            AccountType = req.account_type
                        });
                        using (var scope = _scopeFactory.CreateScope())
                        {
                            var _appService = scope.ServiceProvider.GetRequiredService<IApplicationsInterface>();

                            ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                            {
                                ApplicationID = applicationId,
                                StepName = "Amplifin",
                                StartDate = DateTime.Now,
                                Status = "Inprogress",
                                Notes = "Mandate Created - Pending"
                            };

                            // Use the properly resolved service, NOT "new ApplicationsService()"
                            await _appService.CreateProgressLogEntryAsync(progressLogDto);
                        }
                    }
                }


                return new ServiceResponse<CreateMandateResponse>
                {
                    Success = result.reply_cd == "207",
                    Data = result,
                    Message = result.reply_str
                };
            }
            catch (Exception ex) { return new ServiceResponse<CreateMandateResponse> { Success = false, Message = ex.Message }; }
        }

        public async Task<ServiceResponse<Amplifinresult>> SaveToDB(Amplifinresult result, long applicationId)
        {
            try
            {



                if (result.reply_cd == "207")
                {
                    // Save to Amplifin_Mandates table
                    using (var conn = new SqlConnection(_connectionString))
                    {
                        string sql = @"
                        INSERT INTO Amplifin_Mandates (ApplicationID, ClientNo, LoanRefNo, RecordID, InstalmentAmount, TotalAmount, Status, AuthenticationStatus, AmplifinReplyCode, AmplifinReplyString, FirstDate, Frequency, BankBranchCode, BankAccountNo, AccountType )
                        VALUES (@AppID, @ClientNo, @Ref, @RecID, @InstAmt, @TotAmt, @Status, @AuthenticationStatus, @RepCode, @RepStr, @FirstDate, @Frequency, @BankBranchCode, @BankAccountNo, @AccountType )";

                        await conn.ExecuteAsync(sql, new
                        {
                            AppID = applicationId,
                            ClientNo = result.client_no,
                            Ref = result.loan_ref_no,
                            RecID = result.record_id,
                            InstAmt = Convert.ToDecimal(result.inst_amt) / 100, // Cents to Rand
                            TotAmt = Convert.ToDecimal(result.total_amt) / 100,
                            Status = result.reply_cd == "207" ? "Submitted" : "Failed",
                            AuthenticationStatus = result.reply_cd == "207" ? "Submitted" : "Failed",
                            RepCode = result.reply_cd,
                            RepStr = result.reply_str,
                            FirstDate = result.first_dt,
                            Frequency = result.frequency,
                            BankBranchCode = result.bank_branch_cd,
                            BankAccountNo = result.bank_acc_no,
                            AccountType = result.account_type
                        });
                        using (var scope = _scopeFactory.CreateScope())
                        {
                            var _appService = scope.ServiceProvider.GetRequiredService<IApplicationsInterface>();

                            ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                            {
                                ApplicationID = applicationId,
                                StepName = "Amplifin",
                                StartDate = DateTime.Now,
                                Status = "Inprogress",
                                Notes = "Mandate Created - Pending"
                            };

                            // Use the properly resolved service, NOT "new ApplicationsService()"
                            await _appService.CreateProgressLogEntryAsync(progressLogDto);
                        }
                    }
                }


                return new ServiceResponse<Amplifinresult>
                {
                    Success = result.reply_cd == "207",
                    Data = result,
                    Message = result.reply_str
                };
            }
            catch (Exception ex) { return new ServiceResponse<Amplifinresult> { Success = false, Message = ex.Message }; }
        }

        public async Task<ServiceResponse<string>> AddManualManifestAsync(Amplifinresult result, long applicationId, string userID = null)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    string sql = @"
                        INSERT INTO Amplifin_Mandates (ApplicationID, ClientNo, LoanRefNo, RecordID, InstalmentAmount, TotalAmount, Status, AuthenticationStatus, AmplifinReplyCode, AmplifinReplyString, FirstDate, Frequency, BankBranchCode, BankAccountNo, AccountType, DateCreated, CreatedUserID )
                        VALUES (@AppID, @ClientNo, @Ref, @RecID, @InstAmt, @TotAmt, @Status, @AuthenticationStatus, @RepCode, @RepStr, @FirstDate, @Frequency, @BankBranchCode, @BankAccountNo, @AccountType, GETDATE(), @UserID )";

                    string manualRecordId = string.IsNullOrEmpty(result.record_id) ? $"MANUAL_{Guid.NewGuid().ToString().Replace("-", "").Substring(0, 10)}" : result.record_id;

                    await conn.ExecuteAsync(sql, new
                    {
                        AppID = applicationId,
                        ClientNo = result.client_no,
                        Ref = result.loan_ref_no,
                        RecID = manualRecordId,
                        InstAmt = Convert.ToDecimal(result.inst_amt) / 100, // Cents to Rand
                        TotAmt = Convert.ToDecimal(result.total_amt) / 100,
                        Status = "ACTIVE",
                        AuthenticationStatus = "Authenticated",
                        RepCode = "207",
                        RepStr = "Manual Bypass",
                        FirstDate = result.first_dt,
                        Frequency = result.frequency,
                        BankBranchCode = result.bank_branch_cd,
                        BankAccountNo = result.bank_acc_no,
                        AccountType = result.account_type,
                        UserID = userID ?? "System"
                    });

                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var _appService = scope.ServiceProvider.GetRequiredService<IApplicationsInterface>();

                        ApplicationProgressLogDto progressLogDto = new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationId,
                            StepName = "Amplifin",
                            StartDate = DateTime.Now,
                            Status = "Active",
                            Notes = "Mandate Manually Created - Bypassed DebiCheck"
                        };

                        await _appService.CreateProgressLogEntryAsync(progressLogDto);

                        // Create Audit Log for DebiCheck Mandate
                        await _appService.CreateDebiCheckMandateAuditLogAsync((int)applicationId, userID);
                    }
                }

                return new ServiceResponse<string>
                {
                    Success = true,
                    Data = "SUCCESS",
                    Message = "Manual Manifest Created Successfully"
                };
            }
            catch (Exception ex) { return new ServiceResponse<string> { Success = false, Message = ex.Message }; }
        }



        public async Task WriteToDbLogAmplifin(string content, string logType = "General", long? applicationId = null)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    string sql = @"INSERT INTO Amplifin_Logs (LogDate, LogType, Content, ApplicationID) 
                           VALUES (GETDATE(), @Type, @Content, @AppID)";

                    await conn.ExecuteAsync(sql, new
                    {
                        Type = logType,
                        Content = content,
                        AppID = applicationId
                    });
                    string cleanupSql = "DELETE FROM Amplifin_Logs WHERE LogDate < DATEADD(day, -7, GETDATE())";
                    conn.Execute(cleanupSql);
                }
            }
            catch (Exception)
            {
                // Fail silently or log to a fallback if the DB itself is down
            }
        }

        // Keep these signatures to avoid breaking existing calls, but route them to the DB
        public string WriteToEventLogAmplifin(string Error)
        {
            // Fire and forget the task to keep it synchronous for compatibility
            _ = WriteToDbLogAmplifin(Error, "General");
            return "";
        }

        public string WriteToEventLogAmplifinMandate(string Error)
        {
            _ = WriteToDbLogAmplifin(Error, "Mandate");
            return "";
        }


        public async Task<ServiceResponse<List<GetNextReply>>> CheckForRepliesAsync()
        {
            try
            {
                // Auto-retry any failed/pending cancellations first
                try
                {
                    await RetryPendingCancellationsAsync();
                }
                catch (Exception ex)
                {
                    WriteToEventLogAmplifin("Failed to retry pending cancellations: " + ex.Message);
                }

                var req = new GetNextReplyRequest
                {
                    guid = await GetSessionGuidAsync(),
                    org_cd = DefaultOrgCode,
                    branch_cd = DefaultBranchCode,
                    rsp_count = "20" // Requesting up to 20 replies at once
                   
                };

                var request = new RestRequest("general/getnextreply", Method.Post);
                request.AddJsonBody(req);
                var response = await _client.ExecuteAsync(request);

                if (string.IsNullOrEmpty(response.Content))
                    return new ServiceResponse<List<GetNextReply>> { Data = new List<GetNextReply>(), Message = "No content received." };

                WriteToEventLogAmplifin($"RAW REPLY JSON: {response.Content}");

                // Handle the dynamic JSON: could be a single item or a list
                var jsonResponse = Newtonsoft.Json.Linq.JObject.Parse(response.Content);
                var replyToken = jsonResponse["responses"]?["GetNextReply"] ?? jsonResponse["GetNextReply"];

                List<GetNextReply> replies = new List<GetNextReply>();

                if (replyToken != null)
                {
                    if (replyToken.Type == Newtonsoft.Json.Linq.JTokenType.Array)
                    {
                        replies = replyToken.ToObject<List<GetNextReply>>();
                    }
                    else if (replyToken.Type == Newtonsoft.Json.Linq.JTokenType.Object)
                    {
                        replies.Add(replyToken.ToObject<GetNextReply>());
                    }
                }

                if (!replies.Any())
                    return new ServiceResponse<List<GetNextReply>> { Data = replies, Message = "No new replies." };

                using (var conn = new SqlConnection(_connectionString))
                {
                    foreach (var reply in replies)
                    {
                        if (string.IsNullOrEmpty(reply.record_id)) continue;

                        // Sync details depending on if it's an instalment or mandate level reply
                        if (reply.inst_num != null)
                        {
                            await SyncInstalmentsForMandateAsync(reply.record_id);
                            // Standard failed debit checks
                            await CheckandsendIncomplete(reply.record_id);
                            await CheckandsendTracking(reply.record_id);
                        }
                        else
                        {
                            await SyncMandateDetailsAsync(reply.record_id);
                        }

                        // --- Database Updates based on Response Type ---
                        string authStatus = null;
                        string mandateStatus = null;

                        switch (reply.response_type)
                        {
                            case "555": // ACOL Creation Authentication
                                if (reply.response_cd == "207") authStatus = "Authenticated";
                                break;
                            case "103": // Mandate Cancellation
                                if (reply.response_cd == "207") mandateStatus = "CANCELLED";
                                break;
                            case "403": // Mandate Activation
                                if (reply.response_cd == "207") mandateStatus = "ACTIVE";
                                break;
                            case "549": // ACOL Mandate Suspension
                                mandateStatus = "SUSPENDED";
                                break;
                        }

                        // Update AuthenticationStatus if applicable
                        if (authStatus != null)
                        {
                            string sql = "UPDATE Amplifin_Mandates SET AuthenticationStatus = @Status, LastUpdated = GETDATE() WHERE RecordID = @RecID";
                            await conn.ExecuteAsync(sql, new { Status = authStatus, RecID = reply.record_id });

                            if (authStatus == "Authenticated")
                            {
                                var mandate = await conn.QueryFirstOrDefaultAsync<dynamic>(
                                    "SELECT ApplicationID, CreatedUserID FROM Amplifin_Mandates WHERE RecordID = @RecID", 
                                    new { RecID = reply.record_id });

                                if (mandate != null && mandate.ApplicationID != null)
                                {
                                    using (var scope = _scopeFactory.CreateScope())
                                    {
                                        var _appService = scope.ServiceProvider.GetRequiredService<IApplicationsInterface>();
                                        await _appService.CreateDebiCheckMandateAuditLogAsync((int)mandate.ApplicationID, (string)mandate.CreatedUserID);
                                    }
                                }
                            }
                        }

                        // Update general Mandate Status if applicable
                        if (mandateStatus != null)
                        {
                            string sql = "UPDATE Amplifin_Mandates SET Status = @Status, LastUpdated = GETDATE() WHERE RecordID = @RecID";
                            await conn.ExecuteAsync(sql, new { Status = mandateStatus, RecID = reply.record_id });
                        }
                    }
                }

                return new ServiceResponse<List<GetNextReply>> { Data = replies, Success = true };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<GetNextReply>> { Success = false, Message = ex.Message };
            }
        }
        public async Task<ServiceResponse<List<GetNextReply>>> CheckForRepliesAsync_Old()
        {
            // This runs GetNextReply and updates local DB
            try
            {
                var req = new GetNextReplyRequest
                {
                    guid = await GetSessionGuidAsync(),
                    org_cd = DefaultOrgCode,
                    branch_cd = DefaultBranchCode
                };

                var request = new RestRequest("general/getnextreply", Method.Post);
                request.AddJsonBody(req);

                var response = await _client.ExecuteAsync(request);

                try
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(response.Content))
                        {
                            WriteToEventLogAmplifin($"RAW REPLY JSON - getnextreply: {response.Content}");
                        }
                        else
                        {
                            WriteToEventLogAmplifin("getnextreply - REPLY RECEIVED: Content was empty or null.");
                        }
                    }
                    catch
                    {

                    }

                    var result = JsonConvert.DeserializeObject<GetNextReplyResponses>(response.Content);

                    if (result?.responses.GetNextReply != null)
                    {

                        using (var conn = new SqlConnection(_connectionString))
                        {
                            foreach (var reply in result.responses.GetNextReply)
                            {
                                // Update Mandate Status if reply matches a RecordID
                                if (!string.IsNullOrEmpty(reply.record_id))
                                {
                                    DateTime _resp = Convert.ToDateTime(reply.response_dt);

                                    if (reply.inst_num != null)
                                    {
                                        await SyncInstalmentsForMandateAsync(reply.record_id);
                                        await CheckandsendIncomplete(reply.record_id);
                                        await CheckandsendTracking(reply.record_id);


                                    }
                                    else
                                    {

                                        await SyncMandateDetailsAsync(reply.record_id);


                                    }
                                    string status = "Pending";
                                    if (reply.response_cd == "207" && reply.response_type == "555")
                                    {
                                        status = "Authenticated";
                                        string sql = "UPDATE Amplifin_Mandates SET AuthenticationStatus = @AuthStatus, LastUpdated = GETDATE() WHERE RecordID = @RecID";
                                        await conn.ExecuteAsync(sql, new { AuthStatus = status, RecID = reply.record_id });

                                        var mandate = await conn.QueryFirstOrDefaultAsync<dynamic>(
                                            "SELECT ApplicationID, CreatedUserID FROM Amplifin_Mandates WHERE RecordID = @RecID", 
                                            new { RecID = reply.record_id });

                                        if (mandate != null && mandate.ApplicationID != null)
                                        {
                                            using (var scope = _scopeFactory.CreateScope())
                                            {
                                                var _appService = scope.ServiceProvider.GetRequiredService<IApplicationsInterface>();
                                                await _appService.CreateDebiCheckMandateAuditLogAsync((int)mandate.ApplicationID, (string)mandate.CreatedUserID);
                                            }
                                        }
                                    }




                                }
                            }
                        }
                        return new ServiceResponse<List<GetNextReply>> { Data = result.responses.GetNextReply };
                    }

                    return new ServiceResponse<List<GetNextReply>> { Data = new List<GetNextReply>(), Message = "No new replies." };
                }
                catch
                {
                    var result = JsonConvert.DeserializeObject<GetNextReplyResponse>(response.Content);

                    if (result?.responses.GetNextReply != null)
                    {
                        using (var conn = new SqlConnection(_connectionString))
                        {

                            // Update Mandate Status if reply matches a RecordID
                            if (!string.IsNullOrEmpty(result.responses.GetNextReply.record_id))
                            {
                                if (result.responses.GetNextReply.inst_num != null)
                                {
                                    await SyncInstalmentsForMandateAsync(result.responses.GetNextReply.record_id);
                                    await CheckandsendIncomplete(result.responses.GetNextReply.record_id);
                                    await CheckandsendTracking(result.responses.GetNextReply.record_id);


                                }

                                string status = "Pending";
                                if (result.responses.GetNextReply.response_cd == "207" && result.responses.GetNextReply.response_type == "555")
                                {
                                    status = "Authenticated";
                                    string sql = "UPDATE Amplifin_Mandates SET AuthenticationStatus = @AuthStatus, LastUpdated = GETDATE() WHERE RecordID = @RecID";
                                    await conn.ExecuteAsync(sql, new { AuthStatus = status, RecID = result.responses.GetNextReply.record_id });

                                    var mandate = await conn.QueryFirstOrDefaultAsync<dynamic>(
                                        "SELECT ApplicationID, CreatedUserID FROM Amplifin_Mandates WHERE RecordID = @RecID", 
                                        new { RecID = result.responses.GetNextReply.record_id });

                                    if (mandate != null && mandate.ApplicationID != null)
                                    {
                                        using (var scope = _scopeFactory.CreateScope())
                                        {
                                            var _appService = scope.ServiceProvider.GetRequiredService<IApplicationsInterface>();
                                            await _appService.CreateDebiCheckMandateAuditLogAsync((int)mandate.ApplicationID, (string)mandate.CreatedUserID);
                                        }
                                    }
                                }
                                //string status = "Pending";
                                //if (result.responses.GetNextReply.response_cd == "207") status = "Authenticated"; // Example success logic
                                //if (result.responses.GetNextReply.response_msg.Contains("Reject") || result.responses.GetNextReply.response_cd.StartsWith("60")) status = "Rejected";

                                //string sql = "UPDATE Amplifin_Mandates SET AuthenticationStatus = @AuthStatus, LastUpdated = GETDATE() WHERE RecordID = @RecID";
                                //await conn.ExecuteAsync(sql, new { AuthStatus = status, RecID = result.responses.GetNextReply.record_id });
                            }

                        }

                        List<GetNextReply> _singleReplyList = new List<GetNextReply> { result.responses.GetNextReply };

                        return new ServiceResponse<List<GetNextReply>> { Data = _singleReplyList };
                    }

                    return new ServiceResponse<List<GetNextReply>> { Data = new List<GetNextReply>(), Message = "No new replies." };
                }

            }
            catch (Exception ex) { return new ServiceResponse<List<GetNextReply>> { Success = false, Message = ex.Message }; }
        }

        public async Task<ServiceResponse<string>> CheckandsendIncomplete(string RecordId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    // 1. Run the Query provided
                    string sql = @"
                        SELECT 
                            Amplifin_Mandates.RecordID, 
                            Amplifin_Mandates.ClientNo, 
                            Amplifin_Mandates.LoanRefNo, 
                            Amplifin_Mandates.InstalmentAmount, 
                            Amplifin_Mandates.TotalAmount, 
                            Amplifin_Mandates.FirstDate, 
                            Amplifin_Mandates.Status AS MandateStatus, 
                            Amplifin_Instalments.Status AS InstallmentStatus, 
                            Amplifin_Instalments.InstalmentNumber, 
                            Amplifin_Instalments.ActionDate, 
                            data.Name, 
                            data.[Full First Name] AS FullFirstName, 
                            data.Surname, 
                            data.ID_No AS IDNumber, 
                            data.Cell, 
                            data.Tel_Home AS TelHome, 
                            data.Tel_Work AS TelWork, 
                            data.Acc, 
                            Amplifin_Instalments.LastUpdated, 
                            data.Email
                        FROM Amplifin_Mandates 
                        INNER JOIN Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID 
                        LEFT OUTER JOIN data ON Amplifin_Mandates.LoanRefNo = data.Auth_No
                        WHERE (Amplifin_Instalments.LastUpdated >= DATEADD(day, - 1, GETDATE())) 
                          AND (Amplifin_Instalments.ActionDate >= DATEADD(day, - 7, GETDATE()))
                        GROUP BY 
                            Amplifin_Mandates.RecordID, Amplifin_Mandates.ClientNo, Amplifin_Mandates.LoanRefNo, 
                            Amplifin_Mandates.InstalmentAmount, Amplifin_Mandates.TotalAmount, Amplifin_Mandates.FirstDate, 
                            Amplifin_Mandates.Status, Amplifin_Instalments.Status, Amplifin_Instalments.InstalmentNumber, 
                            Amplifin_Instalments.ActionDate, data.Name, data.[Full First Name], data.Surname, 
                            data.ID_No, data.Cell, data.Tel_Home, data.Tel_Work, data.Acc, Amplifin_Instalments.LastUpdated, data.Email
                        HAVING 
                            (Amplifin_Mandates.Status <> 'CANCELLED') 
                            AND (Amplifin_Mandates.Status <> 'STOPPED') 
                            AND (Amplifin_Mandates.Status <> 'INVALID') 
                            AND (Amplifin_Instalments.Status = 'INCOMPLETE') 
                            AND (Amplifin_Mandates.RecordID = @RecordId)
                        ORDER BY Amplifin_Instalments.ActionDate";

                    var failedItems = await conn.QueryAsync<FailedDebitDto>(sql, new { RecordId = RecordId });

                    if (!failedItems.Any()) return new ServiceResponse<string> { Data = "No records", Message = "", Success = true };

                    // 2. Fetch Template Data
                    // We assume a template named 'DebitFailed' exists in MailingListTemplates
                    string tempSql = @"SELECT        Name, Subject, EmailMsg, WhatsAppMsg, WordDocName AS WordDoc, FromAddress, PDFName, MetaTemplate, MetaParameters, SMSTemplate, SMSParameters, Signature, FromUserName, FromPassword
FROM            MailingListTemplates WHERE Name = @Name";
                    var template = await conn.QueryFirstOrDefaultAsync<MailingList>(tempSql, new { Name = DEBIT_FAILED_TEMPLATE_NAME_Incomplete });

                    if (template == null) return new ServiceResponse<string> { Data = "No Templete Found", Message = "", Success = false }; // Template not found

                    foreach (var item in failedItems)
                    {
                        // 3. Determine Phone Number (HomeTel logic: If HomeTel exists use it, else Cell)
                        string contactNo = item.TelHome;
                        //contactNo = "27824474251";
                        if (string.IsNullOrEmpty(contactNo) || contactNo == "0" || contactNo.Length < 9)
                        {
                            contactNo = item.Cell;
                        }

                        // Sanitize Number for API (Must be 27...)
                        if (!string.IsNullOrEmpty(contactNo))
                        {
                            contactNo = contactNo.Replace(" ", "").Replace("-", "");
                            if (contactNo.StartsWith("0")) contactNo = "27" + contactNo.Substring(1);
                        }




                        // 4. Prepare Message Content (Replace Placeholders)
                        string waMsg = template.WhatsAppMsg ?? "";
                        string emailMsg = template.EMailMsg ?? "";
                        string emailSubj = template.Subject ?? "";

                        // Perform replacements
                        waMsg = ReplacePlaceholders(waMsg, item);
                        emailMsg = ReplacePlaceholders(emailMsg, item);
                        emailSubj = ReplacePlaceholders(emailSubj, item);

                        // 5. Send WhatsApp
                        if (!string.IsNullOrEmpty(contactNo))
                        {
                            // Based on cls_SendBatches logic, check if it's a Meta Template or Text
                            // For simplicity, using the QuickMetaMessage endpoint
                            List<mod_TemplateParameters> _msgPar = new List<mod_TemplateParameters>();
                            mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                            _tpar1.Id = "1";
                            _tpar1.Description = item.FullFirstName;
                            _msgPar.Add(_tpar1);
                            mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                            _tpar2.Id = "2";
                            _tpar2.Description = DateTime.Now.ToString("dd/MM/yyyy");
                            _msgPar.Add(_tpar2);
                            mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                            _tpar3.Id = "3";
                            _tpar3.Description = item.InstalmentAmount.ToString();
                            _msgPar.Add(_tpar3);
                            mod_TemplateParameters _tpar4 = new mod_TemplateParameters();
                            _tpar4.Id = "4";
                            _tpar4.Description = item.Acc;
                            _msgPar.Add(_tpar4);

                            var waPayload = new
                            {
                                ToNumber = contactNo,
                                Template = template.MetaTemplate, // Assuming the Meta template name matches
                                Type = "TEXT",
                                SendBy = "AmplifinService",
                                Msg = waMsg, // If template params are needed, they go here or in ParameterJson
                                HeaderJson = "[]",
                                ParameterJson = JsonConvert.SerializeObject(_msgPar,
                     Newtonsoft.Json.Formatting.None,
                                  new JsonSerializerSettings
                                  {
                                      NullValueHandling = NullValueHandling.Ignore
                                  }) // If your template has params, you need to build this JSON list
                            }
                        ;

                            // Note: If you use variables in your Meta template ({{1}}, {{2}}), you must populate ParameterJson instead of Msg.
                            // I am defaulting to sending the text for now.
                            await SendWizardRest("PostQuickMetaMessage", waPayload);

                            // 6. Send SMS (Fallback/Additional)
                            // Fetch SMS Template content if needed, or use the one from the MailingList logic
                            Templates _smsTemplate = await LoadSelectedTempSMS(template.SMSTemplate);
                            string smsMsg = _smsTemplate.Msg; // Often similar, or query MsgTemplates table using template.SMSTemplate
                            DateTime actionDate = item.ActionDate ?? DateTime.Now;
                            smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));
                            smsMsg = smsMsg.Replace("{account}", item.InstalmentAmount.ToString("F2"));
                            var smsPayload = new
                            {
                                to = contactNo,
                                body = smsMsg,
                                SendBy = "AmplifinService",
                                ConversationID = "",
                                MsgType = "text",
                                SendAsSMS = "True",
                                Pc = "Yes"
                            };
                            await SendWizardRest("PostQuickMessage", smsPayload);
                        }

                        // 7. Send Email
                        if (!string.IsNullOrEmpty(item.Email) && item.Email.Contains("@"))
                        {
                            // TODO: Carel, integrate your EMail class here. 
                            // Since I don't have the EMail class definition, I cannot instantiate it.
                            // Example:
                            emailMsg.Replace("{Date}", item.ActionDate?.ToString("dd/MM/yyyy") ?? DateTime.Now.ToString("dd/MM/yyyy"));
                            emailMsg.Replace("{Account number}", item.Acc);

                            emailMsg = emailMsg.Replace("{Instalment Amount}", item.InstalmentAmount.ToString("F2"));
                            emailMsg = emailMsg.Replace("{ActionDate}", item.ActionDate?.ToString("yyyy-MM-dd") ?? "");
                            EMail _mail = new EMail();
                            await _mail.SendMailAsync(item.Email, emailSubj, emailMsg, template.FromAddress, template.FromUserName, template.FromPassword);
                            // await _mail.SendMailAsync(item.Email, emailSubj, emailMsg, "", "", "AmplifinAlert", "", template.FromAddress, template.FromUserName, template.FromPassword);
                        }
                    }
                }
                return new ServiceResponse<string> { Data = "Done!", Message = "Done!", Success = true };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Data = "Error", Message = ex.Message, Success = false };
                // Log error
            }
        }

        public async Task<ServiceResponse<string>> CheckandsendTracking(string RecordId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    // 1. Run the Query provided
                    string sql = @"
                        SELECT 
                            Amplifin_Mandates.RecordID, 
                            Amplifin_Mandates.ClientNo, 
                            Amplifin_Mandates.LoanRefNo, 
                            Amplifin_Mandates.InstalmentAmount, 
                            Amplifin_Mandates.TotalAmount, 
                            Amplifin_Mandates.FirstDate, 
                            Amplifin_Mandates.Status AS MandateStatus, 
                            Amplifin_Instalments.Status AS InstallmentStatus, 
                            Amplifin_Instalments.InstalmentNumber, 
                            Amplifin_Instalments.ActionDate, 
                            data.Name, 
                            data.[Full First Name] AS FullFirstName, 
                            data.Surname, 
                            data.ID_No AS IDNumber, 
                            data.Cell, 
                            data.Tel_Home AS TelHome, 
                            data.Tel_Work AS TelWork, 
                            data.Acc, 
                            Amplifin_Instalments.LastUpdated, 
                            data.Email
                        FROM Amplifin_Mandates 
                        INNER JOIN Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID 
                        LEFT OUTER JOIN data ON Amplifin_Mandates.LoanRefNo = data.Auth_No
                         WHERE        (Amplifin_Instalments.ActionDate BETWEEN DATEADD(day, - 3, GETDATE()) AND DATEADD(day, - 2, GETDATE()))
                        GROUP BY 
                            Amplifin_Mandates.RecordID, Amplifin_Mandates.ClientNo, Amplifin_Mandates.LoanRefNo, 
                            Amplifin_Mandates.InstalmentAmount, Amplifin_Mandates.TotalAmount, Amplifin_Mandates.FirstDate, 
                            Amplifin_Mandates.Status, Amplifin_Instalments.Status, Amplifin_Instalments.InstalmentNumber, 
                            Amplifin_Instalments.ActionDate, data.Name, data.[Full First Name], data.Surname, 
                            data.ID_No, data.Cell, data.Tel_Home, data.Tel_Work, data.Acc, Amplifin_Instalments.LastUpdated, data.Email
                        HAVING 
                            (Amplifin_Mandates.Status <> 'CANCELLED') 
                            AND (Amplifin_Mandates.Status <> 'STOPPED') 
                            AND (Amplifin_Mandates.Status <> 'INVALID') 
                            AND (Amplifin_Instalments.Status = 'tracking') 
                            AND (Amplifin_Mandates.RecordID = @RecordId)
                        ORDER BY Amplifin_Instalments.ActionDate";

                    var failedItems = await conn.QueryAsync<FailedDebitDto>(sql, new { RecordId = RecordId });

                    if (!failedItems.Any()) return new ServiceResponse<string> { Data = "No records", Message = "", Success = true };

                    // 2. Fetch Template Data
                    // We assume a template named 'DebitFailed' exists in MailingListTemplates
                    string tempSql = @"SELECT        Name, Subject, EmailMsg, WhatsAppMsg, WordDocName AS WordDoc, FromAddress, PDFName, MetaTemplate, MetaParameters, SMSTemplate, SMSParameters, Signature, FromUserName, FromPassword
FROM            MailingListTemplates WHERE Name = @Name";
                    var template = await conn.QueryFirstOrDefaultAsync<MailingList>(tempSql, new { Name = DEBIT_FAILED_TEMPLATE_NAME });

                    if (template == null) return new ServiceResponse<string> { Data = "No Templete Found", Message = "", Success = false }; // Template not found

                    foreach (var item in failedItems)
                    {
                        // 3. Determine Phone Number (HomeTel logic: If HomeTel exists use it, else Cell)
                        string contactNo = item.TelHome;
                        //contactNo = "27824474251";
                        if (string.IsNullOrEmpty(contactNo) || contactNo == "0" || contactNo.Length < 9)
                        {
                            contactNo = item.Cell;
                        }

                        // Sanitize Number for API (Must be 27...)
                        if (!string.IsNullOrEmpty(contactNo))
                        {
                            contactNo = contactNo.Replace(" ", "").Replace("-", "");
                            if (contactNo.StartsWith("0")) contactNo = "27" + contactNo.Substring(1);
                        }




                        // 4. Prepare Message Content (Replace Placeholders)
                        string waMsg = template.WhatsAppMsg ?? "";
                        string emailMsg = template.EMailMsg ?? "";
                        string emailSubj = template.Subject ?? "";

                        // Perform replacements
                        waMsg = ReplacePlaceholders(waMsg, item);
                        emailMsg = ReplacePlaceholders(emailMsg, item);
                        emailSubj = ReplacePlaceholders(emailSubj, item);

                        // 5. Send WhatsApp
                        if (!string.IsNullOrEmpty(contactNo))
                        {
                            // Based on cls_SendBatches logic, check if it's a Meta Template or Text
                            // For simplicity, using the QuickMetaMessage endpoint
                            List<mod_TemplateParameters> _msgPar = new List<mod_TemplateParameters>();
                            mod_TemplateParameters _tpar1 = new mod_TemplateParameters();
                            _tpar1.Id = "1";
                            _tpar1.Description = item.FullFirstName;
                            _msgPar.Add(_tpar1);
                            mod_TemplateParameters _tpar2 = new mod_TemplateParameters();
                            _tpar2.Id = "2";
                            _tpar2.Description = DateTime.Now.ToString("dd/MM/yyyy");
                            _msgPar.Add(_tpar2);
                            mod_TemplateParameters _tpar3 = new mod_TemplateParameters();
                            _tpar3.Id = "3";
                            _tpar3.Description = item.Acc;
                            _msgPar.Add(_tpar3);

                            var waPayload = new
                            {
                                ToNumber = contactNo,
                                Template = template.MetaTemplate, // Assuming the Meta template name matches
                                Type = "TEXT",
                                SendBy = "AmplifinService",
                                Msg = waMsg, // If template params are needed, they go here or in ParameterJson
                                HeaderJson = "[]",
                                ParameterJson = JsonConvert.SerializeObject(_msgPar,
                     Newtonsoft.Json.Formatting.None,
                                  new JsonSerializerSettings
                                  {
                                      NullValueHandling = NullValueHandling.Ignore
                                  }) // If your template has params, you need to build this JSON list
                            }
                        ;

                            // Note: If you use variables in your Meta template ({{1}}, {{2}}), you must populate ParameterJson instead of Msg.
                            // I am defaulting to sending the text for now.
                            await SendWizardRest("PostQuickMetaMessage", waPayload);

                            // 6. Send SMS (Fallback/Additional)
                            // Fetch SMS Template content if needed, or use the one from the MailingList logic
                            Templates _smsTemplate = await LoadSelectedTempSMS(template.SMSTemplate);
                            string smsMsg = _smsTemplate.Msg; // Often similar, or query MsgTemplates table using template.SMSTemplate
                            DateTime actionDate = item.ActionDate ?? DateTime.Now;
                            smsMsg = smsMsg.Replace("{Date}", actionDate.ToString("dd/MM/yyyy"));

                            smsMsg = smsMsg.Replace("{account}", item.InstalmentAmount.ToString("F2"));
                            var smsPayload = new
                            {
                                to = contactNo,
                                body = smsMsg,
                                SendBy = "AmplifinService",
                                ConversationID = "",
                                MsgType = "text",
                                SendAsSMS = "True",
                                Pc = "Yes"
                            };
                            await SendWizardRest("PostQuickMessage", smsPayload);
                        }

                        // 7. Send Email
                        if (!string.IsNullOrEmpty(item.Email) && item.Email.Contains("@"))
                        {
                            // TODO: Carel, integrate your EMail class here. 
                            // Since I don't have the EMail class definition, I cannot instantiate it.
                            // Example:
                            emailMsg.Replace("{Date}", item.ActionDate?.ToString("dd/MM/yyyy") ?? DateTime.Now.ToString("dd/MM/yyyy"));
                            emailMsg.Replace("{Account number}", item.Acc);

                            emailMsg = emailMsg.Replace("{Instalment Amount}", item.InstalmentAmount.ToString("F2"));
                            emailMsg = emailMsg.Replace("{ActionDate}", item.ActionDate?.ToString("yyyy-MM-dd") ?? "");
                            EMail _mail = new EMail();
                            await _mail.SendMailAsync(item.Email, emailSubj, emailMsg, template.FromAddress, template.FromUserName, template.FromPassword);
                        }
                    }
                }
                return new ServiceResponse<string> { Data = "Done!", Message = "Done!", Success = true };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Data = "Error", Message = ex.Message, Success = false };
                // Log error
            }
        }
        private async Task<Templates> LoadSelectedTempSMS(string Selectedtemplate)
        {


            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
SELECT        Name, msg
FROM            MsgTemplates
WHERE        (Name = '" + Selectedtemplate + @"')


";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }



            List<Templates> userList = new List<Templates>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Templates users = new Templates();
                users.Name = dt.Rows[i]["Name"].ToString();
                users.Msg = dt.Rows[i]["Msg"].ToString();

                userList.Add(users);


            }
            return userList[0];

        }


        private string ReplacePlaceholders(string text, FailedDebitDto item)
        {
            if (string.IsNullOrEmpty(text)) return "";

            // Standard replacements based on cls_SendBatches columns
            text = text.Replace("{Full First Name}", item.FullFirstName);
            text = text.Replace("{Name}", item.Name);
            text = text.Replace("{Surname}", item.Surname);
            text = text.Replace("{Account No}", item.Acc); // Assuming 'Acc' is Account No
            text = text.Replace("{Account number}", item.Acc); // Assuming 'Acc' is Account No
            text = text.Replace("{Total Amount}", item.TotalAmount.ToString("F2"));
            text = text.Replace("{Instalment Amount}", item.InstalmentAmount.ToString("F2"));
            text = text.Replace("{ActionDate}", item.ActionDate?.ToString("yyyy-MM-dd") ?? "");
            text = text.Replace("{Date}", item.ActionDate?.ToString("yyyy-MM-dd") ?? "");

            return text;
        }

        private async Task<bool> SendWizardRest(string endpoint, object payload)
        {
            try
            {
                string output = JsonConvert.SerializeObject(payload,
                    Newtonsoft.Json.Formatting.None,
                    new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                var options = new RestClientOptions($"https://smswizardrest.challenorfinance.co.za/{endpoint}");
                var client = new RestClient(options);
                var request = new RestRequest("", Method.Post);
                request.AddHeader("accept", "application/json");
                request.AddJsonBody(output, false);

                var response = await client.ExecuteAsync(request);
                return response.IsSuccessful;
            }
            catch
            {
                return false;
            }
        }
        private async Task<string> GetApplicationIDAsync(string RecordId)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                string sql = "SELECT ApplicationID FROM Amplifin_Mandates WHERE RecordId = @RecordId";
                var empCode = await conn.QueryFirstOrDefaultAsync<string>(sql, new { RecordId = RecordId });
                return empCode;
            }
        }
        public async Task<ServiceResponse<string>> InitiateDebiCheckProcess(long applicationId, string mode, string userID)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                // 1. Get Application Data
                string sqlApp = @"SELECT * FROM ApplicationData WHERE ApplicationID = @AppID";
                var appData = await conn.QueryFirstOrDefaultAsync<AdditionalInfoFormDto>(sqlApp, new { AppID = applicationId });

                if (appData == null)
                    return new ServiceResponse<string> { Success = false, Message = "Application not found." };

                SharedModels.Classes.SystemEventLogger.Log(
                    "DEBICHECK_INITIATED",
                    "DebiCheck Process Initiated",
                    "HeroHubRest",
                    applicationId,
                    clientId: appData.Id_number,
                    user: userID ?? "System",
                    details: JsonConvert.SerializeObject(new { mode }));

                // --- 2. Check / Create Employer ---
                // Generate simplified Employer Code
                // string empCode = (appData.AmplifinEmplyer?.Length > 8 ? appData.AmplifinEmplyer.Substring(0, 8) : appData.AmplifinEmplyer) + "EMP";
                // empCode = new string(empCode.Where(char.IsLetterOrDigit).ToArray()).ToUpper();
                string sqlAppEmpl = @"SELECT        Amplifin_Employers.* FROM            Amplifin_Employers WHERE        (EmployerDesc = @Employer)";
                var empData = await conn.QueryFirstOrDefaultAsync<EmployerLookupDto>(sqlAppEmpl, new { Employer = appData.AmplifinEmplyer });
                var empReq = new AddEmployerRequest
                {
                    employer_cd = empData.EmployerCode,
                    employer_desc = appData.AmplifinEmplyer,
                    tel_no = "0000000000"
                };
                //tel_no = appData.Phone_work_number?.Replace(" ", "").Replace("-", "") ?? "0000000000"
                // Self-contained method handles DB check and insertion
                var empRes = await CreateEmployerAsync(empReq, DefaultBranchCode);
                if (!empRes.Success) return new ServiceResponse<string> { Success = false, Message = "Employer Creation Failed: " + empRes.Message };


                // --- 3. Check / Create Client ---
                string clientNo = appData.ApplicationID.ToString(); // Using ID Number as Client Number

                var clientReq = new AddClientRequest
                {
                    client_no = clientNo,
                    id_no = appData.Id_number,
                    first_name = appData.Firstname1,
                    surname = appData.Surname,
                    employer_cd = empData.EmployerCode,
                    cell_tel_no = appData.Phone_cell?.Replace(" ", "")
                };

                // Self-contained method handles DB check and insertion
                // UPDATED call passing ApplicationID
                var clientRes = await CreateClientAsync(clientReq, applicationId);
                if (!clientRes.Success) return new ServiceResponse<string> { Success = false, Message = "Client Creation Failed: " + clientRes.Message };


                // --- 4. Create Mandate ---
                // Calculate Amounts (Cents)
                long instAmtCents = (long)(appData.FinalInstallment * 100);
                decimal totalVal = appData.DealTotalValue ?? SharedModels.Classes.LoanCalculator.GetDealTotalValue(
                    appData.FinalLoanAmount.GetValueOrDefault(),
                    appData.IntrestRate.GetValueOrDefault(),
                    Convert.ToInt32(appData.FinalTerm ?? 0),
                    appData.FinalInstallment.GetValueOrDefault()
                );
                long totalAmtCents = (long)(totalVal * 100);

                // Calculate First Date
                DateTime firstDate = DateTime.Today.AddDays(2); // Default buffer
                if (int.TryParse(appData.DebitOrderDate, out int dayOfMonth))
                {
                    DateTime nextDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, dayOfMonth);
                    if (nextDate <= DateTime.Today) nextDate = nextDate.AddMonths(1);
                    firstDate = nextDate;
                }
                int collectionDay = Convert.ToInt32(appData.DoM);
                if (appData.MandateFequincy == "3") collectionDay = 0;

                string finalBranchCode = appData.Branch; // Default to what is on the app
                if (!string.IsNullOrEmpty(appData.BankName))
                {
                    try
                    {
                        // Fetch the reference list (It's small, so this is fast)
                        var bankList = await conn.QueryAsync<BankLookupDto>("SELECT Banks, BranchCode FROM BankBranchCodes");

                        // Find the bank with the lowest 'edit distance' (closest spelling)
                        var bestMatch = bankList
                            .Select(b => new
                            {
                                Bank = b,
                                Distance = ComputeLevenshteinDistance(b.Banks.ToLower(), appData.BankName.ToLower())
                            })
                            .OrderBy(x => x.Distance)
                            .FirstOrDefault();

                        // If the match is close enough (e.g. less than 5 character changes), use it
                        // This prevents "Absa" matching with "Capitec" if the user typed nonsense.
                        if (bestMatch != null && bestMatch.Distance < 5)
                        {
                            finalBranchCode = bestMatch.Bank.BranchCode;
                        }
                    }
                    catch (Exception)
                    {
                        // Fallback: If lookup fails, keep the original appData.Branch
                    }
                }
                string tracking = "03"; // Default tracking code
                if (appData.MandateFequincy == "0")
                {
                    instAmtCents = instAmtCents / 4;
                }
                if (appData.MandateFequincy == "1")
                {
                    instAmtCents = instAmtCents / 2;
                }
                if (appData.Permanent_contract.Contains("SASSA", StringComparison.OrdinalIgnoreCase))
                {
                    tracking = "15";
                }
                else
                {
                    tracking = "03";
                }

                bool enableDual = false;
                bool.TryParse(configuration["AppSettings:EnableDecemberDebiCheckDualMandate"], out enableDual);
                bool isQualifying = enableDual && (appData.DualMandate == true);
                
                if (isQualifying)
                {
                    DateTime fdd = appData.FDD ?? DateTime.Today;
                    int term = appData.FinalTerm.HasValue ? Convert.ToInt32(appData.FinalTerm.Value) : 1;
                    List<DateTime> decembers = new List<DateTime>();
                    for (int i = 0; i < term; i++)
                    {
                        DateTime dt = fdd.AddMonths(i);
                        if (dt.Month == 12)
                        {
                            decembers.Add(new DateTime(dt.Year, 12, 14));
                        }
                    }

                    if (!decembers.Any())
                    {
                        DateTime nextDec = fdd;
                        while (nextDec.Month != 12) nextDec = nextDec.AddMonths(1);
                        decembers.Add(new DateTime(nextDec.Year, 12, 14));
                    }

                    var mandateReqA = new CreateMandateRequest
                    {
                        machine = configuration.GetConnectionString("Amplifinmachine"),
                        client_no = clientNo,
                        loan_ref_no = appData.Authno.ToString() + "A",
                        first_dt = appData.FDD?.ToString("yyyyMMdd") ?? DateTime.Now.ToString("yyyyMMdd"),
                        date_adj = "4",
                        frequency = "2",
                        collection_day = collectionDay.ToString(),
                        track_cd = tracking,
                        total_amt = totalAmtCents.ToString(),
                        inst_amt = instAmtCents.ToString(),
                        max_inst_amt = Math.Round(instAmtCents * 1.5).ToString(),
                        status = "1",
                        account_type = appData.AccountType == "2" ? "0" : "1",
                        bank_acc_no = appData.AccountNo.ToString(),
                        bank_branch_cd = finalBranchCode,
                        pmt_stream = "ACOL",
                        mode = mode,
                        allow_any_cell_no = "F",
                        allow_date_chg = "T",
                        allow_tracking = "T",
                        allow_scheduling = "T",
                        UserID = userID
                    };

                    var mandateResA = await CreateMandateAsync(mandateReqA, applicationId);
                    if (!mandateResA.Success)
                    {
                        return new ServiceResponse<string> { Success = false, Message = "Mandate A Creation Failed: " + mandateResA.Message };
                    }

                    var mandateReqB = new CreateMandateRequest
                    {
                        machine = configuration.GetConnectionString("Amplifinmachine"),
                        client_no = clientNo,
                        loan_ref_no = appData.Authno.ToString() + "B",
                        first_dt = decembers[0].ToString("yyyyMMdd"),
                        date_adj = "4",
                        frequency = "2",
                        collection_day = decembers[0].Day.ToString(),
                        track_cd = "07",
                        total_amt = (decembers.Count * instAmtCents).ToString(),
                        inst_amt = instAmtCents.ToString(),
                        max_inst_amt = Math.Round(instAmtCents * 1.5).ToString(),
                        status = "1",
                        account_type = appData.AccountType == "2" ? "0" : "1",
                        bank_acc_no = appData.AccountNo.ToString(),
                        bank_branch_cd = finalBranchCode,
                        pmt_stream = "ACOL",
                        mode = mode,
                        allow_any_cell_no = "F",
                        allow_date_chg = "T",
                        allow_tracking = "T",
                        allow_scheduling = "F",
                        UserID = userID
                    };

                    var mandateResB = await CreateMandateAsync(mandateReqB, applicationId);
                    if (!mandateResB.Success)
                    {
                        return new ServiceResponse<string> { Success = false, Message = "Mandate B Creation Failed: " + mandateResB.Message };
                    }

                    if (mandateResB.Data != null && !string.IsNullOrEmpty(mandateResB.Data.record_id))
                    {
                        for (int idx = 0; idx < decembers.Count; idx++)
                        {
                            var decDate = decembers[idx];
                            var addRes = await AddInstalmentAsync(
                                mandateResB.Data.record_id,
                                clientNo,
                                decDate.ToString("yyyyMMdd"),
                                instAmtCents.ToString(),
                                "07"
                            );
                            
                            if (addRes.Success)
                            {
                                string insertSql = @"
                                    INSERT INTO Amplifin_Instalments (RecordID, InstalmentNumber, ActionDate, Amount, Status, TrackingCode, PaymentStream, Disputable, LastUpdated)
                                    VALUES (@RecordID, @InstNum, @Date, @Amount, 'ACTIVE', '07', 'ACOL', 'NONE', GETDATE())";
                                await conn.ExecuteAsync(insertSql, new {
                                    RecordID = mandateResB.Data.record_id,
                                    InstNum = idx + 1,
                                    Date = decDate,
                                    Amount = Convert.ToDecimal(instAmtCents) / 100
                                });
                            }
                        }
                    }

                    return new ServiceResponse<string>
                    {
                        Success = true,
                        Message = $"Dual DebiCheck Requests Initiated ({mode}). Mandate A: {mandateResA.Data?.record_id}, Mandate B: {mandateResB.Data?.record_id}"
                    };
                }
                else
                {
                    var mandateReq = new CreateMandateRequest
                    {
                        machine = configuration.GetConnectionString("Amplifinmachine"),
                        client_no = clientNo,
                        loan_ref_no = appData.Authno.ToString(),
                        first_dt = appData.FDD?.ToString("yyyyMMdd") ?? DateTime.Now.ToString("yyyyMMdd"),
                        date_adj = "4",
                        frequency = appData.MandateFequincy,
                        collection_day = collectionDay.ToString(),
                        track_cd = tracking,
                        total_amt = totalAmtCents.ToString(),
                        inst_amt = instAmtCents.ToString(),
                        max_inst_amt = Math.Round(instAmtCents * 1.5).ToString(),
                        status = "1",
                        account_type = appData.AccountType == "2" ? "0" : "1",
                        bank_acc_no = appData.AccountNo.ToString(),
                        bank_branch_cd = finalBranchCode,
                        pmt_stream = "ACOL",
                        mode = mode,
                        allow_any_cell_no = "F",
                        allow_date_chg = "T",
                        allow_tracking = "T",
                        allow_scheduling = "T",
                        UserID = userID
                    };

                    var mandateRes = await CreateMandateAsync(mandateReq, applicationId);

                    if (mandateRes.Success)
                    {
                        return new ServiceResponse<string> { Success = true, Message = "DebiCheck Request Initiated (" + mode + "). ID: " + mandateRes.Data.record_id };
                    }
                    else
                    {
                        return new ServiceResponse<string> { Success = false, Message = "Mandate Creation Failed: " + mandateRes.Message };
                    }
                }
            }
        }

        private DateTime GetSecondFridayOfDecember(int year)
        {
            DateTime dt = new DateTime(year, 12, 1);
            while (dt.DayOfWeek != DayOfWeek.Friday)
            {
                dt = dt.AddDays(1);
            }
            return dt.AddDays(7);
        }

        private class BankLookupDto
        {
            public string Banks { get; set; }
            public string BranchCode { get; set; }
        }

        // Algorithm to calculate string difference (Fuzzy Match)
        private int ComputeLevenshteinDistance(string s, string t)
        {
            if (string.IsNullOrEmpty(s)) return string.IsNullOrEmpty(t) ? 0 : t.Length;
            if (string.IsNullOrEmpty(t)) return s.Length;

            int n = s.Length;
            int m = t.Length;
            int[,] d = new int[n + 1, m + 1];

            for (int i = 0; i <= n; d[i, 0] = i++) { }
            for (int j = 0; j <= m; d[0, j] = j++) { }

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                }
            }
            return d[n, m];
        }

        public async Task<ServiceResponse<AmplifinApplicationEditDto>> GetApplicationDataForAmplifinAsync(long applicationId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    string sql = @"
                        SELECT ApplicationID, Firstname1, Surname, Id_number, Phone_cell, CustomerEmail,
                               AmplifinEmplyer as EmployerName, BankName, Branch, AccountNo, AccountType
                        FROM ApplicationData 
                        WHERE ApplicationID = @AppId";

                    var data = await conn.QueryFirstOrDefaultAsync<AmplifinApplicationEditDto>(sql, new { AppId = applicationId });

                    if (data == null)
                        return new ServiceResponse<AmplifinApplicationEditDto> { Success = false, Message = "Application not found." };

                    return new ServiceResponse<AmplifinApplicationEditDto> { Success = true, Data = data };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<AmplifinApplicationEditDto> { Success = false, Message = ex.Message };
            }
        }

        // 2. ORCHESTRATOR: UPDATE LOCAL DB -> SYNC TO AMPLIFIN
        public async Task<ServiceResponse<string>> UpdateApplicationAndSyncClientAsync(AmplifinApplicationEditDto appData)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    // A. Update Local Database
                    string updateSql = @"
                        UPDATE ApplicationData 
                        SET Firstname1 = @Firstname1, 
                            Surname = @Surname, 
                            Id_number = @Id_number, 
                            Phone_cell = @Phone_cell, 
                            CustomerEmail = @CustomerEmail,
                            EmployerName = @EmployerName, 
                            BankName = @BankName, 
                            Branch = @Branch, 
                            AccountNo = @AccountNo, 
                            AccountType = @AccountType
                        WHERE ApplicationID = @ApplicationID";

                    await conn.ExecuteAsync(updateSql, appData);

                    // B. Prepare Data for Amplifin Sync

                    // Generate Employer Code (Must match logic used in Create)
                    string empCode = (appData.EmployerName?.Length > 8 ? appData.EmployerName.Substring(0, 8) : appData.EmployerName) + "EMP";
                    empCode = new string(empCode.Where(char.IsLetterOrDigit).ToArray()).ToUpper();

                    // Ensure Employer Exists (Safety Check)
                    var empReq = new AddEmployerRequest
                    {
                        employer_cd = empCode,
                        employer_desc = appData.EmployerName,
                        tel_no = "0000000000" // Default if unknown
                    };
                    await CreateEmployerAsync(empReq, DefaultBranchCode); // Create or ensure exists

                    // C. Call Amplifin Edit Client Endpoint
                    var clientReq = new AddClientRequest
                    {
                        client_no = appData.Id_number, // Assumes ID is ClientNo
                        id_no = appData.Id_number,
                        first_name = appData.Firstname1,
                        surname = appData.Surname,
                        employer_cd = empCode,
                        cell_tel_no = appData.Phone_cell?.Replace(" ", "").Replace("-", ""),
                        email_address = appData.CustomerEmail
                    };

                    var amplifinResult = await EditAmplifinClientAsync(clientReq);

                    if (amplifinResult.Success)
                    {
                        return new ServiceResponse<string> { Success = true, Message = "Data updated locally and synced to Amplifin." };
                    }
                    else
                    {
                        return new ServiceResponse<string> { Success = true, Message = $"Data updated locally, but Amplifin Sync Failed: {amplifinResult.Message}" };
                    }
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        // 3. CORE API CALL: EDIT CLIENT (Ref: PDF Section 4.3.8)
        public async Task<ServiceResponse<string>> EditAmplifinClientAsync(AddClientRequest req)
        {
            try
            {
                req.guid = await GetSessionGuidAsync();
                if (string.IsNullOrEmpty(req.org_cd)) req.org_cd = DefaultOrgCode;
                if (string.IsNullOrEmpty(req.branch_cd)) req.branch_cd = DefaultBranchCode;

                var request = new RestRequest("client/edit", Method.Post);
                request.AddJsonBody(req);

                var response = await _client.ExecuteAsync(request);
                var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(response.Content);

                // 207 = Success
                bool isSuccess = result.reply_cd == "207";

                return new ServiceResponse<string>
                {
                    Success = isSuccess,
                    Message = isSuccess ? "Client Updated" : result.reply_str
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<string>> SyncInstalmentsForMandateAsync(string recordId)
        {
            try
            {
                // 1. Prepare Session
                string sessionGuid = await GetSessionGuidAsync();
                int currentInstNum = 1;
                int recordsSynced = 0;
                bool moreRecords = true;

                using (var conn = new SqlConnection(_connectionString))
                {
                    // Loop until Amplifin returns 3024 (Not Found)
                    while (moreRecords)
                    {
                        var req = new GetInstalmentRequest
                        {
                            guid = sessionGuid,
                            org_cd = DefaultOrgCode,
                            branch_cd = DefaultBranchCode,
                            record_id = recordId,
                            inst_num = currentInstNum.ToString()
                        };

                        var request = new RestRequest("instalment/get", Method.Post);
                        request.AddJsonBody(req);

                        var response = await _client.ExecuteAsync(request);
                        var result = JsonConvert.DeserializeObject<GetInstalmentResponse>(response.Content);

                        // Check specifically for "Instalment not found" (End of list)
                        if (result.reply_cd == "3024")
                        {
                            moreRecords = false;
                            break;
                        }

                        // Check for other errors
                        if (result.reply_cd != "207")
                        {
                            return new ServiceResponse<string> { Success = false, Message = $"Error on Inst {currentInstNum}: {result.reply_str}" };
                        }

                        // 2. Map Data
                        decimal amountDecimal = 0;
                        if (decimal.TryParse(result.amount, out decimal amtCents))
                        {
                            amountDecimal = amtCents / 100; // Convert cents to currency
                        }

                        DateTime? actionDate = null;
                        if (DateTime.TryParseExact(result.inst_dt, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime dtParsed))
                        {
                            actionDate = dtParsed;
                        }

                        string loanRefNo = await conn.QueryFirstOrDefaultAsync<string>(
                            "SELECT LoanRefNo FROM Amplifin_Mandates WHERE RecordID = @RecordID",
                            new { RecordID = recordId }
                        );

                        if (loanRefNo != null && loanRefNo.EndsWith("A") && actionDate.HasValue && actionDate.Value.Month == 12)
                        {
                            if (result.status != "SUSPENDED" && result.status != "CANCELLED")
                            {
                                var suspendRes = await SuspendInstalmentAsync(recordId, currentInstNum.ToString());
                                if (suspendRes.Success)
                                {
                                    result.status = "SUSPENDED";
                                }
                            }
                        }

                        // 3. UPSERT into Database (Update if exists, Insert if new)
                        string upsertSql = @"
                    MERGE INTO Amplifin_Instalments AS Target
                    USING (VALUES (@RecordID, @InstNum, @Date, @Amount, @Status, @Track, @Stream, @Dispute)) 
                        AS Source (RecordID, InstalmentNumber, ActionDate, Amount, Status, TrackingCode, PaymentStream, Disputable)
                    ON Target.RecordID = Source.RecordID AND Target.InstalmentNumber = Source.InstalmentNumber
                    WHEN MATCHED THEN
                        UPDATE SET 
                            ActionDate = Source.ActionDate, 
                            Amount = Source.Amount, 
                            Status = Source.Status,
                            TrackingCode = Source.TrackingCode,
                            PaymentStream = Source.PaymentStream,
                            Disputable = Source.Disputable,
                            LastUpdated = GETDATE()
                    WHEN NOT MATCHED THEN
                        INSERT (RecordID, InstalmentNumber, ActionDate, Amount, Status, TrackingCode, PaymentStream, Disputable, LastUpdated)
                        VALUES (Source.RecordID, Source.InstalmentNumber, Source.ActionDate, Source.Amount, Source.Status, Source.TrackingCode, Source.PaymentStream, Source.Disputable, GETDATE());";

                        await conn.ExecuteAsync(upsertSql, new
                        {
                            RecordID = recordId,
                            InstNum = currentInstNum,
                            Date = actionDate,
                            Amount = amountDecimal,
                            Status = result.status,
                            Track = result.tracking_cd,
                            Stream = result.pmt_stream,
                            Dispute = result.disputable
                        });


                        recordsSynced++;
                        currentInstNum++; // Increment to fetch next installment
                    }
                }

                return new ServiceResponse<string>
                {
                    Success = true,
                    Message = $"Successfully synced {recordsSynced} installments for Mandate {recordId}."
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<GetMandateResponse>> SyncMandateDetailsAsync(string recordId, string loanRefNo = null)
        {
            try
            {
                // 1. Prepare Request to get the latest details from Amplifin
                var req = new GetMandateRequest
                {
                    guid = await GetSessionGuidAsync(),
                    org_cd = DefaultOrgCode,
                    branch_cd = DefaultBranchCode,
                    record_id = recordId
                };

                var request = new RestRequest("mandate/get", Method.Post);
                request.AddJsonBody(req);

                // 2. Execute API Call
                var response = await _client.ExecuteAsync(request);

                if (!response.IsSuccessful || string.IsNullOrEmpty(response.Content))
                {
                    return new ServiceResponse<GetMandateResponse> { Success = false, Message = "Amplifin API Unreachable" };
                }

                var result = JsonConvert.DeserializeObject<GetMandateResponse>(response.Content);

                // 3. Handle Errors (e.g. 3023 = Mandate not found)
                if (result.reply_cd != "207")
                {
                    return new ServiceResponse<GetMandateResponse>
                    {
                        Success = false,
                        Message = $"Amplifin Error: {result.reply_str} ({result.reply_cd})"
                    };
                }

                // 4. Parse Data for SQL
                DateTime? createDate = null;
                if (DateTime.TryParseExact(result.create_dt, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime dtParsed))
                    createDate = dtParsed;

                DateTime? firstDate = null;
                if (DateTime.TryParseExact(result.first_dt, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime fdParsed))
                    firstDate = fdParsed;

                decimal maxInstAmt = decimal.TryParse(result.max_inst_amt, out decimal maxCents) ? maxCents / 100 : 0;
                decimal firstAmt = decimal.TryParse(result.first_amt, out decimal fCents) ? fCents / 100 : 0;
                decimal totalVal = decimal.TryParse(result.value, out decimal vCents) ? vCents / 100 : 0;
                decimal instVal = decimal.TryParse(result.instalment, out decimal iCents) ? iCents / 100 : 0;

                string status = (result.status == "ACTIVE") ? "Authenticated" : result.status;

                // 5. Update Database with Fallback Match Logic
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    string checkStatusSql = "SELECT ApplicationID, AuthenticationStatus, CreatedUserID FROM Amplifin_Mandates WHERE RecordID = @RecordID OR (LoanRefNo = @LoanRef AND RecordID IS NULL)";
                    var currentMandate = await conn.QueryFirstOrDefaultAsync<dynamic>(checkStatusSql, new { RecordID = recordId, LoanRef = loanRefNo ?? result.loan_ref_no });

                    // The magic happens in the ON clause: 
                    // It matches on RecordID OR (LoanRefNo if RecordID is currently NULL)
                    string sql = @"
                MERGE INTO Amplifin_Mandates AS Target
                USING (VALUES (@RecordID, @LoanRef)) AS Source (RecordID, LoanRef)
                ON (Target.RecordID = Source.RecordID) 
                   OR (Target.LoanRefNo = Source.LoanRef AND Target.RecordID IS NULL)
                WHEN MATCHED THEN
                    UPDATE SET
                        RecordID = Source.RecordID,
                        Status = @Status,
                        AuthenticationStatus = @AuthStatus,
                        CreateDate = @CreateDate,
                        FirstDate = @FirstDate,
                        DateAdjustmentRule = @DateAdj,
                        PaymentCycle = @PmtCycle,
                        MandateType = @PromType,
                        TotalAmount = @TotalVal,
                        InstalmentAmount = @InstVal,
                        MaxInstalmentAmount = @MaxInst,
                        FirstAmount = @FirstAmt,
                        CollectionDay = @CollDay,
                        TrackingCode = @TrackCd,
                        LastAuthMethod = @AuthMethod,
                        MAC = @Mac,
                        AllowTracking = @AllowTrack,
                        AllowDateChange = @AllowDate,
                        AllowMaxInstalment = @AllowMax,
                        LastUpdated = GETDATE()
                WHEN NOT MATCHED THEN
                    INSERT (ApplicationID, ClientNo, LoanRefNo, RecordID, Status, AuthenticationStatus, CreateDate, FirstDate, 
                            TotalAmount, InstalmentAmount, LastUpdated)
                    VALUES (@ClientNo, @ClientNo, Source.LoanRef, Source.RecordID, @Status, @AuthStatus, @CreateDate, @FirstDate, 
                            @TotalVal, @InstVal, GETDATE());";

                    await conn.ExecuteAsync(sql, new
                    {
                        RecordID = recordId,
                        LoanRef = loanRefNo ?? result.loan_ref_no, // Use passed Ref or API Ref
                        ClientNo = result.client_no,
                        Status = result.status,
                        AuthStatus = status,
                        CreateDate = createDate,
                        FirstDate = firstDate,
                        DateAdj = int.TryParse(result.date_adj, out int da) ? da : (int?)null,
                        PmtCycle = int.TryParse(result.pmt_cycle, out int pc) ? pc : (int?)null,
                        PromType = result.prom_type,
                        TotalVal = totalVal,
                        InstVal = instVal,
                        MaxInst = maxInstAmt,
                        FirstAmt = firstAmt,
                        CollDay = int.TryParse(result.collection_day, out int cd) ? cd : (int?)null,
                        TrackCd = result.track_cd,
                        AuthMethod = result.last_auth_method,
                        Mac = result.mac,
                        AllowTrack = result.allow_tracking == "T",
                        AllowDate = result.allow_date_chg == "T",
                        AllowMax = result.allow_max_inst == "T"
                    });

                    if (status == "Authenticated")
                    {
                        int appId = currentMandate != null ? (int)currentMandate.ApplicationID : 0;
                        if (appId == 0)
                        {
                            int.TryParse(result.client_no, out appId);
                        }
                        if (appId > 0)
                        {
                            if (currentMandate == null || currentMandate.AuthenticationStatus != "Authenticated")
                            {
                                using (var scope = _scopeFactory.CreateScope())
                                {
                                    var _appService = scope.ServiceProvider.GetRequiredService<IApplicationsInterface>();
                                    await _appService.CreateDebiCheckMandateAuditLogAsync(appId, currentMandate?.CreatedUserID ?? "System");
                                }
                            }

                            // --- SETUP DELAYED INSTALLMENTS FOR MANDATE B ---
                            string refNo = loanRefNo ?? result.loan_ref_no;
                            if (refNo != null && refNo.EndsWith("B"))
                            {
                                int instCount = await conn.QueryFirstOrDefaultAsync<int>(
                                    "SELECT COUNT(*) FROM Amplifin_Instalments WHERE RecordID = @RecordID",
                                    new { RecordID = recordId }
                                );

                                if (instCount == 0)
                                {
                                    // Fetch application data
                                    string sqlApp = "SELECT FDD, FinalTerm, FinalInstallment FROM ApplicationData WHERE ApplicationID = @AppID";
                                    var appData = await conn.QueryFirstOrDefaultAsync<dynamic>(sqlApp, new { AppID = appId });
                                    if (appData != null && appData.FinalTerm != null && appData.FDD != null)
                                    {
                                        DateTime fdd = appData.FDD;
                                        int term = appData.FinalTerm.GetType() == typeof(decimal) || appData.FinalTerm.GetType() == typeof(double) 
                                            ? Convert.ToInt32(appData.FinalTerm) 
                                            : (int)appData.FinalTerm;
                                        long instAmtCents = (long)((decimal)(appData.FinalInstallment ?? 0m) * 100);
                                        string clientNo = appId.ToString();

                                        List<DateTime> decembers = new List<DateTime>();
                                        for (int i = 0; i < term; i++)
                                        {
                                            DateTime dt = fdd.AddMonths(i);
                                            if (dt.Month == 12)
                                            {
                                                decembers.Add(new DateTime(dt.Year, 12, 14));
                                            }
                                        }

                                        if (!decembers.Any())
                                        {
                                            DateTime nextDec = fdd;
                                            while (nextDec.Month != 12) nextDec = nextDec.AddMonths(1);
                                            decembers.Add(new DateTime(nextDec.Year, 12, 14));
                                        }

                                        for (int idx = 0; idx < decembers.Count; idx++)
                                        {
                                            var decDate = decembers[idx];
                                            var addRes = await AddInstalmentAsync(
                                                recordId,
                                                clientNo,
                                                decDate.ToString("yyyyMMdd"),
                                                instAmtCents.ToString(),
                                                "07"
                                            );

                                            if (addRes.Success)
                                            {
                                                string insertSql = @"
                                                    INSERT INTO Amplifin_Instalments (RecordID, InstalmentNumber, ActionDate, Amount, Status, TrackingCode, PaymentStream, Disputable, LastUpdated)
                                                    VALUES (@RecordID, @InstNum, @Date, @Amount, 'ACTIVE', '07', 'ACOL', 'NONE', GETDATE())";
                                                await conn.ExecuteAsync(insertSql, new {
                                                    RecordID = recordId,
                                                    InstNum = idx + 1,
                                                    Date = decDate,
                                                    Amount = Convert.ToDecimal(instAmtCents) / 100
                                                });
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return new ServiceResponse<GetMandateResponse>
                {
                    Success = true,
                    Data = result,
                    Message = "Mandate details synced successfully."
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<GetMandateResponse> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<GetMandateResponse>> SyncMandateDetailsAsync_Old(string recordId)
        {
            try
            {
                // 1. Prepare Request
                var req = new GetMandateRequest
                {
                    guid = await GetSessionGuidAsync(),
                    org_cd = DefaultOrgCode,
                    branch_cd = DefaultBranchCode,
                    record_id = recordId
                };

                var request = new RestRequest("mandate/get", Method.Post);
                request.AddJsonBody(req);

                // 2. Execute API Call
                var response = await _client.ExecuteAsync(request);
                var result = JsonConvert.DeserializeObject<GetMandateResponse>(response.Content);

                // 3. Handle Errors (e.g. 3023 = Mandate not found)
                if (result.reply_cd != "207")
                {
                    return new ServiceResponse<GetMandateResponse>
                    {
                        Success = false,
                        Message = $"Amplifin Error: {result.reply_str} ({result.reply_cd})"
                    };
                }

                // 4. Parse Data for SQL
                DateTime? createDate = null;
                if (DateTime.TryParseExact(result.create_dt, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime dtParsed))
                    createDate = dtParsed;

                DateTime? firstDate = null;
                if (DateTime.TryParseExact(result.first_dt, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime fdParsed))
                    firstDate = fdParsed;

                decimal maxInstAmt = decimal.TryParse(result.max_inst_amt, out decimal maxCents) ? maxCents / 100 : 0;
                decimal firstAmt = decimal.TryParse(result.first_amt, out decimal fCents) ? fCents / 100 : 0;
                decimal totalVal = decimal.TryParse(result.value, out decimal vCents) ? vCents / 100 : 0;
                decimal instVal = decimal.TryParse(result.instalment, out decimal iCents) ? iCents / 100 : 0;
                string status = "Pending";
                if (result.status == "ACTIVE")
                {
                    status = "Authenticated";
                } // Example success logic
                else
                {
                    status = result.status;
                }
                if (result.status == "INVALID")
                {
                    return new ServiceResponse<GetMandateResponse>
                    {
                        Success = false,
                        Message = $"Mandate is invalid. Status: {result.status}"
                    };
                }


                // 5. Update Database
                using (var conn = new SqlConnection(_connectionString))
                {
                    string sql = @"
                MERGE INTO Amplifin_Mandates AS Target
                   USING (VALUES (@RecordID, @ClientNo, @LoanRef)) AS Source (RecordID, ClientNo, LoanRef)
                        ON (Target.RecordID = Source.RecordID) OR (Target.LoanRefNo = Source.LoanRef AND Target.RecordID IS NULL)
                    ON Target.RecordID = Source.RecordID
                    WHEN MATCHED THEN
                        UPDATE SET
                            RecordID = Source.RecordID,
                            Status = Source.Status,
                            LoanRefNo = Source.LoanRef, -- Update ref in case it changed
                            CreateDate = Source.CreateDate,
                            FirstDate = Source.FirstDate,
                            DateAdjustmentRule = Source.DateAdj,
                            PaymentCycle = Source.PmtCycle,
                            MandateType = Source.PromType,
                            TotalAmount = Source.TotalVal,
                            InstalmentAmount = Source.InstVal,
                            MaxInstalmentAmount = Source.MaxInst,
                            FirstAmount = Source.FirstAmt,
                            CollectionDay = Source.CollDay,
                            TrackingCode = Source.TrackCd,
                            LastAuthMethod = Source.AuthMethod,
                            MAC = Source.Mac,
                            AllowTracking = Source.AllowTrack,
                            AllowDateChange = Source.AllowDate,
                            AllowMaxInstalment = Source.AllowMax,
                            LastUpdated = GETDATE(),
                            Test = 0
                    WHEN NOT MATCHED THEN
                        INSERT (ApplicationID, ClientNo, LoanRefNo, RecordID, Status, CreateDate, FirstDate, 
                                DateAdjustmentRule, PaymentCycle, MandateType, TotalAmount, InstalmentAmount, 
                                MaxInstalmentAmount, FirstAmount, CollectionDay, TrackingCode, LastAuthMethod, 
                                MAC, AllowTracking, AllowDateChange, AllowMaxInstalment, LastUpdated, Test)
                        VALUES (Source.ClientNo, Source.ClientNo, Source.LoanRef, Source.RecordID, Source.Status, Source.CreateDate, Source.FirstDate, 
                                Source.DateAdj, Source.PmtCycle, Source.PromType, Source.TotalVal, Source.InstVal, 
                                Source.MaxInst, Source.FirstAmt, Source.CollDay, Source.TrackCd, Source.AuthMethod, 
                                Source.Mac, Source.AllowTrack, Source.AllowDate, Source.AllowMax, GETDATE(), 0);";

                    await conn.ExecuteAsync(sql, new
                    {
                        Status = result.status,
                        CreateDate = createDate,
                        ClientNo = result.client_no,
                        LoanRef = result.loan_ref_no,
                        FirstDate = firstDate,
                        DateAdj = int.TryParse(result.date_adj, out int da) ? da : (int?)null,
                        PmtCycle = int.TryParse(result.pmt_cycle, out int pc) ? pc : (int?)null,
                        PromType = result.prom_type,
                        TotalVal = totalVal,
                        InstVal = instVal,
                        MaxInst = maxInstAmt,
                        FirstAmt = firstAmt,
                        CollDay = int.TryParse(result.collection_day, out int cd) ? cd : (int?)null,
                        TrackCd = result.track_cd,
                        AuthMethod = result.last_auth_method,
                        Mac = result.mac,
                        AllowTrack = result.allow_tracking == "T",
                        AllowDate = result.allow_date_chg == "T",
                        AllowMax = result.allow_max_inst == "T",
                        RecordID = recordId,
                        AuthenticationStatus = status
                    });
                }

                return new ServiceResponse<GetMandateResponse>
                {
                    Success = true,
                    Data = result,
                    Message = "Mandate details synced successfully."
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<GetMandateResponse> { Success = false, Message = ex.Message };
            }
        }

public async Task<ServiceResponse<string>> ProcessManualJsonReplyAsync(string rawJson)
        {
            try
            {
                if (string.IsNullOrEmpty(rawJson))
                    return new ServiceResponse<string> { Success = false, Message = "JSON content is empty." };

                var jsonResponse = JObject.Parse(rawJson);
                // Look for the token regardless of whether it's wrapped in "responses" or not
                var replyToken = jsonResponse["responses"]?["GetNextReply"] ?? jsonResponse["GetNextReply"];

                List<GetNextReply> replies = new List<GetNextReply>();

                if (replyToken != null)
                {
                    // The "Magic" fix: Check if it's an array or a single object
                    if (replyToken.Type == JTokenType.Array)
                    {
                        replies = replyToken.ToObject<List<GetNextReply>>();
                    }
                    else if (replyToken.Type == JTokenType.Object)
                    {
                        replies.Add(replyToken.ToObject<GetNextReply>());
                    }
                }

                if (!replies.Any())
                    return new ServiceResponse<string> { Success = false, Message = "No valid replies found." };

                // 2. Loop through and trigger the sync logic
                using (var conn = new SqlConnection(_connectionString))
                {
                    foreach (var reply in replies)
                    {
                        if (string.IsNullOrEmpty(reply.record_id)) continue;

                        // Use the updated SyncMandateDetailsAsync with the loan_ref_no fallback
                        if (reply.inst_num != "0" && reply.inst_num != null)
                        {
                            await SyncInstalmentsForMandateAsync(reply.record_id);
                        }
                        else
                        {
                            // This uses the fallback logic we just created to find the record by LoanRefNo
                            await SyncMandateDetailsAsync(reply.record_id, reply.loan_ref_no);
                        }

                        // Standard status updates based on response_type
                        string authStatus = null;
                        string mandateStatus = null;

                        switch (reply.response_type)
                        {
                            case "555": // Authentication
                            case "557": // Realtime Success
                                if (reply.response_cd == "207") authStatus = "Authenticated";
                                break;
                            case "103":
                                if (reply.response_cd == "207") mandateStatus = "CANCELLED";
                                break;
                            case "403":
                                if (reply.response_cd == "207") mandateStatus = "ACTIVE";
                                break;
                        }

                        if (authStatus != null)
                        {
                            await conn.ExecuteAsync("UPDATE Amplifin_Mandates SET AuthenticationStatus = @Status, LastUpdated = GETDATE() WHERE RecordID = @RecID",
                                new { Status = authStatus, RecID = reply.record_id });
                        }

                        if (mandateStatus != null)
                        {
                            await conn.ExecuteAsync("UPDATE Amplifin_Mandates SET Status = @Status, LastUpdated = GETDATE() WHERE RecordID = @RecID",
                                new { Status = mandateStatus, RecID = reply.record_id });
                        }
                    }
                }

                return new ServiceResponse<string> { Success = true, Message = $"Successfully re-processed {replies.Count} replies." };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = "Manual Processing Error: " + ex.Message };
            }
        }
        public async Task<ServiceResponse<string>> SyncAllMandatesAsync()
        {
            try
            {
                string sessionGuidLive = await GetSessionGuidAsync();
                int recordsSynced = 0;
                bool moreRecords = true;
                bool isFirstCall = true; // Fix: Initialize to true so the first request restarts the cursor
                var processedRecordIds = new HashSet<string>();

                using (var conn = new SqlConnection(_connectionString))
                {
                    while (moreRecords)
                    {
                        // 1. Prepare Request
                        var req = new GetMandateRequest
                        {
                            guid = sessionGuidLive,
                            org_cd = DefaultOrgCode,
                            branch_cd = DefaultBranchCode,
                            record_id = "",
                            restart = isFirstCall ? "T" : "F"
                        };
                        string output = JsonConvert.SerializeObject(req,
                            Newtonsoft.Json.Formatting.None,
                            new JsonSerializerSettings
                            {
                                NullValueHandling = NullValueHandling.Ignore
                            });
                        var request = new RestRequest("mandate/get", Method.Post);
                        request.AddJsonBody(output);

                        var response = await _client.ExecuteAsync(request);
                        
                        // Handle potential connection issues or empty content
                        if (!response.IsSuccessful || string.IsNullOrEmpty(response.Content))
                        {
                            return new ServiceResponse<string>
                            {
                                Success = false,
                                Message = $"Sync stopped at count {recordsSynced}. API connection failed or returned empty content."
                            };
                        }

                        var result = JsonConvert.DeserializeObject<GetMandateResponse>(response.Content);

                        // If result is null, we can't parse it
                        if (result == null)
                        {
                            return new ServiceResponse<string>
                            {
                                Success = false,
                                Message = $"Sync stopped at count {recordsSynced}. Failed to deserialize API response."
                            };
                        }

                        // Check for session timeout / not logged in error (code 3000)
                        if (result.reply_cd == "3000" || result.reply_str?.Contains("User not logged in") == true)
                        {
                            // Clear static session cache to force login
                            _currentSessionGuid = "";
                            _sessionExpiry = DateTime.MinValue;

                            // Open a new session
                            sessionGuidLive = await GetSessionGuidAsync();

                            // Retry request with new guid
                            req.guid = sessionGuidLive;
                            req.org_cd = DefaultOrgCode;
                            req.branch_cd = DefaultBranchCode;
                            // Set restart to "F" because we want to continue, not reset (though cursor might reset anyway)
                            req.restart = "F"; 

                            output = JsonConvert.SerializeObject(req, Newtonsoft.Json.Formatting.None, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                            
                            var retryRequest = new RestRequest("mandate/get", Method.Post);
                            retryRequest.AddJsonBody(output);
                            
                            response = await _client.ExecuteAsync(retryRequest);
                            if (response.IsSuccessful && !string.IsNullOrEmpty(response.Content))
                            {
                                result = JsonConvert.DeserializeObject<GetMandateResponse>(response.Content);
                            }
                        }

                        // 2. Check End Condition (3023 = Mandate not found / End of list)
                        if (result == null || result.reply_cd == "3023")
                        {
                            moreRecords = false;
                            break;
                        }

                        // Check for other errors
                        if (result.reply_cd != "207")
                        {
                            // If a critical error occurs, stop the sync to prevent infinite loops or data corruption
                            return new ServiceResponse<string>
                            {
                                Success = false,
                                Message = $"Sync stopped at count {recordsSynced}. Error: {result.reply_str} ({result.reply_cd})"
                            };
                        }

                        // Check for duplicates (means the cursor has reset to the beginning on new session)
                        if (!string.IsNullOrEmpty(result.record_id) && processedRecordIds.Contains(result.record_id))
                        {
                            // We are receiving a duplicate. Skip/fast-forward past it.
                            isFirstCall = false; // Ensure next call gets next record
                            continue;
                        }

                        // Record this record_id as processed
                        if (!string.IsNullOrEmpty(result.record_id))
                        {
                            processedRecordIds.Add(result.record_id);
                        }

                        // 3. Map Data
                        DateTime? createDate = null;
                        if (DateTime.TryParseExact(result.create_dt, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime dtParsed))
                            createDate = dtParsed;

                        DateTime? firstDate = null;
                        if (DateTime.TryParseExact(result.first_dt, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime fdParsed))
                            firstDate = fdParsed;

                        decimal maxInstAmt = decimal.TryParse(result.max_inst_amt, out decimal maxCents) ? maxCents / 100 : 0;
                        decimal firstAmt = decimal.TryParse(result.first_amt, out decimal fCents) ? fCents / 100 : 0;
                        decimal totalVal = decimal.TryParse(result.value, out decimal vCents) ? vCents / 100 : 0;
                        decimal instVal = decimal.TryParse(result.instalment, out decimal iCents) ? iCents / 100 : 0;

                        // 4. UPSERT into Database
                        // We use MERGE to Update if RecordID exists, or Insert if it doesn't.
                        string sql = @"
                    MERGE INTO Amplifin_Mandates AS Target
                    USING (VALUES (@RecordID, @ClientNo, @LoanRef, @Status, @CreateDate, @FirstDate, @DateAdj, 
                                   @PmtCycle, @PromType, @TotalVal, @InstVal, @MaxInst, @FirstAmt, @CollDay, 
                                   @TrackCd, @AuthMethod, @Mac, @AllowTrack, @AllowDate, @AllowMax)) 
                        AS Source (RecordID, ClientNo, LoanRef, Status, CreateDate, FirstDate, DateAdj, 
                                   PmtCycle, PromType, TotalVal, InstVal, MaxInst, FirstAmt, CollDay, 
                                   TrackCd, AuthMethod, Mac, AllowTrack, AllowDate, AllowMax)
                    ON Target.RecordID = Source.RecordID
                    WHEN MATCHED THEN
                        UPDATE SET 
                            Status = Source.Status,
                            LoanRefNo = Source.LoanRef, -- Update ref in case it changed
                            CreateDate = Source.CreateDate,
                            FirstDate = Source.FirstDate,
                            DateAdjustmentRule = Source.DateAdj,
                            PaymentCycle = Source.PmtCycle,
                            MandateType = Source.PromType,
                            TotalAmount = Source.TotalVal,
                            InstalmentAmount = Source.InstVal,
                            MaxInstalmentAmount = Source.MaxInst,
                            FirstAmount = Source.FirstAmt,
                            CollectionDay = Source.CollDay,
                            TrackingCode = Source.TrackCd,
                            LastAuthMethod = Source.AuthMethod,
                            MAC = Source.Mac,
                            AllowTracking = Source.AllowTrack,
                            AllowDateChange = Source.AllowDate,
                            AllowMaxInstalment = Source.AllowMax,
                            LastUpdated = GETDATE(),
                            Test = 0
                    WHEN NOT MATCHED THEN
                        INSERT (ApplicationID, ClientNo, LoanRefNo, RecordID, Status, CreateDate, FirstDate, 
                                DateAdjustmentRule, PaymentCycle, MandateType, TotalAmount, InstalmentAmount, 
                                MaxInstalmentAmount, FirstAmount, CollectionDay, TrackingCode, LastAuthMethod, 
                                MAC, AllowTracking, AllowDateChange, AllowMaxInstalment, LastUpdated, Test)
                        VALUES (Source.ClientNo, Source.ClientNo, Source.LoanRef, Source.RecordID, Source.Status, Source.CreateDate, Source.FirstDate, 
                                Source.DateAdj, Source.PmtCycle, Source.PromType, Source.TotalVal, Source.InstVal, 
                                Source.MaxInst, Source.FirstAmt, Source.CollDay, Source.TrackCd, Source.AuthMethod, 
                                Source.Mac, Source.AllowTrack, Source.AllowDate, Source.AllowMax, GETDATE(), 0);";

                        await conn.ExecuteAsync(sql, new
                        {
                            RecordID = result.record_id,
                            ClientNo = result.client_no,
                            LoanRef = result.loan_ref_no,
                            Status = result.status,
                            CreateDate = createDate,
                            FirstDate = firstDate,
                            DateAdj = int.TryParse(result.date_adj, out int da) ? da : (int?)null,
                            PmtCycle = int.TryParse(result.pmt_cycle, out int pc) ? pc : (int?)null,
                            PromType = result.prom_type,
                            TotalVal = totalVal,
                            InstVal = instVal,
                            MaxInst = maxInstAmt,
                            FirstAmt = firstAmt,
                            CollDay = int.TryParse(result.collection_day, out int cd) ? cd : (int?)null,
                            TrackCd = result.track_cd,
                            AuthMethod = result.last_auth_method,
                            Mac = result.mac,
                            AllowTrack = result.allow_tracking == "T",
                            AllowDate = result.allow_date_chg == "T",
                            AllowMax = result.allow_max_inst == "T"
                        });

                        recordsSynced++;
                        isFirstCall = false; // Ensure subsequent calls use restart="F"
                    }
                }

                return new ServiceResponse<string>
                {
                    Success = true,
                    Message = $"Sync Complete. Total Mandates Processed: {recordsSynced}"
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<List<AmplifinMandateDto>>> GetMandatesAsync()
        {
            try
            {
                using (IDbConnection conn = new SqlConnection(_connectionString))
                {
                    // Updated SQL to Join Amplifin_Clients
                    string sql = @"
                SELECT 
                    m.ID, 
                    m.ApplicationID, 
                    m.ClientNo, 
                    m.LoanRefNo, 
                    m.RecordID, 
                    m.InstalmentAmount, 
                    m.TotalAmount, 
                    m.FirstDate, 
                    m.Frequency, 
                    m.Status, 
                    m.AuthenticationStatus, 
                    m.DateCreated, 
                    m.LastUpdated,
                    c.FirstName,
                    c.Surname,
                    c.IDNumber
                FROM Amplifin_Mandates m
                LEFT JOIN Amplifin_Clients c ON m.ClientNo = c.ClientNo
                ORDER BY m.DateCreated DESC";

                    var mandates = await conn.QueryAsync<AmplifinMandateDto>(sql);

                    return new ServiceResponse<List<AmplifinMandateDto>>
                    {
                        Success = true,
                        Data = mandates.ToList()
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<AmplifinMandateDto>> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<List<AmplifinInstallmentDto>>> GetInstallmentsAsync(string recordId)
        {
            try
            {
                using (IDbConnection conn = new SqlConnection(_connectionString))
                {
                    string sql = @"
                        SELECT 
                            ID, RecordID, InstalmentNumber, ActionDate, Amount, 
                            Status, TrackingCode, PaymentStream, Disputable
                        FROM Amplifin_Instalments
                        WHERE RecordID = @RecordID
                        ORDER BY InstalmentNumber ASC";

                    var installments = await conn.QueryAsync<AmplifinInstallmentDto>(sql, new { RecordID = recordId });

                    return new ServiceResponse<List<AmplifinInstallmentDto>>
                    {
                        Success = true,
                        Data = installments.ToList()
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<AmplifinInstallmentDto>> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<string>> GetAllInstallmentsAsync()
        {
            try
            {
                IEnumerable<AmplifinMandateDto> mandates;

                // Use Dapper (conn.QueryAsync) instead of SqlDataReader.
                // It automatically handles NULLs by mapping them to default values or nulls in your DTO.
                using (var connection = new SqlConnection(_connectionString))
                {
                    string ssql = "SELECT ApplicationID, ClientNo, LoanRefNo, RecordID FROM Amplifin_Mandates";
                    ssql = @"SELECT   distinct     Amplifin_Mandates.ApplicationID, Amplifin_Mandates.ClientNo, Amplifin_Mandates.LoanRefNo, Amplifin_Mandates.RecordID
FROM            Amplifin_Mandates LEFT OUTER JOIN
                         Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID
WHERE        NOT((Amplifin_Mandates.RecordID IS NULL))";
                    mandates = await connection.QueryAsync<AmplifinMandateDto>(ssql);
                }

                // Loop through the results
                foreach (var manifest in mandates)
                {
                    // Ensure RecordID is valid before calling the sync
                    if (!string.IsNullOrEmpty(manifest.RecordID))
                    {
                        await SyncInstalmentsForMandateAsync(manifest.RecordID);
                    }
                }

                return new ServiceResponse<string>
                {
                    Success = true,
                    Data = "All installments Pulled."
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<List<TrackingManifestDto>>> GetAllTrackingManifestsAsync()
        {
            try
            {
                using (IDbConnection conn = new SqlConnection(_connectionString))
                {
                    // Note: Aliases added (AS FullFirstName, etc.) to match DTO properties automatically
                    string sql = @"
                SELECT 
                    Amplifin_Mandates.RecordID, 
                    Amplifin_Mandates.ClientNo, 
                    Amplifin_Mandates.LoanRefNo, 
                    Amplifin_Mandates.InstalmentAmount, 
                    Amplifin_Mandates.TotalAmount, 
                    Amplifin_Mandates.FirstDate, 
                    Amplifin_Mandates.Status AS MandateStatus, 
                    Amplifin_Instalments.Status AS InstallmentStatus, 
                    Amplifin_Instalments.InstalmentNumber, 
                    Amplifin_Instalments.ActionDate, 
                    data.Name, 
                    data.[Full First Name] AS FullFirstName, 
                    data.Surname, 
                    data.ID_No AS IDNumber, 
                    data.Cell, 
                    data.Tel_Home AS TelHome, 
                    data.Tel_Work AS TelWork,
                    data.Acc,
                    data.CrCtrlr
                FROM Amplifin_Mandates 
                INNER JOIN Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID 
                LEFT OUTER JOIN data ON Amplifin_Mandates.LoanRefNo = data.Auth_No
                GROUP BY 
                    Amplifin_Mandates.RecordID, Amplifin_Mandates.ClientNo, Amplifin_Mandates.LoanRefNo, 
                    Amplifin_Mandates.InstalmentAmount, Amplifin_Mandates.TotalAmount, Amplifin_Mandates.FirstDate, 
                    Amplifin_Mandates.Status, Amplifin_Instalments.Status, Amplifin_Instalments.InstalmentNumber, 
                    Amplifin_Instalments.ActionDate, data.Name, data.[Full First Name], data.Surname, 
                    data.ID_No, data.Cell, data.Tel_Home, data.Tel_Work, data.Acc, data.CrCtrlr
                HAVING 
                    (Amplifin_Mandates.Status <> 'CANCELLED') AND 
                    (Amplifin_Mandates.Status <> 'STOPPED') AND 
                    (Amplifin_Mandates.Status <> 'INVALID') AND 
                    (Amplifin_Instalments.Status = 'TRACKING')";

                    var result = await conn.QueryAsync<TrackingManifestDto>(sql);

                    return new ServiceResponse<List<TrackingManifestDto>>
                    {
                        Success = true,
                        Data = result.ToList()
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<TrackingManifestDto>> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<List<IncompleteInstallmentDto>>> GetIncompleteInstallmentsAsync()
        {
            try
            {
                using (IDbConnection conn = new SqlConnection(_connectionString))
                {
                    // Note: 'AS Expr1' renamed to 'AS InstallmentStatus' for auto-mapping
                    string sql = @"
                SELECT 
                    Amplifin_Mandates.RecordID, 
                    Amplifin_Mandates.ClientNo, 
                    Amplifin_Mandates.LoanRefNo, 
                    Amplifin_Mandates.InstalmentAmount, 
                    Amplifin_Mandates.TotalAmount, 
                    Amplifin_Mandates.FirstDate, 
                    Amplifin_Mandates.Status AS MandateStatus, 
                    Amplifin_Instalments.Status AS InstallmentStatus, 
                    Amplifin_Instalments.InstalmentNumber, 
                    Amplifin_Instalments.ActionDate, 
                    data.Name, 
                    data.[Full First Name] AS FullFirstName, 
                    data.Surname, 
                    data.ID_No AS IDNumber, 
                    data.Cell, 
                    data.Tel_Home AS TelHome, 
                    data.Tel_Work AS TelWork,
                    data.Acc,
                    data.CrCtrlr
                FROM Amplifin_Mandates 
                INNER JOIN Amplifin_Instalments ON Amplifin_Mandates.RecordID = Amplifin_Instalments.RecordID 
                LEFT OUTER JOIN data ON Amplifin_Mandates.LoanRefNo = data.Auth_No
                WHERE (Amplifin_Instalments.ActionDate >= DATEADD(day, -30, GETDATE()))
                GROUP BY 
                    Amplifin_Mandates.RecordID, Amplifin_Mandates.ClientNo, Amplifin_Mandates.LoanRefNo, 
                    Amplifin_Mandates.InstalmentAmount, Amplifin_Mandates.TotalAmount, Amplifin_Mandates.FirstDate, 
                    Amplifin_Mandates.Status, Amplifin_Instalments.Status, Amplifin_Instalments.InstalmentNumber, 
                    Amplifin_Instalments.ActionDate, data.Name, data.[Full First Name], data.Surname, 
                    data.ID_No, data.Cell, data.Tel_Home, data.Tel_Work, data.Acc, data.CrCtrlr
                HAVING 
                    (Amplifin_Mandates.Status <> 'CANCELLED') AND 
                    (Amplifin_Mandates.Status <> 'STOPPED') AND 
                    (Amplifin_Mandates.Status <> 'INVALID') AND 
                    (Amplifin_Instalments.Status = 'INCOMPLETE')
                ORDER BY Amplifin_Instalments.ActionDate";

                    var result = await conn.QueryAsync<IncompleteInstallmentDto>(sql);

                    return new ServiceResponse<List<IncompleteInstallmentDto>>
                    {
                        Success = true,
                        Data = result.ToList()
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<IncompleteInstallmentDto>> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<string>> SyncAllEmployersAsync()
        {
            try
            {
                // 1. Ensure we have a valid session
                string sessionGuid = await GetSessionGuidAsync();

                // 2. Initialize loop variables
                bool moreRecords = true;
                string restartFlag = "T"; // Start by resetting the cursor [cite: 3068]
                int count = 0;

                using (var conn = new SqlConnection(_connectionString))
                {
                    while (moreRecords)
                    {
                        // 3. Prepare the request
                        var req = new GetEmployerRequest
                        {
                            guid = sessionGuid,
                            org_cd = DefaultOrgCode,
                            branch_cd = DefaultBranchCode,
                            employer_cd = "", // Leave empty to iterate [cite: 3065]
                            Restart = restartFlag
                        };

                        var request = new RestRequest("employer/get", Method.Post);
                        request.AddJsonBody(req);

                        // 4. Execute API Call
                        var response = await _client.ExecuteAsync(request);

                        // Handle potential HTTP or serialization errors
                        if (!response.IsSuccessful || string.IsNullOrEmpty(response.Content))
                            return new ServiceResponse<string> { Success = false, Message = "API connection failed or returned empty content." };

                        var result = JsonConvert.DeserializeObject<GetEmployerResponse>(response.Content);

                        // 5. Check API Logic
                        // Code 3022 means "Employer not found" / End of list [cite: 3067]
                        if (result.reply_cd == "3022")
                        {
                            moreRecords = false;
                            break;
                        }

                        // Code 207 means Success
                        if (result.reply_cd == "207")
                        {
                            // 6. Save to Local DB (Upsert: Update if exists, Insert if new)
                            // Note: Assuming table Amplifin_Employers exists based on your CreateEmployerAsync code
                            string checkSql = "SELECT ID FROM Amplifin_Employers WHERE EmployerCode = @Ec";
                            var existingId = await conn.QueryFirstOrDefaultAsync<int?>(checkSql, new { Ec = result.employer_cd });

                            if (existingId.HasValue)
                            {
                                // Update existing record
                                string updateSql = @"UPDATE Amplifin_Employers 
                                             SET EmployerDesc = @Desc, 
                                                 BranchCode = @Bc
                                             WHERE ID = @Id";
                                await conn.ExecuteAsync(updateSql, new
                                {
                                    Desc = result.employer_desc,
                                    Bc = DefaultBranchCode,
                                    Id = existingId
                                });
                            }
                            else
                            {
                                // Insert new record
                                string insertSql = @"INSERT INTO Amplifin_Employers (EmployerCode, EmployerDesc, BranchCode, AmplifinReplyString) 
                                             VALUES (@Ec, @Desc, @Bc, @Rep)";
                                await conn.ExecuteAsync(insertSql, new
                                {
                                    Ec = result.employer_cd,
                                    Desc = result.employer_desc,
                                    Bc = DefaultBranchCode,
                                    Rep = result.reply_str
                                });
                            }

                            count++;
                            // Important: Set restart to "F" for subsequent calls to get the *next* record
                            restartFlag = "F";
                        }
                        else
                        {
                            // If we hit an unexpected error (not 207 and not 3022), stop and report.
                            return new ServiceResponse<string> { Success = false, Message = $"Error on record {count + 1}: {result.reply_str} ({result.reply_cd})" };
                        }
                    }
                }

                return new ServiceResponse<string> { Success = true, Message = $"Sync Complete. Total Employers processed: {count}" };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<List<EmployerLookupDto>>> GetLocalEmployersAsync()
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    // Selects the necessary fields and orders them alphabetically for the dropdown
                    string sql = @"
                SELECT 
                    ID as Id, 
                    EmployerCode, 
                    EmployerDesc 
                FROM Amplifin_Employers 
                WHERE BranchCode = '9535'
                ORDER BY EmployerDesc";

                    var result = await conn.QueryAsync<EmployerLookupDto>(sql);

                    return new ServiceResponse<List<EmployerLookupDto>>
                    {
                        Success = true,
                        Data = result.ToList()
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<List<EmployerLookupDto>>
                {
                    Success = false,
                    Message = ex.Message
                };
            }
        }

        public async Task<ServiceResponse<string>> UploadSignedMandateAsync(long applicationId, string recordId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    // Step 2: Fetch the URL from ApplicationFiles
                    string sql = @"SELECT URL FROM ApplicationFiles 
                           WHERE DocumentType = 'CFDebitformSigned' 
                           AND ApplicationID = @AppID";
                    var fileUrl = await conn.QueryFirstOrDefaultAsync<string>(sql, new { AppID = applicationId });

                    if (string.IsNullOrEmpty(fileUrl))
                        return new ServiceResponse<string> { Success = false, Message = "Signed mandate file not found." };

                    // Fetch and encode the file
                    byte[] fileBytes = await System.IO.File.ReadAllBytesAsync(fileUrl); // Ensure the path is accessible
                    string base64Doc = Convert.ToBase64String(fileBytes);

                    var req = new
                    {
                        guid = await GetSessionGuidAsync(),
                        org_cd = DefaultOrgCode,
                        branch_cd = DefaultBranchCode,
                        category = "Mandate",
                        document_name = $"Signed_Mandate_{applicationId}.pdf",
                        encoded_doc = base64Doc,
                        content_type = "application/pdf",
                        record_id = recordId,
                        client_no = "" // Optional if record_id is provided
                    };

                    var request = new RestRequest("document/upload", Method.Post);
                    request.AddJsonBody(req);

                    var response = await _client.ExecuteAsync(request);
                    var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(response.Content);

                    return new ServiceResponse<string>
                    {
                        Success = result.reply_cd == "207",
                        Message = result.reply_str
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<string>> GetNextAuthNoAsync()
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    // Atomically increment and output the new sequence number
                    string sql = "UPDATE [SEQNUMBERS] SET [AuthNo] = COALESCE([AuthNo], 0) + 1 OUTPUT INSERTED.[AuthNo]";
                    var nextVal = await conn.QuerySingleAsync<long>(sql);
                    return new ServiceResponse<string>
                    {
                        Success = true,
                        Data = nextVal.ToString(),
                        Message = "Authorization Number generated successfully."
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string>
                {
                    Success = false,
                    Message = "Failed to generate Authorization Number: " + ex.Message
                };
            }
        }

        public async Task<ServiceResponse<string>> CancelMandateAsync(long applicationId, string recordId, string? userId = null)
        {
            var serviceResponse = new ServiceResponse<string>();
            try
            {
                string guid = await GetSessionGuidAsync();

                var cancelReq = new CancelMandateRequest
                {
                    guid = guid,
                    org_cd = DefaultOrgCode,
                    branch_cd = DefaultBranchCode,
                    record_id = recordId,
                    cancel_auth_req = "F",
                    mode = "Online"
                };

                string requestPayload = JsonConvert.SerializeObject(cancelReq);

                var request = new RestRequest("mandate/cancel", Method.Post);
                request.AddJsonBody(cancelReq);
                request.Timeout = TimeSpan.FromSeconds(30);

                var response = await _client.ExecuteAsync(request);
                string responsePayload = response.Content ?? "";

                if (!response.IsSuccessful)
                {
                    string errorMsg = $"HTTP Error: {response.StatusCode} - {response.ErrorMessage}";
                    await WriteToDbLogAmplifin($"Mandate Cancellation Failed for RecordID: {recordId}. Request: {requestPayload}. Response: {responsePayload}. Error: {errorMsg}", "MandateCancellationFailure", applicationId);

                    using (var conn = new SqlConnection(_connectionString))
                    {
                        await conn.ExecuteAsync(
                            "UPDATE Amplifin_Mandates SET Status = 'CancellationPending', LastUpdated = GETDATE() WHERE RecordID = @RecordID", 
                            new { RecordID = recordId });
                    }

                    serviceResponse.Success = false;
                    serviceResponse.Message = errorMsg;
                    return serviceResponse;
                }

                var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(responsePayload);

                if (result == null)
                {
                    string errorMsg = "Failed to deserialize Amplifin cancellation response.";
                    await WriteToDbLogAmplifin($"Mandate Cancellation Failed for RecordID: {recordId}. Request: {requestPayload}. Response: {responsePayload}. Error: {errorMsg}", "MandateCancellationFailure", applicationId);

                    using (var conn = new SqlConnection(_connectionString))
                    {
                        await conn.ExecuteAsync(
                            "UPDATE Amplifin_Mandates SET Status = 'CancellationPending', LastUpdated = GETDATE() WHERE RecordID = @RecordID", 
                            new { RecordID = recordId });
                    }

                    serviceResponse.Success = false;
                    serviceResponse.Message = errorMsg;
                    return serviceResponse;
                }

                bool isSuccess = result.reply_cd == "207" || 
                                 (result.reply_str != null && result.reply_str.Contains("already cancelled", StringComparison.OrdinalIgnoreCase));

                if (isSuccess)
                {
                    using (var conn = new SqlConnection(_connectionString))
                    {
                        await conn.ExecuteAsync(
                            "UPDATE Amplifin_Mandates SET Status = 'CANCELLED', AuthenticationStatus = 'CANCELLED', AmplifinReplyCode = @RepCode, AmplifinReplyString = @RepStr, LastUpdated = GETDATE() WHERE RecordID = @RecordID", 
                            new { RecordID = recordId, RepCode = result.reply_cd, RepStr = result.reply_str });
                    }

                    await WriteToDbLogAmplifin($"Mandate Cancellation Succeeded for RecordID: {recordId}. Request: {requestPayload}. Response: {responsePayload}", "MandateCancellationSuccess", applicationId);

                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var _appService = scope.ServiceProvider.GetRequiredService<IApplicationsInterface>();
                        await _appService.CreateProgressLogEntryAsync(new ApplicationProgressLogDto
                        {
                            ApplicationID = applicationId,
                            StepName = "Amplifin",
                            StartDate = DateTime.Now,
                            Status = "Cancelled",
                            Notes = $"Mandate {recordId} cancelled via API: {result.reply_str}",
                            UserID = userId ?? "System"
                        });
                    }

                    serviceResponse.Success = true;
                    serviceResponse.Data = result.reply_str;
                    serviceResponse.Message = "Mandate cancelled successfully.";

                    SharedModels.Classes.SystemEventLogger.Log(
                        "MANDATE_CANCELLED",
                        "DebiCheck Mandate Cancelled",
                        "HeroHubRest",
                        applicationId,
                        user: userId ?? "System",
                        details: JsonConvert.SerializeObject(new { recordId, result.reply_cd, result.reply_str }));
                }
                else
                {
                    string errorMsg = $"Amplifin API Error: {result.reply_str} ({result.reply_cd})";
                    await WriteToDbLogAmplifin($"Mandate Cancellation Failed for RecordID: {recordId}. Request: {requestPayload}. Response: {responsePayload}. Error: {errorMsg}", "MandateCancellationFailure", applicationId);

                    bool isPermanent = result.reply_cd == "3023" || result.reply_cd == "3205";

                    using (var conn = new SqlConnection(_connectionString))
                    {
                        string newStatus = isPermanent ? "CANCELLED" : "CancellationPending";
                        await conn.ExecuteAsync(
                            "UPDATE Amplifin_Mandates SET Status = @Status, AmplifinReplyCode = @RepCode, AmplifinReplyString = @RepStr, LastUpdated = GETDATE() WHERE RecordID = @RecordID", 
                            new { Status = newStatus, RepCode = result.reply_cd, RepStr = result.reply_str, RecordID = recordId });
                    }

                    serviceResponse.Success = false;
                    serviceResponse.Message = errorMsg;
                }
            }
            catch (Exception ex)
            {
                string errorMsg = $"Exception in CancelMandateAsync: {ex.Message}";
                await WriteToDbLogAmplifin($"Mandate Cancellation Exception for RecordID: {recordId}. Error: {errorMsg}", "MandateCancellationException", applicationId);

                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.ExecuteAsync(
                        "UPDATE Amplifin_Mandates SET Status = 'CancellationPending', LastUpdated = GETDATE() WHERE RecordID = @RecordID", 
                        new { RecordID = recordId });
                }

                serviceResponse.Success = false;
                serviceResponse.Message = errorMsg;
            }
            return serviceResponse;
        }

        public async Task<ServiceResponse<string>> CancelMandateByApplicationAsync(long applicationId, string? userId = null)
        {
            var serviceResponse = new ServiceResponse<string>();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    string sql = @"
                        SELECT RecordID, LoanRefNo, Status, AuthenticationStatus
                        FROM Amplifin_Mandates
                        WHERE ApplicationID = @ApplicationID
                          AND Status NOT IN ('CANCELLED', 'INVALID', 'COMPLETE', 'STOPPED', 'Cancled')";

                    var mandates = await conn.QueryAsync<dynamic>(sql, new { ApplicationID = applicationId });

                    if (mandates == null || !mandates.Any())
                    {
                        serviceResponse.Success = true;
                        serviceResponse.Message = "No active mandates found for this application.";
                        return serviceResponse;
                    }

                    int successCount = 0;
                    int failCount = 0;

                    foreach (var item in mandates)
                    {
                        string recordId = item.RecordID;
                        string loanRefNo = item.LoanRefNo;

                        if (string.IsNullOrEmpty(recordId))
                        {
                            var syncResult = await SyncMandateDetailsAsync(null, loanRefNo);
                            if (syncResult.Success && syncResult.Data != null && !string.IsNullOrEmpty(syncResult.Data.record_id))
                            {
                                recordId = syncResult.Data.record_id;
                            }
                            else
                            {
                                if (syncResult.Message != null && syncResult.Message.Contains("3023"))
                                {
                                    await conn.ExecuteAsync(
                                        "UPDATE Amplifin_Mandates SET Status = 'CANCELLED', AuthenticationStatus = 'CANCELLED', LastUpdated = GETDATE() WHERE LoanRefNo = @Ref AND RecordID IS NULL", 
                                        new { Ref = loanRefNo });
                                    successCount++;
                                    continue;
                                }

                                await conn.ExecuteAsync(
                                    "UPDATE Amplifin_Mandates SET Status = 'CancellationPending', LastUpdated = GETDATE() WHERE LoanRefNo = @Ref AND RecordID IS NULL", 
                                    new { Ref = loanRefNo });
                                failCount++;
                                continue;
                            }
                        }

                        var cancelRes = await CancelMandateAsync(applicationId, recordId, userId);
                        if (cancelRes.Success)
                        {
                            successCount++;
                        }
                        else
                        {
                            failCount++;
                        }
                    }

                    serviceResponse.Success = failCount == 0;
                    serviceResponse.Message = $"Mandate cancellation initiated. Succeeded: {successCount}, Failed/Pending: {failCount}";
                }
            }
            catch (Exception ex)
            {
                serviceResponse.Success = false;
                serviceResponse.Message = $"Error in CancelMandateByApplicationAsync: {ex.Message}";
            }
            return serviceResponse;
        }

        public async Task<ServiceResponse<string>> RetryPendingCancellationsAsync()
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    string sql = @"
                        SELECT ApplicationID, RecordID, LoanRefNo 
                        FROM Amplifin_Mandates 
                        WHERE Status = 'CancellationPending'";

                    var pending = await conn.QueryAsync<dynamic>(sql);

                    if (pending == null || !pending.Any())
                    {
                        return new ServiceResponse<string>
                        {
                            Success = true,
                            Data = "No pending cancellations to retry."
                        };
                    }

                    int successCount = 0;
                    int failCount = 0;

                    foreach (var item in pending)
                    {
                        long appId = item.ApplicationID;
                        string recId = item.RecordID;
                        string refNo = item.LoanRefNo;

                        if (string.IsNullOrEmpty(recId))
                        {
                            var syncResult = await SyncMandateDetailsAsync(null, refNo);
                            if (syncResult.Success && syncResult.Data != null && !string.IsNullOrEmpty(syncResult.Data.record_id))
                            {
                                recId = syncResult.Data.record_id;
                            }
                            else
                            {
                                if (syncResult.Message != null && syncResult.Message.Contains("3023"))
                                {
                                    await conn.ExecuteAsync(
                                        "UPDATE Amplifin_Mandates SET Status = 'CANCELLED', AuthenticationStatus = 'CANCELLED', LastUpdated = GETDATE() WHERE LoanRefNo = @Ref AND RecordID IS NULL", 
                                        new { Ref = refNo });
                                    successCount++;
                                    continue;
                                }
                                failCount++;
                                continue;
                            }
                        }

                        var cancelRes = await CancelMandateAsync(appId, recId);
                        if (cancelRes.Success)
                        {
                            successCount++;
                        }
                        else
                        {
                            failCount++;
                        }
                    }

                    return new ServiceResponse<string>
                    {
                        Success = true,
                        Data = $"Processed {pending.Count()} pending cancellations. Success: {successCount}, Failed: {failCount}"
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string>
                {
                    Success = false,
                    Message = $"RetryPendingCancellations failed: {ex.Message}"
                };
            }
        }

        public async Task<ServiceResponse<string>> SuspendInstalmentAsync(string recordId, string instNum)
        {
            try
            {
                string sessionGuid = await GetSessionGuidAsync();
                var req = new
                {
                    guid = sessionGuid,
                    org_cd = DefaultOrgCode,
                    branch_cd = DefaultBranchCode,
                    record_id = recordId,
                    inst_num = instNum
                };

                var request = new RestRequest("instalment/suspend", Method.Post);
                request.AddJsonBody(req);

                var response = await _client.ExecuteAsync(request);
                if (response.IsSuccessful && !string.IsNullOrEmpty(response.Content))
                {
                    var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(response.Content);
                    if (result.reply_cd == "207")
                    {
                        return new ServiceResponse<string> { Success = true, Message = result.reply_str };
                    }
                    return new ServiceResponse<string> { Success = false, Message = result.reply_str };
                }
                return new ServiceResponse<string> { Success = false, Message = "Amplifin API error" };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<string>> AddInstalmentAsync(string recordId, string clientNo, string actionDt, string instAmtCents, string trackCd)
        {
            try
            {
                string sessionGuid = await GetSessionGuidAsync();
                var req = new
                {
                    guid = sessionGuid,
                    machine = configuration.GetConnectionString("Amplifinmachine") ?? "API-Server",
                    record_id = recordId,
                    client_no = clientNo,
                    action_dt = actionDt,
                    cycle_dt = actionDt,
                    inst_amt = instAmtCents,
                    date_adj = "4",
                    track_cd = trackCd,
                    pmt_stream = "ACOL"
                };

                var request = new RestRequest("instalment/add", Method.Post);
                request.AddJsonBody(req);

                var response = await _client.ExecuteAsync(request);
                if (response.IsSuccessful && !string.IsNullOrEmpty(response.Content))
                {
                    var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(response.Content);
                    if (result.reply_cd == "207")
                    {
                        return new ServiceResponse<string> { Success = true, Message = result.reply_str };
                    }
                    return new ServiceResponse<string> { Success = false, Message = result.reply_str };
                }
                return new ServiceResponse<string> { Success = false, Message = "Amplifin API error" };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<string>> ReactivateInstalmentAsync(string recordId, string instNum, string newActionDt)
        {
            try
            {
                string sessionGuid = await GetSessionGuidAsync();
                var req = new
                {
                    guid = sessionGuid,
                    org_cd = DefaultOrgCode,
                    branch_cd = DefaultBranchCode,
                    record_id = recordId,
                    inst_num = instNum,
                    new_action_dt = newActionDt,
                    new_track_cd = "07"
                };

                var request = new RestRequest("instalment/edit", Method.Post);
                request.AddJsonBody(req);

                var response = await _client.ExecuteAsync(request);
                if (response.IsSuccessful && !string.IsNullOrEmpty(response.Content))
                {
                    var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(response.Content);
                    if (result.reply_cd == "207")
                    {
                        using (var conn = new SqlConnection(_connectionString))
                        {
                            string sql = @"
                                UPDATE Amplifin_Instalments 
                                SET Status = 'ACTIVE', ActionDate = @NewDate, LastUpdated = GETDATE() 
                                WHERE RecordID = @RecordID AND InstalmentNumber = @InstNum";
                            
                            DateTime? newDateParsed = null;
                            if (DateTime.TryParseExact(newActionDt, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime dtParsed))
                            {
                                newDateParsed = dtParsed;
                            }
                            
                            await conn.ExecuteAsync(sql, new {
                                NewDate = newDateParsed,
                                RecordID = recordId,
                                InstNum = Convert.ToInt32(instNum)
                            });
                        }
                        return new ServiceResponse<string> { Success = true, Message = result.reply_str };
                    }
                    return new ServiceResponse<string> { Success = false, Message = result.reply_str };
                }
                return new ServiceResponse<string> { Success = false, Message = "Amplifin API error" };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }

        public async Task<ServiceResponse<string>> UpdateTrackingCodeAsync(string recordId, string instNum, string newTrackCd)
        {
            try
            {
                string sessionGuid = await GetSessionGuidAsync();
                var req = new
                {
                    guid = sessionGuid,
                    org_cd = DefaultOrgCode,
                    branch_cd = DefaultBranchCode,
                    record_id = recordId,
                    inst_num = instNum,
                    new_track_cd = newTrackCd
                };

                var request = new RestRequest("instalment/edit", Method.Post);
                request.AddJsonBody(req);

                var response = await _client.ExecuteAsync(request);
                if (response.IsSuccessful && !string.IsNullOrEmpty(response.Content))
                {
                    var result = JsonConvert.DeserializeObject<AmplifinBaseResponse>(response.Content);
                    if (result.reply_cd == "207")
                    {
                        using (var conn = new SqlConnection(_connectionString))
                        {
                            string sql = @"
                                UPDATE Amplifin_Instalments 
                                SET TrackingCode = @NewTrackCd, LastUpdated = GETDATE() 
                                WHERE RecordID = @RecordID AND InstalmentNumber = @InstNum";
                            
                            await conn.ExecuteAsync(sql, new {
                                NewTrackCd = newTrackCd,
                                RecordID = recordId,
                                InstNum = Convert.ToInt32(instNum)
                            });
                        }
                        return new ServiceResponse<string> { Success = true, Message = result.reply_str };
                    }
                    return new ServiceResponse<string> { Success = false, Message = result.reply_str };
                }
                return new ServiceResponse<string> { Success = false, Message = "Amplifin API error" };
            }
            catch (Exception ex)
            {
                return new ServiceResponse<string> { Success = false, Message = ex.Message };
            }
        }
    }
}
