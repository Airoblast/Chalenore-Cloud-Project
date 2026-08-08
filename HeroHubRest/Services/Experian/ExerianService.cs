using GetPersonScore;
using HeroHubRest.Classes;
using HeroHubRest.Handlers;
using HeroHubRest.Interfaces;
using HeroHubRest.Interfaces.Experian;
using System.Data.SqlClient;
using Newtonsoft.Json;
using SharedModels.DTO.Experian;
using System;
using System.Data;
using System.ServiceModel;
using NssWcf = NS_WCFService;
using System.Globalization;


namespace HeroHubRest.Services.Experian
{
    public class ExerianService : IExperianService
    {
        private readonly CSSS_WCFService.CreditSnapShotServiceClient _soapClient;
        private readonly IConfiguration configuration;
        private readonly NssWcf.NormalSearchServiceClient _normalSearchClient;
        private readonly IApplicationsInterface _applicationsService;
        private readonly clsDatabase _db;
        public ExerianService(CSSS_WCFService.CreditSnapShotServiceClient soapClient, IConfiguration _configuration, IApplicationsInterface applicationsInterface, clsDatabase db)
        {
            _applicationsService = applicationsInterface;
            _soapClient = soapClient;
            configuration = _configuration;
            string experianUrl = configuration.GetConnectionString("Experian");
            _soapClient = new CSSS_WCFService.CreditSnapShotServiceClient(
               CSSS_WCFService.CreditSnapShotServiceClient.EndpointConfiguration.CreditSnapShotServicePort,
               experianUrl + "CreditSnapShotService");  // Append the service name

            _normalSearchClient = new NssWcf.NormalSearchServiceClient(
                NssWcf.NormalSearchServiceClient.EndpointConfiguration.NormalSearchServicePort,
                experianUrl + "NormalSearchService");// Service name for Normal Search
            _db = db;
        }





        public async Task<CSSS_CreditSnapShotService> GetCreditSnapshotAsync(CSSS_Request request)
        {
            // 1. Prepare the SOAP request payload (using the generated WCF proxy)
            var requestParams = new CSSS_WCFService.CreditSnapShotRequestParamsType
            {
                pUsername = configuration.GetConnectionString("ExperianUserName"),
                pPassword = configuration.GetConnectionString("ExperianPassword"),
                pIdNumber = request.IdNumber,
                pName = request.Name,
                pSurname = request.Surname,
                pReference = request.Reference,
                pResultType = configuration.GetConnectionString("ExperianResultType"),
                pMyOrigin = configuration.GetConnectionString("ExperianOrigin"),
                pVersion = request.Version
            };

            CSSS_WCFService.doCreditSnapResponse soapResponse =
               await _soapClient.doCreditSnapAsync(requestParams);

            CSSS_WCFService.transReplyClass replyClass = soapResponse.TransReplyClass;
            if (replyClass == null || !replyClass.transactionCompleted)
            {
                // Handle SOAP-level error (e.g., bad credentials, service failure)
                string error = $"SOAP Error: {replyClass?.errorString ?? "Transaction failed."}";
                throw new ApplicationException(error);
            }

            // --- 3. Extract and Deserialize the JSON string ---
            string retDataJson = replyClass.retData; // This is the JSON string

            if (string.IsNullOrEmpty(retDataJson))
            {
                throw new ApplicationException("Credit check returned success but no data (retData is empty).");
            }

            // 4. Deserialize the JSON string into your target DTO
            var creditSnapshot = JsonConvert.DeserializeObject<CSSS_CreditSnapShotService>(retDataJson);

            return creditSnapshot;
        }


        public async Task<PersonScoreResponse> GetPersonsScoreAsync(GetPersonScore_Request request)
        {
            using (var client = new PersonScoreDetailServiceClient(PersonScoreDetailServiceClient.EndpointConfiguration.PersonScoreDetailServicePort,
                configuration.GetConnectionString("Experian") + "GetPersonScore"))
            {
                // 2. Set the parameters from your SOAP request image

                //client.Endpoint.Address = new EndpointAddress(configuration.GetConnectionString("Experian") + "GetPersonScore");
                string pUsername = configuration.GetConnectionString("ExperianUserName");
                string pPassword = configuration.GetConnectionString("ExperianPassword"); // WARNING: Do not hardcode this in production!
                string pMyOrigin = configuration.GetConnectionString("ExperianOrigin");
                string pVersion = "2.0";
                string pResultType = configuration.GetConnectionString("ExperianResultType");
                string pIdNumber = request.IdNumber; // Use the method parameter

                try
                {
                    // 3. Call the async method and await the response
                    // This 'getScoreAsync' method was generated for you in Reference.cs
                    getScoreResponse response = await client.getScoreAsync(
                        pUsername,
                        pPassword,
                        pMyOrigin,
                        pVersion,
                        pResultType,
                        pIdNumber
                    );

                    // 4. Process the response
                    if (response.TransactionReplyClass.transactionCompleted)
                    {
                        // Success! The JSON data is in the 'returnData' field
                        var creditSnapshot = JsonConvert.DeserializeObject<PersonScoreResponse>(response.TransactionReplyClass.returnData);
                        var handler = new PersonScoreHandler(_applicationsService, _db);
                        handler.Insert(creditSnapshot, request.ApplicationID);
                        return creditSnapshot;
                    }
                    else
                    {
                        if(response.TransactionReplyClass.errorDescription.Contains("Invalid ID"))
                        {
                            throw new Exception($"Invalid ID number (According to Experian)");
                        }
                        // Handle the error
                        string errorCode = response.TransactionReplyClass.errorCode;
                        string errorDesc = response.TransactionReplyClass.errorDescription;
                        // You should log this error or throw an exception
                        throw new Exception($"Experian API Error: {errorCode} - {errorDesc}");
                    }
                }
                catch (FaultException ex)
                {
                    // Handle SOAP-level errors
                    throw new Exception($"SOAP Fault: {ex.Message}");
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("Invalid Id number supplied."))
                    {
                        throw new Exception($"Invalid ID number (According to Experian)");
                    }
                    if (ex.Message.Contains("There was no endpoint listening at https//apis.experian.co.za/GetPersonScore that could accept the message. This is often caused by an incorrect address or SOAP action."))
                    {
                        throw new Exception($"Please make sure the Address is Correct and Try again.");
                    }
                    // Handle other errors (e.g., network issues)
                    throw new Exception($"General Error: {ex.Message}");
                }
            }
        }

        public async Task<bool> PingServerAsync()
        {
            // We use the generated client from Reference.cs
            using (var client = new PersonScoreDetailServiceClient())
            {
                client.Endpoint.Address = new EndpointAddress(configuration.GetConnectionString("Experian") + "GetPersonScore");
                try
                {
                    // The Reference.cs shows this method takes no arguments and returns a pingServerResponse
                    var response = await client.pingServerAsync();

                    // The response object has a property named '@return' (escaped because return is a keyword)
                    return response.@return;
                }
                catch (Exception ex)
                {
                    // Log the error here if you have a logger
                    // If the ping fails due to network/soap faults, we return false
                    return false;
                }
            }
        }


        private string BuildNormalEnquiryXML(NS_Request request)
        {
            string truncatedAddress = request.Address1 ?? "";
            if (truncatedAddress.Length > 40)
            {
                truncatedAddress = truncatedAddress.Substring(0, 40);
            }
            // return $@"<Transactions> <Search_Criteria> <CS_Data>Y</CS_Data> <CPA_Plus_NLR_Data>Y</CPA_Plus_NLR_Data> <Deeds_Data>N</Deeds_Data> <Directors_Data>N</Directors_Data> <Identity_number>8108215272082</Identity_number> <Surname>Viljoen</Surname> <Forename>Abraham</Forename> <Forename2>Carel</Forename2> <Forename3></Forename3> <Gender>M</Gender> <Passport_flag>N</Passport_flag> <DateOfBirth>19810821</DateOfBirth> <Address1>1213 Moulton</Address1> <Address2>Waverley</Address2> <Address3>Pretoria</Address3> <Address4>GAUTENG</Address4> <PostalCode>0186</PostalCode> <HomeTelCode></HomeTelCode> <HomeTelNo>0824474251</HomeTelNo> <WorkTelCode>031</WorkTelCode> <WorkTelNo>4519200</WorkTelNo> <CellTelNo>0824474251</CellTelNo> <ResultType>JSON</ResultType> <RunCodix>N</RunCodix> <CodixParams></CodixParams> <Adrs_Mandatory>Y</Adrs_Mandatory> <Enq_Purpose>12</Enq_Purpose> <Run_CompuScore>Y</Run_CompuScore> <ClientConsent>Y</ClientConsent> </Search_Criteria> </Transactions>";
            return $@"<Transactions> <Search_Criteria> <CS_Data>{request.CS_Data}</CS_Data> <CPA_Plus_NLR_Data>{request.CPA_Plus_NLR_Data}</CPA_Plus_NLR_Data> <Deeds_Data>{request.Deeds_Data}</Deeds_Data> <Directors_Data>{request.Directors_Data}</Directors_Data> <Identity_number>{request.Identity_number}</Identity_number> <Surname>{request.Surname}</Surname> <Forename>{request.Forename}</Forename> <Forename2>{request.Forename2 ?? ""}</Forename2> <Forename3>{request.Forename3 ?? ""}</Forename3> <Gender>{request.Gender}</Gender> <Passport_flag>{request.Passport_flag}</Passport_flag> <DateOfBirth>{request.DateOfBirth}</DateOfBirth> <Address1>{truncatedAddress}</Address1> <Address2>{request.Address2}</Address2> <Address3>{request.Address3 ?? ""}</Address3> <Address4>{request.Address4 ?? ""}</Address4> <PostalCode>{request.PostalCode}</PostalCode> <HomeTelCode>{request.HomeTelCode ?? ""}</HomeTelCode> <HomeTelNo>{request.HomeTelNo ?? ""}</HomeTelNo> <WorkTelCode>{request.WorkTelCode ?? ""}</WorkTelCode> <WorkTelNo>{request.WorkTelNo ?? ""}</WorkTelNo> <CellTelNo>{request.CellTelNo ?? ""}</CellTelNo> <ResultType>{request.ResultType}</ResultType> <RunCodix>{request.RunCodix}</RunCodix> <CodixParams></CodixParams> <Adrs_Mandatory>{request.Adrs_Mandatory}</Adrs_Mandatory> <Enq_Purpose>{request.Enq_Purpose}</Enq_Purpose> <Run_CompuScore>{request.Run_CompuScore}</Run_CompuScore> <ClientConsent>{request.ClientConsent}</ClientConsent> <ClientRef>{request.ClientRef}</ClientRef> </Search_Criteria> </Transactions>";
        }

        private string DecodeAndDecompressData(string base64ZipData)
        {
            // 1. Decode the Base64 string to a byte array (which is the ZIP content) [cite: 218]
            byte[] zipBytes = Convert.FromBase64String(base64ZipData);

            using (var zipStream = new MemoryStream(zipBytes))
            using (var archive = new System.IO.Compression.ZipArchive(zipStream))
            {
                // The service returns a single file (.json, .xml, or .pdf) inside the ZIP [cite: 168]
                if (archive.Entries.Count == 0)
                {
                    throw new InvalidOperationException("ZIP archive is empty. Cannot extract JSON.");
                }

                // We expect the JSON file (ResultType=JSON) [cite: 168]
                var jsonEntry = archive.Entries.FirstOrDefault(e => e.FullName.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
                if (jsonEntry == null)
                {
                    // Fallback for ResultType=JSON/JPDF2, etc., check the first entry
                    jsonEntry = archive.Entries.First();
                }

                // 2. Extract the JSON content [cite: 228]
                using (var entryStream = jsonEntry.Open())
                using (var reader = new StreamReader(entryStream))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        public async Task<NS_FullCreditReport> GetFullCreditReportAsync(NS_Request request, string ApplicationID, string? userId = null)
        {
            // The WCF Client for NormalSearchService is NormalSearchServiceClient
            var nssClient = new NssWcf.NormalSearchServiceClient(
                NssWcf.NormalSearchServiceClient.EndpointConfiguration.NormalSearchServicePort,
                configuration.GetConnectionString("Experian") + "NormalSearchService"
            );

            // 1. Build the XML pTransaction string
            string pTransactionXml = BuildNormalEnquiryXML(request);

            // 2. Prepare the main request parameters (NormalEnqRequestParamsType)
            var requestParams = new NssWcf.NormalEnqRequestParamsType
            {
                pUsrnme = configuration.GetConnectionString("ExperianUserName"),
                pPasswrd = configuration.GetConnectionString("ExperianPassword"),
                pVersion = "1.0", // Current version = 1.0
                pOrigin = configuration.GetConnectionString("ExperianOrigin"),
                pOrigin_Version = "1",
                pInput_Format = "XML", // Input Format: XML
                pTransaction = pTransactionXml // Contains the Enquiry XML block
            };

            // 3. Call the SOAP service (DoNormalEnquiryAsync)
            NssWcf.DoNormalEnquiryResponse1 soapResponse =
                await nssClient.DoNormalEnquiryAsync(requestParams);


            // 4. Extract the reply class and check for completion
            NssWcf.transReplyClass replyClass = soapResponse.TransReplyClass;
            if (replyClass == null || !replyClass.transactionCompleted)
            {
                // Check for "Thin file" error -115 to allow continuation
                if (replyClass?.errorCode == "-115" || (replyClass?.errorString != null && replyClass.errorString.Contains("Thin file")))
                {
                    var thinReport = new NS_FullCreditReport
                    {
                        CC_ENQUIRY_ID = "THIN_FILE_" + request.Identity_number + "_" + DateTime.Now.Ticks,
                        ApplicationID = ApplicationID,
                        DatePulled = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        CC_RESULTS = new CCRESULTS
                        {
                            EnqCC_SRCHCRITERIA = new List<EnqCCSRCHCRITERIon>
                            {
                                new EnqCCSRCHCRITERIon
                                {
                                    CRIT_IDNUMBER = request.Identity_number,
                                    CRIT_SURNAME = request.Surname,
                                    CRIT_NAME = request.Forename,
                                    ENQ_DATE = DateTime.Now.ToString("dd-MM-yyyy")
                                }
                            },
                            EnqCC_CPA_ACCOUNTS = new List<EnqCCCPAACCOUNT>(),
                            EnqCC_NLR_ACCOUNTS = new List<EnqCCNLRACCOUNT>(),
                            EnqCC_CompuSCORE = new List<EnqCCCompuSCORE>(),
                            EnqCC_TELEPHONE = new List<EnqCCTELEPHONE>(),
                            EnqCC_PREVENQ = new List<EnqCCPREVENQ>(),
                            EnqCC_ADDRESS = new List<EnqCCADDRESS>(),
                            EnqCC_EMPLOYER = new List<EnqCCEMPLOYER>(),
                            EnqCC_Warnings = new List<EnqCCWarning>(),
                            EnqCC_DMATCHES = new List<EnqCCDMATCH>(),
                            EnqCC_ADVERSE = new List<EnqCCADVERSE>(),
                            EnqCC_PUBLIC_DEFAULTS = new List<EnqCCPUBLICDEFAULT>(),
                            EnqCC_ENQ_COUNTS = new List<EnqCCENQCOUNT>(),
                            EnqCC_ACTIVITIES = new List<EnqCCACTIVITy>(),
                            EnqCC_STATS = new List<EnqCCSTAT>()
                        }
                    };

                    FullCreditRecordHandler thinHandler = new FullCreditRecordHandler(_db);
                    thinHandler.Insert(thinReport, ApplicationID, userId);
                    return thinReport;
                }

                string error = $"SOAP Error: {replyClass?.errorString ?? "Transaction failed."} Code: {replyClass?.errorCode}";
                throw new ApplicationException(error);
            }

            // 5. Decode the Base64 string and decompress the ZIP 
            string base64ZipData = replyClass.retData;
            string retDataJson = DecodeAndDecompressData(base64ZipData);
            try
            {
                string resultJson = JsonConvert.SerializeObject(retDataJson,
               Newtonsoft.Json.Formatting.None,
               new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                WriteToEventLogAmplifin(resultJson, ApplicationID);
            }
            catch { }
            // 6. Deserialize the JSON string into the target DTO
            var fullReport = JsonConvert.DeserializeObject<NS_FullCreditReport>(retDataJson);
            FullCreditRecordHandler _addFull = new FullCreditRecordHandler(_db);
            _addFull.Insert(fullReport, ApplicationID, userId);

            try
            {
                long appIdNum;
                long.TryParse(ApplicationID, out appIdNum);
                SharedModels.Classes.SystemEventLogger.Log(
                    "CREDIT_REPORT_FETCHED",
                    "Experian Full Credit Report Fetched",
                    "HeroHubRest",
                    appIdNum > 0 ? appIdNum : (long?)null,
                    clientId: request.Identity_number,
                    user: userId ?? "System",
                    details: JsonConvert.SerializeObject(new { EnquiryID = fullReport?.CC_ENQUIRY_ID }));
            }
            catch { /* audit must never affect credit report retrieval */ }

            return fullReport;
        }

        public string WriteToEventLogAmplifin(string Error, string ApplicationID)
        {

            StreamWriter owrite;
            // Dim owrite As StreamWriter
            DateTime dt = DateTime.Now;
            string root = @"C:\Hosting\ChallenorFinance\ExperianLogs\" + dt.Year + @"\" + dt.Month + @"\" + dt.Day + @"\";
            if (Directory.Exists(root))
            {
                //Directory.CreateDirectory(root);
            }
            else
            {
                Directory.CreateDirectory(root);
            }

            owrite = new StreamWriter(root + ApplicationID + "-ExperianLog.log", true);

            owrite.WriteLine(DateTime.Now + "|" + Error);

            owrite.Close();
            return "";
        }

        public async Task ProcessManualJsonReportAsync(string jsonRaw, string ApplicationID, string? userId = null)
        {
            if (string.IsNullOrEmpty(jsonRaw)) throw new ArgumentException("JSON data cannot be empty.");

            // 1. Deserialize the raw JSON into your DTO
            var fullReport = JsonConvert.DeserializeObject<NS_FullCreditReport>(jsonRaw);

            if (fullReport == null) throw new Exception("Failed to deserialize Experian JSON.");

            // 2. Use your existing handler to save to DB
            // Note: Since FullCreditRecordHandler is an inner class, we instantiate it here
            FullCreditRecordHandler dbHandler = new FullCreditRecordHandler(_db);
            dbHandler.Insert(fullReport, ApplicationID);

            await Task.CompletedTask;
        }

        public async Task<LatestCreditScoreDto> GetLatestCreditScoreAsync(string applicationId)
        {
            LatestCreditScoreDto scoreDto = null;
            string sql = @"
WITH RankedScores AS (
    SELECT 
        CR.ApplicationID, 
        CS.CC_ENQUIRY_ID, 
        CS.SCORE_TYPE, 
        CS.RISK_TYPE, 
        CS.SCORE, 
        CR.DateCreated,
        ROW_NUMBER() OVER (
            PARTITION BY CR.ApplicationID 
            ORDER BY CR.DateCreated DESC, CR.CC_ENQUIRY_ID DESC
        ) AS RowNum
    FROM CreditReport CR
    INNER JOIN CompuScores CS ON CR.CC_ENQUIRY_ID = CS.CC_ENQUIRY_ID
    WHERE CS.SCORE_TYPE = 'SRC'
)
SELECT 
    ApplicationID, 
    CC_ENQUIRY_ID, 
    SCORE_TYPE, 
    RISK_TYPE, 
    SCORE, 
    DateCreated
FROM RankedScores
WHERE RowNum = 1 AND (ApplicationID = @ApplicationID)";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", applicationId);
                    using (SqlDataReader reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            scoreDto = new LatestCreditScoreDto
                            {
                                ApplicationID = reader["ApplicationID"].ToString(),
                                CC_ENQUIRY_ID = reader["CC_ENQUIRY_ID"].ToString(),
                                SCORE_TYPE = reader["SCORE_TYPE"].ToString(),
                                RISK_TYPE = reader["RISK_TYPE"].ToString(),
                                SCORE = reader["SCORE"] != DBNull.Value ? Convert.ToInt32(reader["SCORE"]) : 0,
                                DateCreated = reader["DateCreated"] != DBNull.Value ? Convert.ToDateTime(reader["DateCreated"]) : DateTime.MinValue
                            };
                        }
                    }
                }
            }
            return scoreDto;
        }
        public class FullCreditRecordHandler
        {

            private readonly clsDatabase _db;
            public FullCreditRecordHandler(clsDatabase db)
            {
                // Initialize the database access helper
                _db = db;
            }

            public void DeleteExistingReport(SqlConnection connection, string enquiryId)
            {
                if (string.IsNullOrEmpty(enquiryId)) return;

                // List of child tables that reference CC_ENQUIRY_ID
                string[] tables = {
            "CPA_Accounts", "NLR_Accounts", "CompuScores", "SearchCriteria",
            "ReportSummary", "Telephones", "PreviousEnquiries", "Addresses",
            "Employers", "Warnings", "DMATCHES", "AdverseAccounts", "PublicDefaults"
        };

                foreach (var table in tables)
                {
                    string sql = $"DELETE FROM {table} WHERE CC_ENQUIRY_ID = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", enquiryId);
                        cmd.ExecuteNonQuery();
                    }
                }

                // Finally delete the parent record
                string parentSql = "DELETE FROM CreditReport WHERE CC_ENQUIRY_ID = @id";
                using (SqlCommand cmd = new SqlCommand(parentSql, connection))
                {
                    cmd.Parameters.AddWithValue("@id", enquiryId);
                    cmd.ExecuteNonQuery();
                }
            }
            public void Insert(NS_FullCreditReport report, string ApplicationID, string? userId = null)
            {
                if (report == null)
                {
                    throw new ArgumentNullException(nameof(report));
                }

                string enquiryId = report.CC_ENQUIRY_ID;
                if (string.IsNullOrEmpty(enquiryId))
                {
                    throw new InvalidOperationException("CC_ENQUIRY_ID is missing from the report.");
                }

                try
                {
                    using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                    {
                        connection.Open();
                        DeleteExistingReport(connection, enquiryId);
                        // Start with the parent record (CreditReport)
                        InsertCreditReportParent(connection, enquiryId, ApplicationID, userId);

                        // Insert child records using the enquiryId as a foreign key
                        InsertSearchCriteria(connection, enquiryId, report.CC_RESULTS.EnqCC_SRCHCRITERIA.FirstOrDefault());
                        InsertCPAAccounts(connection, enquiryId, report.CC_RESULTS.EnqCC_CPA_ACCOUNTS);
                        InsertNLRAccounts(connection, enquiryId, report.CC_RESULTS.EnqCC_NLR_ACCOUNTS);
                        InsertCompuScores(connection, enquiryId, report.CC_RESULTS.EnqCC_CompuSCORE);
                        InsertReportSummary(connection, enquiryId, report.CC_RESULTS.NLR_SUMMARY?.Summary);
                        InsertTelephones(connection, enquiryId, report.CC_RESULTS.EnqCC_TELEPHONE);
                        InsertPreviousEnquiries(connection, enquiryId, report.CC_RESULTS.EnqCC_PREVENQ);
                        InsertAddresses(connection, enquiryId, report.CC_RESULTS.EnqCC_ADDRESS);
                        InsertEmployers(connection, enquiryId, report.CC_RESULTS.EnqCC_EMPLOYER);
                        InsertWarnings(connection, enquiryId, report.CC_RESULTS.EnqCC_Warnings);
                        InsertDMatches(connection, enquiryId, report.CC_RESULTS.EnqCC_DMATCHES);
                        InsertAdverseAccounts(connection, enquiryId, report.CC_RESULTS.EnqCC_ADVERSE);
                        InsertPublicDefaults(connection, enquiryId, report.CC_RESULTS.EnqCC_PUBLIC_DEFAULTS);

                        // NOTE: You would add calls for other lists (e.g., Addresses, Employers) here.
                    }
                }
                catch (Exception ex)
                {
                    // Log the exception (e.g., using a logger or re-throwing a specific error)
                    Console.WriteLine($"Database insertion failed for ID {enquiryId}: {ex.Message}");
                    throw; // Re-throw the exception to allow calling code to handle it
                }
            }

            private object ParseBureauDate(string dateStr)
            {
                if (string.IsNullOrEmpty(dateStr)) return DBNull.Value;

                // Experian format is often dd-MM-yyyy, but we handle variants for robustness
                string[] formats = { 
                    "dd-MM-yyyy", 
                    "dd-MM-yyyy HH:mm", 
                    "dd-MM-yyyy HH:mm:ss", 
                    "yyyy-MM-dd", 
                    "yyyyMMdd",
                    "yyyy-MM-dd HH:mm:ss" 
                };

                if (DateTime.TryParseExact(dateStr, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
                {
                    return parsedDate;
                }

                // Fallback to standard TryParse if it matches server culture
                if (DateTime.TryParse(dateStr, out parsedDate))
                {
                    return parsedDate;
                }

                return DBNull.Value;
            }

            private async Task addallaccounts(SqlConnection connection, string enquiryId, string ApplicationID)
            {
                string sql = "INSERT INTO CreditReport (CC_ENQUIRY_ID, ApplicationID) VALUES (@enquiryId, @ApplicationID);";

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@enquiryId", enquiryId);
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    command.ExecuteNonQuery();
                }
            }
            private void InsertDMatches(SqlConnection connection, string enquiryId, List<EnqCCDMATCH> dMatches)
            {
                if (dMatches == null || !dMatches.Any()) return;

                string sql = @"
        INSERT INTO DMATCHES (
            CC_ENQUIRY_ID, ID_NUMBER, COUNTRY_CODE, NAME, SURNAME, STATUS, DECEASED_DATE
        ) VALUES (
            @enquiryId, @idNumber, @country, @name, @surname, @status, @deceasedDate
        );";

                foreach (var match in dMatches)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@idNumber", (object)match.ID_NUMBER ?? DBNull.Value);
                        command.Parameters.AddWithValue("@country", (object)match.COUNTRY_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@name", (object)match.NAME ?? DBNull.Value);
                        command.Parameters.AddWithValue("@surname", (object)match.SURNAME ?? DBNull.Value);
                        command.Parameters.AddWithValue("@status", (object)match.STATUS ?? DBNull.Value);

                        // Handle potential empty string or null for Deceased Date
                        command.Parameters.AddWithValue("@deceasedDate", ParseBureauDate(match.DECEASED_DATE));

                        command.ExecuteNonQuery();
                    }
                }
            }

            private void InsertAdverseAccounts(SqlConnection connection, string enquiryId, List<EnqCCADVERSE> adverseAccounts)
            {
                if (adverseAccounts == null || !adverseAccounts.Any()) return;

                string sql = @"
        INSERT INTO AdverseAccounts (
            CC_ENQUIRY_ID, SUBSCRIBER_NAME, SUBSCRIBER_CODE, ACCOUNT_NO, 
            ACCOUNT_TYPE_DESC, ADVERSE_DATE, ADVERSE_CODE_DESC, CURRENT_BAL, 
            OVERDUE_AMOUNT, ARREARS_PERIOD, DATE_CREATED
        ) VALUES (
            @enquiryId, @subName, @subCode, @accNo, 
            @accType, @advDate, @advDesc, @currBal, 
            @overdue, @arrears, @dateCreated
        );";

                foreach (var acc in adverseAccounts)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@subName", (object)acc.SUBSCRIBER_NAME ?? DBNull.Value);
                        command.Parameters.AddWithValue("@subCode", (object)acc.SUBSCRIBER_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@accNo", (object)acc.ACCOUNT_NO ?? DBNull.Value);
                        command.Parameters.AddWithValue("@accType", (object)acc.ACCOUNT_TYPE_DESC ?? DBNull.Value);

                        command.Parameters.AddWithValue("@advDate", ParseBureauDate(acc.ADVERSE_DATE));
                        command.Parameters.AddWithValue("@advDesc", (object)acc.ADVERSE_CODE_DESC ?? DBNull.Value);

                        command.Parameters.AddWithValue("@currBal", decimal.TryParse(acc.CURRENT_BAL, out decimal cb) ? (object)cb : 0m);
                        command.Parameters.AddWithValue("@overdue", decimal.TryParse(acc.OVERDUE_AMOUNT, out decimal od) ? (object)od : 0m);
                        command.Parameters.AddWithValue("@arrears", int.TryParse(acc.ARREARS_PERIOD, out int arr) ? (object)arr : 0);
                        command.Parameters.AddWithValue("@dateCreated", ParseBureauDate(acc.DATE_CREATED));

                        command.ExecuteNonQuery();
                    }
                }
            }

            private void InsertPublicDefaults(SqlConnection connection, string enquiryId, List<EnqCCPUBLICDEFAULT> publicDefaults)
            {
                if (publicDefaults == null || !publicDefaults.Any()) return;

                string sql = @"
        INSERT INTO PublicDefaults (
            CC_ENQUIRY_ID, FK_SUBSCR_CODE, BRANCH_NAME, ACCOUNT_REF_NUMBER, 
            DEFAULT_AMOUNT, DEFAULT_DATE, LEGAL_ACTION_CODE, LEGAL_ACTION_DESC, DATE_CREATED
        ) VALUES (
            @enquiryId, @subCode, @branchName, @accRef, 
            @defAmount, @defDate, @legalCode, @legalDesc, @dateCreated
        );";

                foreach (var item in publicDefaults)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@subCode", (object)item.FK_SUBSCR_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@branchName", (object)item.BRANCH_NAME ?? DBNull.Value);
                        command.Parameters.AddWithValue("@accRef", (object)item.ACCOUNT_REF_NUMBER ?? DBNull.Value);
                        command.Parameters.AddWithValue("@defAmount", decimal.TryParse(item.DEFAULT_AMOUNT, out decimal amt) ? (object)amt : 0m);
                        command.Parameters.AddWithValue("@defDate", ParseBureauDate(item.DEFAULT_DATE));
                        command.Parameters.AddWithValue("@legalCode", (object)item.LEGAL_ACTION_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@legalDesc", (object)item.LEGAL_ACTION_DESC ?? DBNull.Value);
                        command.Parameters.AddWithValue("@dateCreated", ParseBureauDate(item.DATE_CREATED));

                        command.ExecuteNonQuery();
                    }
                }
            }
            private void InsertWarnings(SqlConnection connection, string enquiryId, List<EnqCCWarning> warnings)
            {
                if (warnings == null || !warnings.Any()) return;

                string sql = @"
        INSERT INTO Warnings (
            CC_ENQUIRY_ID, REASON_CODE, REASON_DESC
        ) VALUES (
            @enquiryId, @code, @desc
        );";

                foreach (var warning in warnings)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@code", (object)warning.REASON_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@desc", (object)warning.REASON_DESC ?? DBNull.Value);

                        command.ExecuteNonQuery();
                    }
                }
            }
            private void InsertCreditReportParent(SqlConnection connection, string enquiryId, string ApplicationID, string? userId = null)
            {
                // Inserting the main report ID with explicit DateCreated
                string sql = "INSERT INTO CreditReport (CC_ENQUIRY_ID, ApplicationID, DateCreated, UserID) VALUES (@enquiryId, @ApplicationID, GETDATE(), @UserID);";

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@enquiryId", enquiryId);
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    command.Parameters.AddWithValue("@UserID", (object)userId ?? "System");
                    command.ExecuteNonQuery();
                }
            }
            private void InsertSearchCriteria(SqlConnection connection, string enquiryId, EnqCCSRCHCRITERIon criteria)
            {
                if (criteria == null) return;

                string sql = @"
            INSERT INTO SearchCriteria (
                CC_ENQUIRY_ID, CRIT_IDNUMBER, CRIT_NAME, CRIT_SURNAME, ENQ_DATE, DOB, GENDER, ADDRESS, LOAN_AMOUNT, NET_INCOME, ENQUIRY_PURPOSE, HOMETEL, WORK_TEL, CRIT_CELL_NUM, PASSPORT_FLAG
            ) VALUES (
                @enquiryId, @idNumber, @name, @surname, @enqDate, @dob, @gender, @address, @loanAmount, @netIncome, @purpose, @homeTel, @workTel, @cellNum, @passportFlag
            );";

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@enquiryId", enquiryId);
                    command.Parameters.AddWithValue("@idNumber", criteria.CRIT_IDNUMBER);
                    command.Parameters.AddWithValue("@name", (object)criteria.CRIT_NAME ?? DBNull.Value);
                    command.Parameters.AddWithValue("@surname", (object)criteria.CRIT_SURNAME ?? DBNull.Value);

                    // Handle date conversions
                    command.Parameters.AddWithValue("@enqDate", ParseBureauDate(criteria.ENQ_DATE));
                    command.Parameters.AddWithValue("@dob", ParseBureauDate(criteria.DOB));

                    command.Parameters.AddWithValue("@gender", (object)criteria.GENDER ?? DBNull.Value);
                    command.Parameters.AddWithValue("@address", (object)criteria.ADDRESS ?? DBNull.Value);

                    // Handle MONEY conversions
                    command.Parameters.AddWithValue("@loanAmount", decimal.TryParse(criteria.LOAN_AMOUNT, out decimal loanAmt) ? (object)loanAmt : (object)0.00m);
                    command.Parameters.AddWithValue("@netIncome", decimal.TryParse(criteria.NET_INCOME, out decimal netInc) ? (object)netInc : (object)0.00m);

                    command.Parameters.AddWithValue("@purpose", (object)criteria.ENQUIRY_PURPOSE ?? DBNull.Value);
                    command.Parameters.AddWithValue("@homeTel", (object)criteria.HOMETEL ?? DBNull.Value);
                    command.Parameters.AddWithValue("@workTel", (object)criteria.WORK_TEL ?? DBNull.Value);
                    command.Parameters.AddWithValue("@cellNum", (object)criteria.CRIT_CELL_NUM ?? DBNull.Value);
                    command.Parameters.AddWithValue("@passportFlag", (object)criteria.PASSPORT_FLAG ?? DBNull.Value);

                    command.ExecuteNonQuery();
                }
            }

            private void InsertCPAAccounts(SqlConnection connection, string enquiryId, List<EnqCCCPAACCOUNT> accounts)
            {
                if (accounts == null || !accounts.Any()) return;

                string sql = @"
            INSERT INTO CPA_Accounts (
                CC_ENQUIRY_ID, SUBSCRIBER_CODE, SUBSCRIBER_NAME, ACCOUNT_NO, ACCOUNT_TYPE_DESC, OPEN_DATE, LAST_PAYMENT_DATE, 
                CURRENT_BAL, INSTALMENT_AMOUNT, ARREARS_PERIOD, STATUS_CODE, STATUS_CODE_DESC, PAYMENT_HISTORY_STATUS, PAYMENT_HISTORY,
                OVERDUE_AMOUNT, OPEN_BAL, TERMS, BRANCH_CODE, SUB_ACCOUNT_NO, DEFERRED_PAYMENT_DATE,
                DATE_LAST_UPDATED, STATUS_DATE, LOAN_REASON_CODE, OWNERSHIP_TYPE, JOINT_LOAN_PARTICIPANTS, ACCOUNT_SOLD_TO_THIRD_PARTY, MONTH_END_DATE
            ) VALUES (
                @enquiryId, @subCode, @name, @accountNo, @typeDesc, @openDate, @lastPayment, 
                @currentBal, @instalment, @arrearsPeriod, @statusCode, @statusDesc, @paymentHistoryStatus, @paymentHistory,
                @overdueAmount, @openBal, @terms, @branchCode, @subAccountNo, @deferredPaymentDate,
                @dateLastUpdated, @statusDate, @loanReasonCode, @ownershipType, @jointLoanParticipants, @accountSoldToThirdParty, @monthEndDate
            );";

                foreach (var account in accounts)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@subCode", (object)account.SUBSCRIBER_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@name", (object)account.SUBSCRIBER_NAME ?? DBNull.Value);
                        command.Parameters.AddWithValue("@accountNo", account.ACCOUNT_NO);
                        command.Parameters.AddWithValue("@typeDesc", (object)account.ACCOUNT_TYPE_DESC ?? DBNull.Value);

                        command.Parameters.AddWithValue("@openDate", ParseBureauDate(account.OPEN_DATE));
                        command.Parameters.AddWithValue("@lastPayment", ParseBureauDate(account.LAST_PAYMENT_DATE));
                        command.Parameters.AddWithValue("@deferredPaymentDate", ParseBureauDate(account.DEFERRED_PAYMENT_DATE));
                        command.Parameters.AddWithValue("@dateLastUpdated", ParseBureauDate(account.DATE_CREATED));
                        command.Parameters.AddWithValue("@statusDate", ParseBureauDate(account.STATUS_DATE));
                        command.Parameters.AddWithValue("@monthEndDate", ParseBureauDate(account.MONTH_END_DATE));

                        command.Parameters.AddWithValue("@currentBal", decimal.TryParse(account.CURRENT_BAL, out decimal currentBal) ? (object)currentBal : (object)0.00m);
                        command.Parameters.AddWithValue("@instalment", decimal.TryParse(account.INSTALMENT_AMOUNT, out decimal instalment) ? (object)instalment : (object)0.00m);
                        command.Parameters.AddWithValue("@overdueAmount", decimal.TryParse(account.OVERDUE_AMOUNT, out decimal overdue) ? (object)overdue : (object)0.00m);
                        command.Parameters.AddWithValue("@openBal", decimal.TryParse(account.OPEN_BAL, out decimal openBal) ? (object)openBal : (object)0.00m);

                        command.Parameters.AddWithValue("@arrearsPeriod", int.TryParse(account.ARREARS_PERIOD, out int arrearsPeriod) ? (object)arrearsPeriod : (object)0);
                        command.Parameters.AddWithValue("@terms", int.TryParse(account.TERMS, out int terms) ? (object)terms : (object)0);
                        command.Parameters.AddWithValue("@jointLoanParticipants", int.TryParse(account.JOINT_LOAN_PARTICIPANTS, out int joint) ? (object)joint : (object)0);

                        command.Parameters.AddWithValue("@statusCode", (object)account.STATUS_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@statusDesc", (object)account.STATUS_CODE_DESC ?? DBNull.Value);
                        command.Parameters.AddWithValue("@paymentHistoryStatus", (object)account.PAYMENT_HISTORY_STATUS ?? DBNull.Value);
                        command.Parameters.AddWithValue("@paymentHistory", (object)account.PAYMENT_HISTORY ?? DBNull.Value);
                        command.Parameters.AddWithValue("@branchCode", (object)account.BRANCH_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@subAccountNo", (object)account.SUB_ACCOUNT_NO ?? DBNull.Value);
                        command.Parameters.AddWithValue("@loanReasonCode", (object)account.REASON ?? DBNull.Value);
                        command.Parameters.AddWithValue("@ownershipType", (object)account.OWNERSHIP_TYPE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@accountSoldToThirdParty", (object)account.THIRD_PARTY_SOLD ?? DBNull.Value);

                        command.ExecuteNonQuery();
                    }
                }
            }

            private void InsertCPAAccounts_OLD(SqlConnection connection, string enquiryId, List<EnqCCCPAACCOUNT> accounts)
            {
                if (accounts == null || !accounts.Any()) return;

                string sql = @"
            INSERT INTO CPA_Accounts (
                CC_ENQUIRY_ID, SUBSCRIBER_CODE, SUBSCRIBER_NAME, ACCOUNT_NO, ACCOUNT_TYPE_DESC, OPEN_DATE, LAST_PAYMENT_DATE, 
                CURRENT_BAL, INSTALMENT_AMOUNT, ARREARS_PERIOD, STATUS_CODE_DESC, PAYMENT_HISTORY_STATUS, PAYMENT_HISTORY, OVERDUE_AMOUNT
            ) VALUES (
                @enquiryId, @SCode, @name, @accountNo, @typeDesc, @openDate, @lastPayment, 
                @currentBal, @instalment, @arrearsPeriod, @statusDesc, @paymentHistoryStatus, @paymentHistory, @OverDue
            );";

                foreach (var account in accounts)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@name", (object)account.SUBSCRIBER_NAME ?? DBNull.Value);
                        command.Parameters.AddWithValue("@SCode", (object)account.SUBSCRIBER_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@accountNo", account.ACCOUNT_NO);
                        command.Parameters.AddWithValue("@typeDesc", (object)account.ACCOUNT_TYPE_DESC ?? DBNull.Value);

                        // Date conversions
                        command.Parameters.AddWithValue("@openDate", DateTime.TryParse(account.OPEN_DATE, out DateTime openDate) ? (object)openDate : DBNull.Value);
                        command.Parameters.AddWithValue("@lastPayment", DateTime.TryParse(account.LAST_PAYMENT_DATE, out DateTime lastPayment) ? (object)lastPayment : DBNull.Value);

                        // Money and INT conversions
                        command.Parameters.AddWithValue("@currentBal", decimal.TryParse(account.CURRENT_BAL, out decimal currentBal) ? (object)currentBal : (object)0.00m);
                        command.Parameters.AddWithValue("@instalment", decimal.TryParse(account.INSTALMENT_AMOUNT, out decimal instalment) ? (object)instalment : (object)0.00m);
                        command.Parameters.AddWithValue("@OverDue", decimal.TryParse(account.OVERDUE_AMOUNT, out decimal OverDue) ? (object)OverDue : (object)0.00m);
                        command.Parameters.AddWithValue("@arrearsPeriod", int.TryParse(account.ARREARS_PERIOD, out int arrearsPeriod) ? (object)arrearsPeriod : (object)0);

                        command.Parameters.AddWithValue("@statusDesc", (object)account.STATUS_CODE_DESC ?? DBNull.Value);
                        command.Parameters.AddWithValue("@paymentHistoryStatus", (object)account.PAYMENT_HISTORY_STATUS ?? DBNull.Value);
                        command.Parameters.AddWithValue("@paymentHistory", (object)account.PAYMENT_HISTORY ?? DBNull.Value);

                        command.ExecuteNonQuery();
                    }
                }
            }



            private void InsertNLRAccounts(SqlConnection connection, string enquiryId, List<EnqCCNLRACCOUNT> accounts)
            {
                if (accounts == null || !accounts.Any()) return;

                string sql = @"
            INSERT INTO NLR_Accounts (
                CC_ENQUIRY_ID, SUBSCRIBER_CODE, SUBSCRIBER_NAME, ACCOUNT_NO, ACCOUNT_TYPE_DESC, OPEN_DATE, LAST_PAYMENT_DATE, 
                CURRENT_BAL, INSTALMENT_AMOUNT, ARREARS_PERIOD, STATUS_CODE, STATUS_CODE_DESC, PAYMENT_HISTORY_STATUS, PAYMENT_HISTORY,
                OVERDUE_AMOUNT, OPEN_BAL, TERMS, BRANCH_CODE, SUB_ACCOUNT_NO, DEFERRED_PAYMENT_DATE,
                DATE_LAST_UPDATED, STATUS_DATE, LOAN_REASON_CODE, OWNERSHIP_TYPE, OWNERSHIP_TYPE_DESC,
                JOINT_LOAN_PARTICIPANTS, ACCOUNT_SOLD_TO_THIRD_PARTY, MONTH_END_DATE
            ) VALUES (
                @enquiryId, @subCode, @name, @accountNo, @typeDesc, @openDate, @lastPayment, 
                @currentBal, @instalment, @arrearsPeriod, @statusCode, @statusDesc, @paymentHistoryStatus, @paymentHistory,
                @overdueAmount, @openBal, @terms, @branchCode, @subAccountNo, @deferredPaymentDate,
                @dateLastUpdated, @statusDate, @loanReasonCode, @ownershipType, @ownershipTypeDesc,
                @jointLoanParticipants, @accountSoldToThirdParty, @monthEndDate
            );";

                foreach (var account in accounts)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@subCode", (object)account.SUBSCRIBER_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@name", (object)account.SUBSCRIBER_NAME ?? DBNull.Value);
                        command.Parameters.AddWithValue("@accountNo", account.ACCOUNT_NO);
                        command.Parameters.AddWithValue("@typeDesc", (object)account.ACCOUNT_TYPE_DESC ?? DBNull.Value);

                        command.Parameters.AddWithValue("@openDate", ParseBureauDate(account.OPEN_DATE));
                        command.Parameters.AddWithValue("@lastPayment", ParseBureauDate(account.LAST_PAYMENT_DATE));
                        command.Parameters.AddWithValue("@deferredPaymentDate", ParseBureauDate(account.DEFERRED_PAYMENT_DATE));
                        command.Parameters.AddWithValue("@dateLastUpdated", ParseBureauDate(account.DATE_CREATED));
                        command.Parameters.AddWithValue("@statusDate", ParseBureauDate(account.STATUS_DATE));
                        command.Parameters.AddWithValue("@monthEndDate", ParseBureauDate(account.MONTH_END_DATE));

                        command.Parameters.AddWithValue("@currentBal", decimal.TryParse(account.CURRENT_BAL, out decimal currentBal) ? (object)currentBal : (object)0.00m);
                        command.Parameters.AddWithValue("@instalment", decimal.TryParse(account.INSTALMENT_AMOUNT, out decimal instalment) ? (object)instalment : (object)0.00m);
                        command.Parameters.AddWithValue("@overdueAmount", decimal.TryParse(account.OVERDUE_AMOUNT, out decimal overdue) ? (object)overdue : (object)0.00m);
                        command.Parameters.AddWithValue("@openBal", decimal.TryParse(account.OPEN_BAL, out decimal openBal) ? (object)openBal : (object)0.00m);

                        command.Parameters.AddWithValue("@arrearsPeriod", int.TryParse(account.ARREARS_PERIOD, out int arrearsPeriod) ? (object)arrearsPeriod : (object)0);
                        command.Parameters.AddWithValue("@terms", int.TryParse(account.TERMS, out int terms) ? (object)terms : (object)0);
                        command.Parameters.AddWithValue("@jointLoanParticipants", int.TryParse(account.JOINT_LOAN_PARTICIPANTS, out int joint) ? (object)joint : (object)0);

                        command.Parameters.AddWithValue("@statusCode", (object)account.STATUS_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@statusDesc", (object)account.STATUS_CODE_DESC ?? DBNull.Value);
                        command.Parameters.AddWithValue("@paymentHistoryStatus", (object)account.PAYMENT_HISTORY_STATUS ?? DBNull.Value);
                        command.Parameters.AddWithValue("@paymentHistory", (object)account.PAYMENT_HISTORY ?? DBNull.Value);
                        command.Parameters.AddWithValue("@branchCode", (object)account.BRANCH_CODE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@subAccountNo", (object)account.SUB_ACCOUNT_NO ?? DBNull.Value);
                        command.Parameters.AddWithValue("@loanReasonCode", (object)account.REASON ?? DBNull.Value);
                        command.Parameters.AddWithValue("@ownershipType", (object)account.OWNERSHIP_TYPE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@ownershipTypeDesc", (object)account.OWNERSHIP_TYPE_DESC ?? DBNull.Value);
                        command.Parameters.AddWithValue("@accountSoldToThirdParty", (object)account.THIRD_PARTY_SOLD ?? DBNull.Value);

                        command.ExecuteNonQuery();
                    }
                }
            }

            private void InsertCompuScores(SqlConnection connection, string enquiryId, List<EnqCCCompuSCORE> scores)
            {
                if (scores == null || !scores.Any()) return;

                string sql = @"
            INSERT INTO CompuScores (
                CC_ENQUIRY_ID, SCORE_TYPE, SCORE, RISK_TYPE, DECLINE_R_1, DECLINE_R_2, DECLINE_R_3, DECLINE_R_4, DECLINE_R_5
            ) VALUES (
                @enquiryId, @type, @score, @riskType, @r1, @r2, @r3, @r4, @r5
            );";

                foreach (var score in scores)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@type", score.SCORE_TYPE);

                        // INT conversion
                        command.Parameters.AddWithValue("@score", int.TryParse(score.SCORE, out int scoreVal) ? (object)scoreVal : DBNull.Value);

                        command.Parameters.AddWithValue("@riskType", (object)score.RISK_TYPE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@r1", (object)score.DECLINE_R_1 ?? DBNull.Value);
                        command.Parameters.AddWithValue("@r2", (object)score.DECLINE_R_2 ?? DBNull.Value);
                        command.Parameters.AddWithValue("@r3", (object)score.DECLINE_R_3 ?? DBNull.Value);
                        command.Parameters.AddWithValue("@r4", (object)score.DECLINE_R_4 ?? DBNull.Value);
                        command.Parameters.AddWithValue("@r5", (object)score.DECLINE_R_5 ?? DBNull.Value);

                        command.ExecuteNonQuery();
                    }
                }
            }
            // Inside FullCreditRecordHandler class (non-static)

            private void InsertTelephones(SqlConnection connection, string enquiryId, List<EnqCCTELEPHONE> telephones)
            {
                if (telephones == null || !telephones.Any()) return;

                string sql = @"
        INSERT INTO Telephones (
            CC_ENQUIRY_ID, TEL_NUMBER_TYPE, TEL_NUMBER, DATE_CREATED, TEL_DATE_CREATED
        ) VALUES (
            @enquiryId, @type, @number, @dateCreated, @telDateCreated
        );";

                foreach (var tel in telephones)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@type", (object)tel.TEL_NUMBER_TYPE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@number", (object)tel.TEL_NUMBER ?? DBNull.Value);

                        // Date conversions
                        command.Parameters.AddWithValue("@dateCreated", ParseBureauDate(tel.DATE_CREATED));
                        command.Parameters.AddWithValue("@telDateCreated", ParseBureauDate(tel.TEL_DATE_CREATED));

                        command.ExecuteNonQuery();
                    }
                }
            }

            private void InsertPreviousEnquiries(SqlConnection connection, string enquiryId, List<EnqCCPREVENQ> prevEnquiries)
            {
                if (prevEnquiries == null || !prevEnquiries.Any()) return;

                string sql = @"
        INSERT INTO PreviousEnquiries (
            CC_ENQUIRY_ID, ENQUIRY_DATE, BRANCH_NAME, CONTACT_PERSON, TELEPHONE_NUMBER
        ) VALUES (
            @enquiryId, @date, @branch, @contact, @telNumber
        );";

                foreach (var enq in prevEnquiries)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);

                        command.Parameters.AddWithValue("@date", ParseBureauDate(enq.ENQUIRY_DATE));

                        command.Parameters.AddWithValue("@branch", (object)enq.BRANCH_NAME ?? DBNull.Value);
                        command.Parameters.AddWithValue("@contact", (object)enq.CONTACT_PERSON ?? DBNull.Value);
                        command.Parameters.AddWithValue("@telNumber", (object)enq.TELEPHONE_NUMBER ?? DBNull.Value);

                        command.ExecuteNonQuery();
                    }
                }
            }

            private void InsertAddresses(SqlConnection connection, string enquiryId, List<EnqCCADDRESS> addresses)
            {
                if (addresses == null || !addresses.Any()) return;

                string sql = @"
        INSERT INTO Addresses (
            CC_ENQUIRY_ID, ADDRESS_TYPE, LINE_1, LINE_2, LINE_3, LINE_4, POSTAL_CODE, DATE_CREATED, ADDR_DATE_CREATED
        ) VALUES (
            @enquiryId, @type, @line1, @line2, @line3, @line4, @postalCode, @dateCreated, @addrDateCreated
        );";

                foreach (var address in addresses)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@type", (object)address.ADDRESS_TYPE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@line1", (object)address.LINE_1 ?? DBNull.Value);
                        command.Parameters.AddWithValue("@line2", (object)address.LINE_2 ?? DBNull.Value);
                        command.Parameters.AddWithValue("@line3", (object)address.LINE_3 ?? DBNull.Value);
                        command.Parameters.AddWithValue("@line4", (object)address.LINE_4 ?? DBNull.Value);
                        command.Parameters.AddWithValue("@postalCode", (object)address.POSTAL_CODE ?? DBNull.Value);

                        // Handle date conversions (using ADDR_DATE_CREATED as DATE type in DB)
                        command.Parameters.AddWithValue("@dateCreated", ParseBureauDate(address.DATE_CREATED));
                        command.Parameters.AddWithValue("@addrDateCreated", ParseBureauDate(address.ADDR_DATE_CREATED));

                        command.ExecuteNonQuery();
                    }
                }
            }

            private void InsertEmployers(SqlConnection connection, string enquiryId, List<EnqCCEMPLOYER> employers)
            {
                if (employers == null || !employers.Any()) return;

                string sql = @"
        INSERT INTO Employers (
            CC_ENQUIRY_ID, EMP_NAME, EMP_DATE, OCCUPATION, EMP_TYPE, SALARY_FREQ, PAYSLIP_REF, EMPLOYEE_NO, DATE_CREATED
        ) VALUES (
            @enquiryId, @name, @date, @occupation, @type, @freq, @payslipRef, @employeeNo, @dateCreated
        );";

                foreach (var employer in employers)
                {
                    using (SqlCommand command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@enquiryId", enquiryId);
                        command.Parameters.AddWithValue("@name", (object)employer.EMP_NAME ?? DBNull.Value);

                        // Handle date conversions (EMP_DATE is the start/report date)
                        command.Parameters.AddWithValue("@date", ParseBureauDate(employer.EMP_DATE));

                        command.Parameters.AddWithValue("@occupation", (object)employer.OCCUPATION ?? DBNull.Value);
                        command.Parameters.AddWithValue("@type", (object)employer.EMP_TYPE ?? DBNull.Value);
                        command.Parameters.AddWithValue("@freq", (object)employer.SALARY_FREQ ?? DBNull.Value);
                        command.Parameters.AddWithValue("@payslipRef", (object)employer.PAYSLIP_REF ?? DBNull.Value);
                        command.Parameters.AddWithValue("@employeeNo", (object)employer.EMPLOYEE_NO ?? DBNull.Value);
                        command.Parameters.AddWithValue("@dateCreated", ParseBureauDate(employer.DATE_CREATED));

                        command.ExecuteNonQuery();
                    }
                }
            }

            private void InsertReportSummary(SqlConnection connection, string enquiryId, Summary summary)
            {
                if (summary == null) return;

                string sql = @"
            INSERT INTO ReportSummary (
                CC_ENQUIRY_ID, CCA_WorstMonthsArrears, CCA_ActiveAccounts, CCA_BalanceExposure, CCA_MonthlyInstallment, CCA_CumulativeArrears, 
                CCA_ClosedAccounts, AdverseAccounts, RevolvingAccounts, InstalmentAccounts, HighestJudgement,
                CCA_12M_Enquiries_by_client, CCA_12M_Positive_loans, CCA_12M_Highest_months_in_arrears
                -- Add fields for 24M, 36M, and NLR sections here...
            ) VALUES (
                @enquiryId, @worstArrears, @activeAcc, @balanceExp, @monthlyInst, @cumulativeArr, 
                @closedAcc, @adverseAcc, @revolvingAcc, @instalmentAcc, @highestJudgement,
                @CCA_12M_EnqClient, @CCA_12M_PosLoans, @CCA_12M_HighestArr
                -- Add corresponding parameter values here...
            );";

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@enquiryId", enquiryId);

                    // Main Summary Fields (INT/MONEY conversions)
                    command.Parameters.AddWithValue("@worstArrears", int.TryParse(summary.CCA_WorstMonthsArrears, out int worstArr) ? (object)worstArr : (object)0);
                    command.Parameters.AddWithValue("@activeAcc", int.TryParse(summary.CCA_ActiveAccounts, out int activeAcc) ? (object)activeAcc : (object)0);
                    command.Parameters.AddWithValue("@balanceExp", decimal.TryParse(summary.CCA_BalanceExposure, out decimal balanceExp) ? (object)balanceExp : (object)0.00m);
                    command.Parameters.AddWithValue("@monthlyInst", decimal.TryParse(summary.CCA_MonthlyInstallment, out decimal monthlyInst) ? (object)monthlyInst : (object)0.00m);
                    command.Parameters.AddWithValue("@cumulativeArr", decimal.TryParse(summary.CCA_CumulativeArrears, out decimal cumulativeArr) ? (object)cumulativeArr : (object)0.00m);
                    command.Parameters.AddWithValue("@closedAcc", int.TryParse(summary.CCA_ClosedAccounts, out int closedAcc) ? (object)closedAcc : (object)0);
                    command.Parameters.AddWithValue("@adverseAcc", int.TryParse(summary.AdverseAccounts, out int adverseAcc) ? (object)adverseAcc : (object)0);
                    command.Parameters.AddWithValue("@revolvingAcc", int.TryParse(summary.RevolvingAccounts, out int revolvingAcc) ? (object)revolvingAcc : (object)0);
                    command.Parameters.AddWithValue("@instalmentAcc", int.TryParse(summary.InstalmentAccounts, out int instalmentAcc) ? (object)instalmentAcc : (object)0);
                    command.Parameters.AddWithValue("@highestJudgement", decimal.TryParse(summary.HighestJudgement, out decimal highestJudgement) ? (object)highestJudgement : (object)0.00m);

                    // CCA Past 12 Months Fields (nested object)
                    var cca12m = summary.CCA_Past_12_Months;
                    command.Parameters.AddWithValue("@CCA_12M_EnqClient", int.TryParse(cca12m?.Enquiries_by_client, out int enqClient) ? (object)enqClient : (object)0);
                    command.Parameters.AddWithValue("@CCA_12M_PosLoans", int.TryParse(cca12m?.Positive_loans, out int posLoans) ? (object)posLoans : (object)0);
                    command.Parameters.AddWithValue("@CCA_12M_HighestArr", int.TryParse(cca12m?.Highest_months_in_arrears, out int highestArr) ? (object)highestArr : (object)0);

                    // NOTE: You would repeat this pattern for NLR_Past_12/24/36_Months and CCA_Past_24/36_Months

                    command.ExecuteNonQuery();
                }
            }


            public NS_FullCreditReport Retrieve(string enquiryId)
            {
                if (string.IsNullOrEmpty(enquiryId))
                {
                    return null;
                }

                NS_FullCreditReport report = new NS_FullCreditReport { CC_ENQUIRY_ID = enquiryId, CC_RESULTS = new CCRESULTS() };
                CCRESULTS results = report.CC_RESULTS;

                // Initialize lists to prevent NullReferenceExceptions
                results.EnqCC_SRCHCRITERIA = new List<EnqCCSRCHCRITERIon>();
                results.EnqCC_CompuSCORE = new List<EnqCCCompuSCORE>();
                results.EnqCC_CPA_ACCOUNTS = new List<EnqCCCPAACCOUNT>();
                results.EnqCC_NLR_ACCOUNTS = new List<EnqCCNLRACCOUNT>(); // ADDED
                results.EnqCC_ADDRESS = new List<EnqCCADDRESS>();
                results.EnqCC_EMPLOYER = new List<EnqCCEMPLOYER>();
                results.EnqCC_TELEPHONE = new List<EnqCCTELEPHONE>(); // ADDED
                results.EnqCC_PREVENQ = new List<EnqCCPREVENQ>(); // ADDED
                results.EnqCC_PUBLIC_DEFAULTS = new List<EnqCCPUBLICDEFAULT>();
                results.NLR_SUMMARY = new NLRSUMMARY { Summary = new Summary() };

                // We use a single connection/command pattern to execute multiple SELECTs efficiently
                string sql = GetReportRetrievalSQL();

                try
                {
                    using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                    {
                        connection.Open();
                        using (SqlCommand command = new SqlCommand(sql, connection))
                        {
                            command.CommandTimeout = 60;
                            if (long.TryParse(enquiryId, out long idAsLong))
                            {
                                command.Parameters.Add("@enquiryId", SqlDbType.BigInt).Value = idAsLong;
                            }
                            else
                            {
                                command.Parameters.AddWithValue("@enquiryId", enquiryId);
                            }

                            using (SqlDataReader reader = command.ExecuteReader())
                            {
                                // 1. SearchCriteria (First Result Set)
                                if (reader.Read())
                                {
                                    results.EnqCC_SRCHCRITERIA.Add(MapSearchCriteria(reader));
                                }

                                // 2. CPA Accounts
                                if (reader.NextResult())
                                {
                                    while (reader.Read())
                                    {
                                        results.EnqCC_CPA_ACCOUNTS.Add(MapCPAAccount(reader));
                                    }
                                }

                                // 3. CompuScores
                                if (reader.NextResult())
                                {
                                    while (reader.Read())
                                    {
                                        results.EnqCC_CompuSCORE.Add(MapCompuScore(reader));
                                    }
                                }

                                // 4. ReportSummary
                                if (reader.NextResult() && reader.Read())
                                {
                                    results.NLR_SUMMARY.Summary = MapReportSummary(reader);
                                }

                                // 5. Addresses (The problematic section)
                                if (reader.NextResult())
                                {
                                    while (reader.Read())
                                    {
                                        results.EnqCC_ADDRESS.Add(MapAddress(reader));
                                    }
                                }

                                // 6. Employers
                                if (reader.NextResult())
                                {
                                    while (reader.Read())
                                    {
                                        results.EnqCC_EMPLOYER.Add(MapEmployer(reader));
                                    }
                                }

                                // 7. Telephones (NEW)
                                if (reader.NextResult())
                                {
                                    while (reader.Read())
                                    {
                                        results.EnqCC_TELEPHONE.Add(MapTelephone(reader)); // ADDED MAPPING CALL
                                    }
                                }

                                // 8. Previous Enquiries (NEW)
                                if (reader.NextResult())
                                {
                                    while (reader.Read())
                                    {
                                        results.EnqCC_PREVENQ.Add(MapPreviousEnquiry(reader)); // ADDED MAPPING CALL
                                    }
                                }

                                // 9. NLR Accounts (NEW)
                                if (reader.NextResult())
                                {
                                    while (reader.Read())
                                    {
                                        results.EnqCC_NLR_ACCOUNTS.Add(MapNLRAccount(reader)); // ADDED MAPPING CALL
                                    }
                                }

                                // 10. Public Defaults
                                if (reader.NextResult())
                                {
                                    while (reader.Read())
                                    {
                                        results.EnqCC_PUBLIC_DEFAULTS.Add(MapPublicDefault(reader));
                                    }
                                }
                            }
                        }
                    }
                    return report;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error retrieving report {enquiryId}: {ex.Message}");
                    // Log the exception
                    return null;
                }
            }

            private string GetReportRetrievalSQL()
            {
                // Use multiple SELECT statements separated by a semicolon (;)
                string sql = "";

                // SELECT 1: SearchCriteria (One-to-One)
                sql += @"
        SELECT 
            CRIT_IDNUMBER, CRIT_NAME, CRIT_SURNAME, ENQ_CNT_NAME, ENQ_DATE, DOB, GENDER, 
            ADDRESS, LOAN_AMOUNT, NET_INCOME, ENQUIRY_PURPOSE, HOMETEL, WORK_TEL, CRIT_CELL_NUM, PASSPORT_FLAG
        FROM SearchCriteria 
        WHERE CC_ENQUIRY_ID = @enquiryId;
    ";

                // SELECT 2: CPA_Accounts (One-to-Many)
                sql += @"
        SELECT 
            SUBSCRIBER_NAME, ACCOUNT_NO, ACCOUNT_TYPE_DESC, OPEN_DATE, LAST_PAYMENT_DATE, CURRENT_BAL, 
            INSTALMENT_AMOUNT, ARREARS_PERIOD, STATUS_CODE_DESC, PAYMENT_HISTORY_STATUS
        FROM CPA_Accounts 
        WHERE CC_ENQUIRY_ID = @enquiryId 
        ORDER BY OPEN_DATE DESC;
    ";

                // SELECT 3: CompuScores (One-to-Many)
                sql += @"
        SELECT 
            SCORE_TYPE, SCORE, RISK_TYPE, DECLINE_R_1, DECLINE_R_2, DECLINE_R_3, DECLINE_R_4, DECLINE_R_5, VERSION
        FROM CompuScores 
        WHERE CC_ENQUIRY_ID = @enquiryId;
    ";

                // SELECT 4: ReportSummary (One-to-One)
                sql += @"
        SELECT 
            CCA_WorstMonthsArrears, CCA_ActiveAccounts, CCA_BalanceExposure, CCA_MonthlyInstallment, CCA_ClosedAccounts, 
            AdverseAccounts, RevolvingAccounts, InstalmentAccounts, HighestJudgement,
            CCA_12M_Enquiries_by_client, CCA_12M_Positive_loans, CCA_12M_Highest_months_in_arrears
        FROM ReportSummary 
        WHERE CC_ENQUIRY_ID = @enquiryId;
    ";

                // **NEW SELECT 5: Addresses (One-to-Many)**
                sql += @"
        SELECT 
            ADDRESS_TYPE, LINE_1, LINE_2, LINE_3, LINE_4, POSTAL_CODE, ADDR_DATE_CREATED
        FROM Addresses 
        WHERE CC_ENQUIRY_ID = @enquiryId 
        ORDER BY ADDR_DATE_CREATED DESC;
    ";

                // **NEW SELECT 6: Employers (One-to-Many)**
                sql += @"
        SELECT 
            EMP_NAME, EMP_DATE, OCCUPATION, EMP_TYPE, SALARY_FREQ, PAYSLIP_REF, EMPLOYEE_NO, DATE_CREATED
        FROM Employers 
        WHERE CC_ENQUIRY_ID = @enquiryId 
        ORDER BY EMP_DATE DESC;
    ";
                // SELECT 7: Telephones (NEW)
                sql += @"
        SELECT 
            TEL_NUMBER_TYPE, TEL_NUMBER, DATE_CREATED, TEL_DATE_CREATED
        FROM Telephones 
        WHERE CC_ENQUIRY_ID = @enquiryId 
        ORDER BY DATE_CREATED DESC;
    ";

                // SELECT 8: Previous Enquiries (NEW)
                sql += @"
        SELECT 
            ENQUIRY_DATE, BRANCH_NAME, CONTACT_PERSON, TELEPHONE_NUMBER
        FROM PreviousEnquiries 
        WHERE CC_ENQUIRY_ID = @enquiryId 
        ORDER BY ENQUIRY_DATE DESC;
    ";

                // SELECT 9: NLR Accounts (NEW)
                sql += @"
        SELECT 
            SUBSCRIBER_CODE, SUBSCRIBER_NAME, ACCOUNT_NO, SUB_ACCOUNT_NO, ACCOUNT_TYPE_DESC, OPEN_DATE, LAST_PAYMENT_DATE, 
            CURRENT_BAL, INSTALMENT_AMOUNT, ARREARS_PERIOD, STATUS_CODE_DESC, PAYMENT_HISTORY_STATUS, PAYMENT_HISTORY, OVERDUE_AMOUNT, MONTH_END_DATE
        FROM NLR_Accounts 
        WHERE CC_ENQUIRY_ID = @enquiryId 
        ORDER BY OPEN_DATE DESC;
    ";

                // SELECT 10: Public Defaults
                sql += @"
        SELECT 
            FK_SUBSCR_CODE, BRANCH_NAME, ACCOUNT_REF_NUMBER, DEFAULT_AMOUNT, 
            DEFAULT_DATE, LEGAL_ACTION_CODE, LEGAL_ACTION_DESC, DATE_CREATED
        FROM PublicDefaults 
        WHERE CC_ENQUIRY_ID = @enquiryId;
    ";

                return sql;
            }

            // ----------------------------------------------------------------------------------
            // Private Mapping Methods (DRY principle)
            // ----------------------------------------------------------------------------------

            private EnqCCSRCHCRITERIon MapSearchCriteria(SqlDataReader reader)
            {
                return new EnqCCSRCHCRITERIon
                {
                    CRIT_IDNUMBER = reader["CRIT_IDNUMBER"].ToString(),
                    CRIT_NAME = reader["CRIT_NAME"].ToString(),
                    CRIT_SURNAME = reader["CRIT_SURNAME"].ToString(),
                    ENQ_CNT_NAME = reader["ENQ_CNT_NAME"].ToString(),
                    ENQ_DATE = reader.ToNullableString("ENQ_DATE"),
                    DOB = reader.ToNullableString("DOB"),
                    GENDER = reader["GENDER"].ToString(),
                    ADDRESS = reader["ADDRESS"].ToString(),
                    LOAN_AMOUNT = reader.ToNullableString("LOAN_AMOUNT"), // MONEY to string
                    NET_INCOME = reader.ToNullableString("NET_INCOME"),   // MONEY to string
                    ENQUIRY_PURPOSE = reader["ENQUIRY_PURPOSE"].ToString(),
                    HOMETEL = reader["HOMETEL"].ToString(),
                    WORK_TEL = reader["WORK_TEL"].ToString(),
                    CRIT_CELL_NUM = reader["CRIT_CELL_NUM"].ToString(),
                    PASSPORT_FLAG = reader["PASSPORT_FLAG"].ToString(),
                };
            }

            private EnqCCCPAACCOUNT MapCPAAccount(SqlDataReader reader)
            {
                return new EnqCCCPAACCOUNT
                {
                    SUBSCRIBER_NAME = reader["SUBSCRIBER_NAME"].ToString(),
                    ACCOUNT_NO = reader["ACCOUNT_NO"].ToString(),
                    ACCOUNT_TYPE_DESC = reader["ACCOUNT_TYPE_DESC"].ToString(),
                    OPEN_DATE = reader.ToNullableString("OPEN_DATE"),
                    LAST_PAYMENT_DATE = reader.ToNullableString("LAST_PAYMENT_DATE"),
                    CURRENT_BAL = reader.ToNullableString("CURRENT_BAL"), // MONEY to string
                    INSTALMENT_AMOUNT = reader.ToNullableString("INSTALMENT_AMOUNT"), // MONEY to string
                    ARREARS_PERIOD = reader.ToNullableString("ARREARS_PERIOD"), // INT to string
                    STATUS_CODE_DESC = reader["STATUS_CODE_DESC"].ToString(),
                    PAYMENT_HISTORY_STATUS = reader["PAYMENT_HISTORY_STATUS"].ToString(),
                    // Map remaining fields...
                };
            }

            private EnqCCCompuSCORE MapCompuScore(SqlDataReader reader)
            {
                return new EnqCCCompuSCORE
                {
                    SCORE_TYPE = reader["SCORE_TYPE"].ToString(),
                    SCORE = reader.ToNullableString("SCORE"), // INT to string
                    RISK_TYPE = reader["RISK_TYPE"].ToString(),
                    DECLINE_R_1 = reader["DECLINE_R_1"].ToString(),
                    DECLINE_R_2 = reader["DECLINE_R_2"].ToString(),
                    DECLINE_R_3 = reader["DECLINE_R_3"].ToString(),
                    DECLINE_R_4 = reader["DECLINE_R_4"].ToString(),
                    DECLINE_R_5 = reader["DECLINE_R_5"].ToString(),
                    VERSION = reader["VERSION"].ToString(),
                };
            }

            private Summary MapReportSummary(SqlDataReader reader)
            {
                Summary summary = new Summary
                {
                    CCA_WorstMonthsArrears = reader.ToNullableString("CCA_WorstMonthsArrears"),
                    CCA_ActiveAccounts = reader.ToNullableString("CCA_ActiveAccounts"),
                    CCA_BalanceExposure = reader.ToNullableString("CCA_BalanceExposure"),
                    CCA_MonthlyInstallment = reader.ToNullableString("CCA_MonthlyInstallment"),
                    CCA_ClosedAccounts = reader.ToNullableString("CCA_ClosedAccounts"),
                    AdverseAccounts = reader.ToNullableString("AdverseAccounts"),
                    RevolvingAccounts = reader.ToNullableString("RevolvingAccounts"),
                    InstalmentAccounts = reader.ToNullableString("InstalmentAccounts"),
                    HighestJudgement = reader.ToNullableString("HighestJudgement"),

                    // Reconstruct nested CCA_Past_12_Months
                    CCA_Past_12_Months = new CCAPast12Months
                    {
                        Enquiries_by_client = reader.ToNullableString("CCA_12M_Enquiries_by_client"),
                        Positive_loans = reader.ToNullableString("CCA_12M_Positive_loans"),
                        Highest_months_in_arrears = reader.ToNullableString("CCA_12M_Highest_months_in_arrears")
                    }
                    // You would repeat this for 24M/36M and all NLR sections...
                };
                return summary;
            }
            private EnqCCADDRESS MapAddress(SqlDataReader reader)
            {
                return new EnqCCADDRESS
                {
                    ADDRESS_TYPE = reader["ADDRESS_TYPE"].ToString(),
                    LINE_1 = reader["LINE_1"].ToString(),
                    LINE_2 = reader["LINE_2"].ToString(),
                    LINE_3 = reader["LINE_3"].ToString(),
                    LINE_4 = reader["LINE_4"].ToString(),
                    POSTAL_CODE = reader["POSTAL_CODE"].ToString(),
                    // Note: The DATE_CREATED field from the original JSON isn't stored in our table design,
                    // but we map the ADDR_DATE_CREATED (the date the address was actually recorded).
                    ADDR_DATE_CREATED = reader.ToNullableString("ADDR_DATE_CREATED")
                };
            }

            private EnqCCEMPLOYER MapEmployer(SqlDataReader reader)
            {
                return new EnqCCEMPLOYER
                {
                    EMP_NAME = reader["EMP_NAME"].ToString(),
                    EMP_DATE = reader.ToNullableString("EMP_DATE"), // Date conversion to string
                    OCCUPATION = reader["OCCUPATION"].ToString(),
                    EMP_TYPE = reader["EMP_TYPE"].ToString(),
                    SALARY_FREQ = reader["SALARY_FREQ"].ToString(),
                    PAYSLIP_REF = reader["PAYSLIP_REF"].ToString(),
                    EMPLOYEE_NO = reader["EMPLOYEE_NO"].ToString(),
                    DATE_CREATED = reader.ToNullableString("DATE_CREATED")
                };
            }

            private EnqCCTELEPHONE MapTelephone(SqlDataReader reader)
            {
                return new EnqCCTELEPHONE
                {
                    TEL_NUMBER_TYPE = reader["TEL_NUMBER_TYPE"].ToString(),
                    TEL_NUMBER = reader["TEL_NUMBER"].ToString(),
                    DATE_CREATED = reader.ToNullableString("DATE_CREATED"),
                    TEL_DATE_CREATED = reader.ToNullableString("TEL_DATE_CREATED")
                };
            }

            private EnqCCPREVENQ MapPreviousEnquiry(SqlDataReader reader)
            {
                return new EnqCCPREVENQ
                {
                    ENQUIRY_DATE = reader.ToNullableString("ENQUIRY_DATE"),
                    BRANCH_NAME = reader["BRANCH_NAME"].ToString(),
                    CONTACT_PERSON = reader["CONTACT_PERSON"].ToString(),
                    TELEPHONE_NUMBER = reader["TELEPHONE_NUMBER"].ToString()
                };
            }

            private EnqCCNLRACCOUNT MapNLRAccount(SqlDataReader reader)
            {
                return new EnqCCNLRACCOUNT
                {
                    SUBSCRIBER_CODE = reader["SUBSCRIBER_CODE"].ToString(),
                    SUBSCRIBER_NAME = reader["SUBSCRIBER_NAME"].ToString(),
                    ACCOUNT_NO = reader["ACCOUNT_NO"].ToString(),
                    SUB_ACCOUNT_NO = reader["SUB_ACCOUNT_NO"].ToString(),
                    ACCOUNT_TYPE_DESC = reader["ACCOUNT_TYPE_DESC"].ToString(),
                    OPEN_DATE = reader.ToNullableString("OPEN_DATE"),
                    LAST_PAYMENT_DATE = reader.ToNullableString("LAST_PAYMENT_DATE"),
                    CURRENT_BAL = reader.ToNullableString("CURRENT_BAL"),
                    INSTALMENT_AMOUNT = reader.ToNullableString("INSTALMENT_AMOUNT"),
                    ARREARS_PERIOD = reader.ToNullableString("ARREARS_PERIOD"),
                    STATUS_CODE_DESC = reader["STATUS_CODE_DESC"].ToString(),
                    PAYMENT_HISTORY_STATUS = reader["PAYMENT_HISTORY_STATUS"].ToString(),
                    PAYMENT_HISTORY = reader["PAYMENT_HISTORY"].ToString(),
                    OVERDUE_AMOUNT = reader.ToNullableString("OVERDUE_AMOUNT"),
                    MONTH_END_DATE = reader.ToNullableString("MONTH_END_DATE"),
                };
            }

            private EnqCCPUBLICDEFAULT MapPublicDefault(SqlDataReader reader)
            {
                return new EnqCCPUBLICDEFAULT
                {
                    FK_SUBSCR_CODE = reader["FK_SUBSCR_CODE"].ToString(),
                    BRANCH_NAME = reader["BRANCH_NAME"].ToString(),
                    ACCOUNT_REF_NUMBER = reader["ACCOUNT_REF_NUMBER"].ToString(),
                    DEFAULT_AMOUNT = reader.ToNullableString("DEFAULT_AMOUNT"),
                    DEFAULT_DATE = reader.ToNullableString("DEFAULT_DATE"),
                    LEGAL_ACTION_CODE = reader["LEGAL_ACTION_CODE"].ToString(),
                    LEGAL_ACTION_DESC = reader["LEGAL_ACTION_DESC"].ToString(),
                    DATE_CREATED = reader.ToNullableString("DATE_CREATED")
                };
            }

        }

    }
}
