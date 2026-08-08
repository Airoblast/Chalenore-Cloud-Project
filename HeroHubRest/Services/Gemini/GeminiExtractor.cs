using Dapper;
using Google.Apis.Util;
using Google.Cloud.AIPlatform.V1;
using Google.Protobuf;
using HeroHubRest.Classes;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces.Gemini;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using SharedModels.DTO;
using SharedModels.DTO.Gemini;
using SharedModels.DTO.Rules;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Graphics;
using Syncfusion.Pdf.Parsing;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using static Google.Cloud.AIPlatform.V1.GenerationConfig.Types;

namespace HeroHubRest.Services.Gemini
{
    public class GeminiExtractor : IGeminiExtractor
    {
        private readonly PredictionServiceClient _predictionServiceClient;
        private readonly string _projectId;
        private readonly string _modelName;
        private readonly string _modelNamePro;
        private readonly string _modelNameFlash;
        private readonly string _endpoint;
        private readonly string _location;
        private string Methode = "";
        private readonly string _minDocumentQuality;
        private readonly clsDatabase _db;
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString,
            PropertyNameCaseInsensitive = true
        };


        public GeminiExtractor(IConfiguration config, clsDatabase db)
        {
            _projectId = config["Gemini:ProjectId"] ?? "peerless-summit-477807-p8";
            _location = config["Gemini:Location"] ?? "global"; 
            _endpoint = config["Gemini:Endpoint"] ?? "aiplatform.googleapis.com";
            _modelName = config["Gemini:ModelName"] ?? "gemini-3.1-preview";
            _modelNamePro = config["Gemini:ModelNamePro"] ?? _modelName;
            _modelNameFlash = config["Gemini:ModelNameFlash"] ?? "gemini-3.1-flash";
            _minDocumentQuality = config["Gemini:MinDocumentQuality"] ?? "Medium";
            _db = db;

            _predictionServiceClient = new PredictionServiceClientBuilder
            {
                Endpoint = _endpoint
            }.Build();
        }

        private async Task<(int attempts, int totalPages)> IncrementAndGetFileData(string fileId)
        {
            string updateSql = @"
                UPDATE ApplicationFiles
                SET OCRAttempts = ISNULL(OCRAttempts, 0) + 1
                OUTPUT INSERTED.OCRAttempts, INSERTED.totalPages
                WHERE ID = @ID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var result = await connection.QuerySingleOrDefaultAsync(updateSql, new { ID = fileId });
                    if (result != null)
                    {
                        return (result.OCRAttempts, result.totalPages ?? 0);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in IncrementAndGetFileData: {ex.Message}");
            }
            return (1, 0);
        }

        private async Task<string> GetGeminiJsonAsync(string fileId)
        {
            string sql = "SELECT GeminiJson FROM ApplicationFiles WHERE ID = @ID";
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    return await connection.QueryFirstOrDefaultAsync<string>(sql, new { ID = fileId });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetGeminiJsonAsync: {ex.Message}");
                return null;
            }
        }

        private async Task<string> GetPageGeminiJsonAsync(string fileId, int pageNo)
        {
            string sql = "SELECT GeminiJson FROM pageRotations WHERE FileID = @FileID AND pageNo = @PageNo";
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    return await connection.QueryFirstOrDefaultAsync<string>(sql, new { FileID = fileId, PageNo = pageNo });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetPageGeminiJsonAsync: {ex.Message}");
                return null;
            }
        }

        // --- UPDATED METHOD ---
        public async Task<string> ExtractDataFromStream(Stream fileStream, string mimeType, string systemPrompt, string ApplicationID, string fileId, int pageNo = 0)
        {
            var (attempts, totalPages) = await IncrementAndGetFileData(fileId);

            // Limit is 3 attempts for single-page/stats, or totalPages + 5 for page-by-page transactions
            int threshold = ((systemPrompt == "BankStatementTransactions" || systemPrompt == "BankStatementTransactionsFlat") && totalPages > 0) ? totalPages + 5 : 3;

            if (attempts > threshold)
            {
                string errorMessage = "Maximum OCR attempts reached. Aborting to prevent infinite loop.";
                await CreateLog(new ApplicationProgressLogDto
                {
                    ApplicationID = Convert.ToDecimal(ApplicationID),
                    StepName = systemPrompt + " OCR",
                    Status = "Error",
                    Notes = errorMessage,
                    isWizard = true
                });
                //await ResetApplicationDataCapturedDate(ApplicationID);

                if ((systemPrompt == "BankStatementTransactions" || systemPrompt == "BankStatementTransactionsFlat") && pageNo > 0)
                {
                    await UpdatePageOCRStatusAsync(fileId, pageNo, false, errorMessage, null, systemPrompt);
                }
                else if (systemPrompt == "BankStatement")
                    UpdateOCRError(fileId, errorMessage);
                else if (systemPrompt == "Payslips")
                    UpdateOCRPaySlipsError(fileId, errorMessage);
                else if (systemPrompt == "IDDocument")
                    UpdateOCRIDError(fileId, errorMessage);

                return "{\"error\": \"" + errorMessage + "\"}";
            }

            // --- CSV CHECK FOR BANK STATEMENT STATS ---
            if (systemPrompt == "BankStatementStats" && mimeType.Contains("csv", StringComparison.OrdinalIgnoreCase))
            {
                string csvError = "CSV File not allowed.";
                await CreateLog(new ApplicationProgressLogDto
                {
                    ApplicationID = Convert.ToDecimal(ApplicationID),
                    StepName = systemPrompt + " OCR",
                    Status = "Error",
                    Notes = csvError,
                    isWizard = true
                });
               // await ResetApplicationDataCapturedDate(ApplicationID);
                UpdateOCRError(fileId, csvError);
                return "{\"error\": \"" + csvError + "\"}";
            }

            // 1. --- READ THE FILE FROM THE STREAM ---
            ByteString fileData = await ByteString.FromStreamAsync(fileStream);

            // --- IMAGE TO PDF CONVERSION FOR BANK STATEMENTS ---
            if ((systemPrompt == "BankStatementStats" || systemPrompt == "BankStatementTransactions" || systemPrompt == "BankStatementTransactionsFlat") && 
                mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using (PdfDocument document = new PdfDocument())
                    {
                        document.PageSettings.Size = PdfPageSize.A4;
                        document.PageSettings.Orientation = PdfPageOrientation.Portrait;
                        PdfPage page = document.Pages.Add();

                        using (MemoryStream ms = new MemoryStream(fileData.ToByteArray()))
                        {
                            PdfImage image = PdfImage.FromStream(ms);
                            float margin = 20;
                            float availableWidth = page.GetClientSize().Width - (margin * 2);
                            float availableHeight = page.GetClientSize().Height - (margin * 2);
                            float scale = Math.Min(availableWidth / image.Width, availableHeight / image.Height);
                            if (scale > 1.0f) scale = 1.0f;

                            float finalWidth = image.Width * scale;
                            float finalHeight = image.Height * scale;
                            float x = (page.GetClientSize().Width - finalWidth) / 2;
                            float y = (page.GetClientSize().Height - finalHeight) / 2;

                            page.Graphics.DrawImage(image, x, y, finalWidth, finalHeight);
                        }

                        using (MemoryStream pdfStream = new MemoryStream())
                        {
                            document.Save(pdfStream);
                            fileData = ByteString.CopyFrom(pdfStream.ToArray());
                            mimeType = "application/pdf";
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error converting image to PDF before Gemini: {ex.Message}");
                }
            }

            // 2. --- BUILD THE API REQUEST ---
            string modelName = _modelNamePro; // Default to Pro
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    string modelQuery = "SELECT Pro_Flash FROM ApplicationFiles WHERE ID = @ID";
                    string proFlash = await connection.QueryFirstOrDefaultAsync<string>(modelQuery, new { ID = fileId });
                    if (string.Equals(proFlash, "Flash", StringComparison.OrdinalIgnoreCase))
                    {
                        modelName = _modelNameFlash;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving Pro_Flash for model routing: {ex.Message}");
            }
            var modelEndpoint = $"projects/{_projectId}/locations/{_location}/publishers/google/models/{modelName}";

            GeminiPrompt geminiPrompt = new GeminiPrompt();
            geminiPrompt = await GetGeminiPrompt(systemPrompt, ApplicationID);

            var responseMimeType = systemPrompt == "BankStatementTransactionsFlat" ? "text/plain" : "application/json";
            int maxOutputTokens = systemPrompt == "BankStatementTransactionsFlat" ? 65536 : 65536;

            // Dynamically set Thinking based on model routing.
            ThinkingConfig thinkingConfig = null;
            if (modelName == _modelNameFlash)
            {
                thinkingConfig = new ThinkingConfig
                {
                    ThinkingBudget = 0 // Hard-kill thinking for Flash models to optimize speed
                };
            }
            else
            {
                // For Pro models, we must keep thinking/reasoning enabled to properly analyze scanned images/PDFs.
                // However, we cap the thinking budget (e.g., to 2,048 tokens) to ensure the model does not consume
                // the entire output token capacity on internal reasoning, leaving plenty of tokens for the final
                // JSON payload to prevent truncation errors.
                thinkingConfig = new ThinkingConfig
                {
                    ThinkingBudget = 2048
                };
            }
            var request = new GenerateContentRequest
            {
                Model = modelEndpoint,
                GenerationConfig = new GenerationConfig
                {
                    MaxOutputTokens = maxOutputTokens,
                    ResponseMimeType = responseMimeType,
                    Temperature = 0.0f,
                    ThinkingConfig = thinkingConfig // Set dynamically here
                }
            };

            var userContent = new Content { Role = "USER" };

            if (modelName == _modelNameFlash && mimeType == "application/pdf" && systemPrompt == "BankStatementTransactionsFlat")
            {
                string extractedText = "";
                try
                {
                    byte[] pdfBytes = null;
                    try
                    {
                        string pathQuery = "SELECT URL FROM ApplicationFiles WHERE ID = @ID";
                        using (var connection = new SqlConnection(_db.ConnectionString()))
                        {
                            await connection.OpenAsync();
                            string url = await connection.QueryFirstOrDefaultAsync<string>(pathQuery, new { ID = fileId });
                            if (!string.IsNullOrEmpty(url))
                            {
                                string localPath = url.Replace("https://smswizard.challenorfinance.co.za", @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot").Replace("/", "\\");
                                if (File.Exists(localPath))
                                {
                                    pdfBytes = await File.ReadAllBytesAsync(localPath);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error reading original PDF file from path: {ex.Message}");
                    }

                    if (pdfBytes == null)
                    {
                        pdfBytes = fileData.ToByteArray();
                    }

                    using (PdfLoadedDocument loadedDocument = new PdfLoadedDocument(pdfBytes))
                    {
                        var sb = new System.Text.StringBuilder();
                        for (int i = 0; i < loadedDocument.Pages.Count; i++)
                        {
                            PdfLoadedPage page = loadedDocument.Pages[i] as PdfLoadedPage;
                            if (page != null)
                            {
                                sb.AppendLine(page.ExtractText());
                            }
                        }
                        extractedText = sb.ToString();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error extracting text from PDF using Syncfusion: {ex.Message}");
                }

                userContent.Parts.Add(new Part { Text = geminiPrompt.PromptInstruction + "\n\n" + geminiPrompt.JsonSchemaDefinition + "\n\nRaw Extracted Document Text:\n" + extractedText });
            }
            else
            {
                userContent.Parts.Add(new Part { Text = geminiPrompt.PromptInstruction + "\n\r \n\r" +  geminiPrompt.JsonSchemaDefinition });
                userContent.Parts.Add(new Part { InlineData = new Blob { MimeType = mimeType, Data = fileData } });
            }

            request.Contents.Add(userContent);

            // 3. --- SEND THE REQUEST & GET THE RESPONSE ---
            try
            {
                if (systemPrompt == "BankStatement")
                {
                    Methode = "BankStatement";
                    GenerateContentResponse response = await _predictionServiceClient.GenerateContentAsync(request);
                    long? totalTokens = response.UsageMetadata?.TotalTokenCount;
                    await UpdateFileTokensAsync(fileId, totalTokens);
                    string jsonOutput = response.Candidates[0].Content.Parts[0].Text;
                    try
                    {
                        jsonOutput = CleanGeminiJson(jsonOutput);
                        BandStatementExtract _extractbs = JsonSerializer.Deserialize<BandStatementExtract>(jsonOutput, _jsonOptions);
                        if (_extractbs.audit.auditStatus != "Passed")
                        {
                            try
                            {
                                UpdateOCRError(fileId, _extractbs.audit.message);
                                InsertTransactionsAsync(_extractbs.transactions, ApplicationID).Wait();
                                await UpdateApplicationDetailsAsync(_extractbs, ApplicationID);
                                await CopyDatatoReport(ApplicationID);

                            }
                            catch
                            {

                            }


                            await CreateLog(new ApplicationProgressLogDto
                            {
                                ApplicationID = Convert.ToDecimal(ApplicationID),
                                StepName = "Bank Statement OCR",
                                Status = "Error",
                                Notes = $"Error",
                                isWizard = true
                            });
                           // await ResetApplicationDataCapturedDate(ApplicationID);
                            return jsonOutput;
                        }
                        InsertTransactionsAsync(_extractbs.transactions, ApplicationID).Wait();
                        await UpdateApplicationDetailsAsync(_extractbs, ApplicationID);
                        await CopyDatatoReport(ApplicationID);
                        UpdateOCRStatus(fileId, _extractbs.human_explanation);
                    }
                    catch (Exception ex)
                    {
                        //UpdateOCRError(fileId, ex.Message);
                        //await CreateLog(new ApplicationProgressLogDto
                        //{
                        //    ApplicationID = Convert.ToDecimal(ApplicationID),
                        //    StepName = "Bank Statement OCR",
                        //    Status = "Error",
                        //    Notes = ex.Message
                        //});
                    }
                    return jsonOutput;
                }
                if (systemPrompt == "BankStatementStats")
                {
                    Methode = "BankStatementStats";
                    try
                    {
                        string jsonOutput = await GetGeminiJsonAsync(fileId);

                        if (string.IsNullOrEmpty(jsonOutput))
                        {
                            GenerateContentResponse response = await _predictionServiceClient.GenerateContentAsync(request);
                            long? totalTokens = response.UsageMetadata?.TotalTokenCount;
                            await UpdateFileTokensAsync(fileId, totalTokens);
                            jsonOutput = response.Candidates[0].Content.Parts[0].Text;
                        }
                        
                        jsonOutput = CleanGeminiJson(jsonOutput);
                        BandStatementExtract _extractbs = JsonSerializer.Deserialize<BandStatementExtract>(jsonOutput, _jsonOptions);

                        // --- DOCUMENT VALIDATION & AUDIT ---
                        if (_extractbs.audit != null)
                        {
                            if (_extractbs.audit.is_correct_document_type == false)
                            {
                                await HandleDocumentFailureAsync(fileId, ApplicationID, "Bank Statement", "Incorrect document type", _extractbs.audit.message);
                                return "{\"error\": \"Incorrect document type. Expected Bank Statement.\", \"auditStatus\": \"Failed\"}";
                            }
                            if (GetQualityScore(_extractbs.audit.document_quality) < GetQualityScore(_minDocumentQuality))
                            {
                                string failMsg = $"Document quality is too low: {_extractbs.audit.document_quality ?? "Unknown"}. Required: {_minDocumentQuality}.";
                                await HandleDocumentFailureAsync(fileId, ApplicationID, "Bank Statement", "Bad document quality", failMsg);
                                return $"{{\"error\": \"{failMsg}\", \"auditStatus\": \"Failed\"}}";
                            }
                            else if (_extractbs.audit.auditStatus == "Failed")
                            {
                                if (_extractbs.audit.message.Contains("INSUFFICIENT_TIMELINE_COVERAGE"))
                                {
                                    await UpdateApplicationDetailsAsync(_extractbs, ApplicationID);
                                    await SaveBankStatementStatsAsync(fileId, ApplicationID, _extractbs, jsonOutput);
                                    await HandleDocumentFailureAsync(fileId, ApplicationID, "Bank Statement", "The bank statement does not cover the required timeline. less than 3 months.", "The bank statement does not cover the required timeline. less than 3 months.");
                                    return "{\"error\": \"Insufficient timeline coverage. The bank statement does not cover the required timeline.\", \"auditStatus\": \"Failed\"}";
                                }
                                else if (_extractbs.audit.message.Contains("MATHEMATICAL_BALANCING_ERROR"))
                                {
                                    // Do nothing and fall through so stats are saved, AI Message updated, and transaction extraction continues
                                }

                                else
                                {
                                    await UpdateApplicationDetailsAsync(_extractbs, ApplicationID);
                                    await SaveBankStatementStatsAsync(fileId, ApplicationID, _extractbs, jsonOutput);
                                    await HandleDocumentFailureAsync(fileId, ApplicationID, "Bank Statement", _extractbs.audit.message, _extractbs.audit.message);
                                    return jsonOutput; // Return full stats so Win Service can see the "Failed" status
                                }
                               
                            }
                        }
                        await UpdateApplicationDetailsAsync(_extractbs, ApplicationID);
                        await SaveBankStatementStatsAsync(fileId, ApplicationID, _extractbs, jsonOutput);
                        return jsonOutput;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error in BankStatementStats: {ex.Message}");
                        string displayError = ex.Message;
                        if (displayError.Contains("The document has no pages."))
                        {
                            displayError = "Document Password Protected";
                        }
                        else
                        {
                            displayError = $"Stats Extraction Error: {ex.Message}";
                        }
                        // Update DB with the error for Step 1
                        UpdateOCRError(fileId, displayError);

                        // Save the Gemini error details to the new table
                        try
                        {
                            string logSql = "INSERT INTO GeminiErrorLogs (ApplicationID, ErrorCode) VALUES (@ApplicationID, @ErrorCode)";
                            using (var logConnection = new SqlConnection(_db.ConnectionString()))
                            {
                                await logConnection.ExecuteAsync(logSql, new { ApplicationID = ApplicationID, ErrorCode = ex.Message });
                            }
                        }
                        catch (Exception logEx)
                        {
                            Console.WriteLine($"Failed to save Gemini Error Log: {logEx.Message}");
                        }

                        throw; 
                    }
                }
                if (systemPrompt == "BankStatementTransactions" || systemPrompt == "BankStatementTransactionsFlat")
                {
                    bool isFlat = systemPrompt == "BankStatementTransactionsFlat";
                    Methode = systemPrompt;

                    string jsonOutput = "";
                    if (pageNo > 0)
                    {
                        jsonOutput = await GetPageGeminiJsonAsync(fileId, pageNo);
                    }

                    long? totalTokens = null;
                    if (string.IsNullOrEmpty(jsonOutput))
                    {
                        GenerateContentResponse response = await _predictionServiceClient.GenerateContentAsync(request);
                        totalTokens = response.UsageMetadata?.TotalTokenCount;

                        if (response.Candidates == null || response.Candidates.Count == 0)
                        {
                            throw new Exception("Gemini returned no candidates. The request may have been blocked by safety filters or failed.");
                        }
                        if (response.Candidates[0].Content == null || response.Candidates[0].Content.Parts.Count == 0)
                        {
                            string finishReason = response.Candidates[0].FinishReason.ToString();
                            throw new Exception($"Gemini returned empty candidate content. Finish reason: {finishReason}");
                        }

                        var rawText = response.Candidates[0].Content.Parts[0].Text;
                        if (isFlat)
                        {
                            var parsedExtract = ParseFlatTransactions(rawText);
                            jsonOutput = JsonSerializer.Serialize(parsedExtract, _jsonOptions);
                        }
                        else
                        {
                            jsonOutput = rawText;
                        }
                    }

                    try
                    {
                        jsonOutput = CleanGeminiJson(jsonOutput);
                        BandStatementTransactionsExtract _extractbs = JsonSerializer.Deserialize<BandStatementTransactionsExtract>(jsonOutput, _jsonOptions);
                        await InsertTransactionsAsync(_extractbs.transactions, ApplicationID);
                        
                        // Update per-page status
                        if (pageNo > 0)
                        {
                            await UpdatePageOCRStatusAsync(fileId, pageNo, true, null, jsonOutput, systemPrompt, totalTokens);
                        }

                        // If Flash flat transactions on page 1, mark all other pages done with empty transactions list
                        if (isFlat && modelName == _modelNameFlash && pageNo == 1)
                        {
                            try
                            {
                                string markSql = @"
                                    UPDATE pageRotations 
                                    SET isOCR = 1, OCRError = NULL, 
                                        IsProcessingPage = 0, PageProcessingFinished = GETDATE(),
                                        GeminiJson = '{""transactions"":[]}',
                                        ExtractionMethod = @ExtractionMethod,
                                        TotalTokensPerPage = 0
                                    WHERE FileID = @FileID AND pageNo > 1";

                                using (var connection = new SqlConnection(_db.ConnectionString()))
                                {
                                    await connection.OpenAsync();
                                    await connection.ExecuteAsync(markSql, new { FileID = fileId, ExtractionMethod = systemPrompt });
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error marking other pages done: {ex.Message}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error in {systemPrompt}: {ex.Message}");
                        if (pageNo > 0)
                        {
                            await UpdatePageOCRStatusAsync(fileId, pageNo, false, ex.Message, null, systemPrompt, totalTokens);
                        }
                    }
                    return jsonOutput;
                }
                if (systemPrompt == "Payslips")
                {
                    Methode = "Payslips";
                    GenerateContentResponse response = await _predictionServiceClient.GenerateContentAsync(request);
                    long? totalTokens = response.UsageMetadata?.TotalTokenCount;
                    await UpdateFileTokensAsync(fileId, totalTokens);
                    string jsonOutput = response.Candidates[0].Content.Parts[0].Text;
                    try
                    {
                        jsonOutput = CleanGeminiJson(jsonOutput);
                        dtoPayslip _extract = JsonSerializer.Deserialize<dtoPayslip>(jsonOutput, _jsonOptions);

                        // --- DOCUMENT TYPE VALIDATION ---
                        if (_extract.extracted_data?.audit != null && _extract.extracted_data.audit.is_correct_document_type == false)
                        {
                            await HandleDocumentFailureAsync(fileId, ApplicationID, "Payslip", "Incorrect document type", "File uploaded is not a valid payslip.");
                            return "{\"error\": \"Incorrect document type. Expected Payslip.\"}";
                        }

                        if (_extract.extracted_data?.audit != null)
                        {
                            if (GetQualityScore(_extract.extracted_data.audit.document_quality) < GetQualityScore(_minDocumentQuality))
                            {
                                string failMsg = $"Document quality is too low: {_extract.extracted_data.audit.document_quality ?? "Unknown"}. Required: {_minDocumentQuality}.";
                                await HandleDocumentFailureAsync(fileId, ApplicationID, "Payslip", "Bad document quality", failMsg);
                                return $"{{\"error\": \"{failMsg}\"}}";
                            }
                        }

                        // Save JSON and Rotations to DB (Same as Bank Statements)
                        await SaveDocumentOcrDataAsync(fileId, ApplicationID, _extract.pageRotations, _extract.human_explanation, false, jsonOutput);

                        await CreateLog(new ApplicationProgressLogDto
                        {
                            ApplicationID = Convert.ToDecimal(ApplicationID),
                            StepName = "Pay Slips / Letter from employer OCR",
                            Status = "Inprogress",
                            Notes = "Completed"
                        });
                        return jsonOutput;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error deserializing/saving Payslip OCR data: {ex.Message}");
                    }
                    return jsonOutput;
                }
                if (systemPrompt == "IDDocument")
                {
                    Methode = "IDDocument";
                    GenerateContentResponse response = await _predictionServiceClient.GenerateContentAsync(request);
                    long? totalTokens = response.UsageMetadata?.TotalTokenCount;
                    await UpdateFileTokensAsync(fileId, totalTokens);
                    string jsonOutput = response.Candidates[0].Content.Parts[0].Text;
                    try
                    {
                        jsonOutput = CleanGeminiJson(jsonOutput);
                        IDDoc_DTO _extract = JsonSerializer.Deserialize<IDDoc_DTO>(jsonOutput, _jsonOptions);

                        // --- DOCUMENT TYPE VALIDATION ---
                        if (_extract.audit != null && _extract.audit.is_correct_document_type == false)
                        {
                            await HandleDocumentFailureAsync(fileId, ApplicationID, "ID Document", "Incorrect document type", "File uploaded is not a valid ID document.");
                            return "{\"error\": \"Incorrect document type. Expected ID Document.\"}";
                        }
                        if (_extract.audit != null)
                        {
                            if (GetQualityScore(_extract.audit.document_quality) < GetQualityScore(_minDocumentQuality))
                            {
                                string failMsg = $"Document quality is too low: {_extract.audit.document_quality ?? "Unknown"}. Required: {_minDocumentQuality}.";
                                await HandleDocumentFailureAsync(fileId, ApplicationID, "ID Document", "Bad document quality", failMsg);
                                return $"{{\"error\": \"{failMsg}\"}}";
                            }
                        }
                        if (_extract.audit != null && _extract.audit.passed == false)
                        {
                            await HandleDocumentFailureAsync(fileId, ApplicationID, "ID Document", _extract.audit.message, "Document Audit Failed");
                            return "{\"error\": \"Document Audit Failed " + _extract.audit.message + "\"}";
                        }

                        // Save JSON and Rotations to DB (Same as Bank Statements)
                        await SaveDocumentOcrDataAsync(fileId, ApplicationID, _extract.pageRotations, _extract.human_explanation, false, jsonOutput);

                        await CreateLog(new ApplicationProgressLogDto
                        {
                            ApplicationID = Convert.ToDecimal(ApplicationID),
                            StepName = "ID Document OCR",
                            Status = "Inprogress",
                            Notes = "Completed"
                        });

                        return jsonOutput;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error deserializing/saving ID Document OCR data: {ex.Message}");
                    }
                    return jsonOutput;
                }
                
                return null;

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calling Gemini API: {ex.Message}");
                
                // Specifically log per-page failures if applicable
                if ((systemPrompt == "BankStatementTransactions" || systemPrompt == "BankStatementTransactionsFlat") && pageNo > 0)
                {
                    await UpdatePageOCRStatusAsync(fileId, pageNo, false, $"API Error: {ex.Message}", null, systemPrompt);
                }

                string displayError = ex.Message;
                if (displayError.Contains("The document has no pages."))
                {
                    displayError = "Document Password Protected";
                }

                await CreateLog(new ApplicationProgressLogDto
                {
                    ApplicationID = Convert.ToDecimal(ApplicationID),
                    StepName = Methode + " OCR",
                    Status = "Error",
                    Notes = displayError,
                    isWizard = true
                });
                //await ResetApplicationDataCapturedDate(ApplicationID);
                return null;
            }
        }

        public async Task InsertTransactionsAsync(List<Transaction> transactions, string ApplicationID)
        {
            if (transactions == null || !transactions.Any()) return;

            string insertSql = @"
               INSERT INTO ApplicationsBankTransactions
                         (ApplicationID, TransactionDate, Description, AccountNumber, Category, RunningTotal, AmountIn, AmountOut, Fee)
VALUES        (@ApplicationID,@TransactionDate,@Description, @AccountNumber, @Category,@RunningTotal,@AmountIn,@AmountOut,@Fee)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                using (var sqlTransaction = connection.BeginTransaction())
                {
                    try
                    {
                        foreach (var transaction in transactions)
                        {
                            DateTime? transDate = null;
                            if (DateTime.TryParse(transaction.date, out DateTime parsedDate))
                                transDate = parsedDate;

                            await connection.ExecuteAsync(insertSql, new
                            {
                                ApplicationID = ApplicationID,
                                TransactionDate = transDate,
                                Description = transaction.description,
                                AccountNumber = transaction.accountNumber,
                                Category = transaction.category,
                                RunningTotal = transaction.Balance,
                                AmountIn = transaction.credit ?? 0,
                                AmountOut = transaction.debit ?? 0,
                                Fee = 0
                            }, sqlTransaction);
                        }
                        sqlTransaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        sqlTransaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private async Task SaveBankStatementStatsAsync(string fileId, string ApplicationID, BandStatementExtract extract, string jsonOutput = null)
        {
            // 1. Update ApplicationFiles with totalPages, totalTransactions, and status messages
            string updateFileSql = @"
                UPDATE ApplicationFiles 
                SET totalPages = @TotalPages, 
                    totalTransactions = @TotalTransactions,
                    AiMessage = @AiMessage,
                    ErrorMessage = NULL,
                    Error = @IsError,
                    OCRAttempts = 0,
                    GeminiJson = ISNULL(@GeminiJson, GeminiJson)
                WHERE ID = @ID";

            // 2. Clear old page rotations and insert new ones
            string deleteRotationsSql = "DELETE FROM pageRotations WHERE FileID = @ID";
            string insertRotationSql = "INSERT INTO pageRotations (FileID, pageNo, rotationNeeded, ActualPageNo) VALUES (@FileID, @PageNo, @Rotation, @ActualPageNo)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Update File Stats
                        bool isMathError = extract.audit?.message?.Contains("MATHEMATICAL_BALANCING_ERROR") == true;
                        bool isSurnameMismatch = extract.audit?.message?.Contains("SURNAME_MISMATCH") == true;
                        bool isFailed = (extract.audit?.auditStatus == "Failed") && !isMathError && !isSurnameMismatch;
                        string aiMessage = (isMathError || isSurnameMismatch) ? extract.audit.message : (extract.human_explanation ?? "Stats extracted successfully.");

                        await connection.ExecuteAsync(updateFileSql, new
                        {
                            TotalPages = extract.metadata?.totalPages ?? 0,
                            TotalTransactions = extract.metadata?.totalTransactions ?? 0,
                            AiMessage = aiMessage,
                            IsError = isFailed ? 1 : 0,
                            GeminiJson = jsonOutput,
                            ID = fileId
                        }, transaction);

                        // Update Page Rotations
                        await connection.ExecuteAsync(deleteRotationsSql, new { ID = fileId }, transaction);
                        if (extract.pageRotations != null)
                        {
                            foreach (var rot in extract.pageRotations)
                            {
                                await connection.ExecuteAsync(insertRotationSql, new
                                {
                                    FileID = fileId,
                                    PageNo = rot.pageNo,
                                    Rotation = rot.rotationNeeded,
                                    ActualPageNo = rot.actualPageNo
                                }, transaction);
                            }
                        }

                        // Update Application Details (Bank info)
                        //await UpdateApplicationDetailsAsync(extract, ApplicationID, transaction);

                        transaction.Commit();
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private async Task SaveDocumentOcrDataAsync(string fileId, string ApplicationID, List<PageRotation> rotations, string humanExplanation, bool isError, string jsonOutput)
        {
            string updateFileSql = @"
                UPDATE ApplicationFiles 
                SET totalPages = @TotalPages, 
                    AiMessage = @AiMessage,
                    ErrorMessage = NULL,
                    Error = @IsError,
                    isOCR = 1,
                    OCRAttempts = 0,
                    GeminiJson = ISNULL(@GeminiJson, GeminiJson)
                WHERE ID = @ID";

            string deleteRotationsSql = "DELETE FROM pageRotations WHERE FileID = @ID";
            string insertRotationSql = "INSERT INTO pageRotations (FileID, pageNo, rotationNeeded, ActualPageNo) VALUES (@FileID, @PageNo, @Rotation, @ActualPageNo)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Update File Stats
                        await connection.ExecuteAsync(updateFileSql, new
                        {
                            TotalPages = rotations?.Count ?? 1,
                            AiMessage = humanExplanation ?? "OCR processed successfully.",
                            IsError = isError ? 1 : 0,
                            GeminiJson = jsonOutput,
                            ID = fileId
                        }, transaction);

                        // Update Page Rotations
                        await connection.ExecuteAsync(deleteRotationsSql, new { ID = fileId }, transaction);
                        if (rotations != null)
                        {
                            foreach (var rot in rotations)
                            {
                                await connection.ExecuteAsync(insertRotationSql, new
                                {
                                    FileID = fileId,
                                    PageNo = rot.pageNo,
                                    Rotation = rot.rotationNeeded,
                                    ActualPageNo = rot.actualPageNo
                                }, transaction);
                            }
                        }

                        transaction.Commit();
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<bool> RotateAndOrderFileAsync(string fileId, List<PageRotation> rotations = null)
        {
            try
            {
                // 1. Get File details from DB
                string sql = "SELECT URL, DocumentType FROM ApplicationFiles WHERE ID = @ID";
                string url = "";
                string docType = "";
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var fileDetails = await connection.QueryFirstOrDefaultAsync<dynamic>(sql, new { ID = fileId });
                    if (fileDetails != null)
                    {
                        url = fileDetails.URL;
                        docType = fileDetails.DocumentType;
                    }
                }

                if (string.IsNullOrEmpty(url))
                {
                    Console.WriteLine($"RotateAndOrderFileAsync: URL not found for FileId {fileId}");
                    return false;
                }

                // 2. Resolve Local Path
                string localPath = url.Replace("https://smswizard.challenorfinance.co.za", @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot").Replace("/", "\\");
                if (!File.Exists(localPath))
                {
                    Console.WriteLine($"RotateAndOrderFileAsync: File not found at local path {localPath}");
                    return false;
                }

                // 3. If rotations list not provided, load from DB pageRotations table
                if (rotations == null || !rotations.Any())
                {
                    string rotationsSql = "SELECT pageNo, rotationNeeded, ActualPageNo FROM pageRotations WHERE FileID = @FileID";
                    using (var connection = new SqlConnection(_db.ConnectionString()))
                    {
                        await connection.OpenAsync();
                        var dbRotations = await connection.QueryAsync<PageRotation>(rotationsSql, new { FileID = fileId });
                        rotations = dbRotations.ToList();
                    }
                }

                if (rotations == null || !rotations.Any())
                {
                    // No rotations stored, mark rotated = 1 and return true
                    await MarkAsRotatedInDbAsync(fileId);
                    return true;
                }

                string extension = Path.GetExtension(localPath).ToLower();

                if (extension == ".pdf")
                {
                    await RotateAndOrderPdfAsync(fileId, localPath, rotations);
                }
                else if (extension == ".jpg" || extension == ".jpeg" || extension == ".png")
                {
                    await RotateAndScaleImageAsync(fileId, localPath, rotations);
                }

                // 4. Mark rotated = 1 in DB
                await MarkAsRotatedInDbAsync(fileId);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in RotateAndOrderFileAsync: {ex.Message}");
                return false;
            }
        }

        private async Task RotateAndOrderPdfAsync(string fileId, string localPath, List<PageRotation> rotations)
        {
            byte[] fileBytes = await File.ReadAllBytesAsync(localPath);
            using (PdfLoadedDocument loadedDocument = new PdfLoadedDocument(fileBytes))
            {
                List<PageRotation> allPages = new List<PageRotation>();
                for (int i = 0; i < loadedDocument.Pages.Count; i++)
                {
                    int originalPageNo = i + 1;
                    var rot = rotations.FirstOrDefault(r => r.pageNo == originalPageNo);
                    if (rot != null)
                    {
                        allPages.Add(rot);
                    }
                    else
                    {
                        allPages.Add(new PageRotation
                        {
                            pageNo = originalPageNo,
                            actualPageNo = originalPageNo,
                            rotationNeeded = 0
                        });
                    }
                }

                var sortedPages = allPages.OrderBy(p => p.actualPageNo > 0 ? p.actualPageNo : p.pageNo).ToList();

                bool orderChanged = false;
                for (int j = 0; j < sortedPages.Count; j++)
                {
                    if (sortedPages[j].pageNo != j + 1)
                    {
                        orderChanged = true;
                        break;
                    }
                }

                bool rotationNeeded = sortedPages.Any(p => p.rotationNeeded != 0);

                if (orderChanged || rotationNeeded)
                {
                    string directory = Path.GetDirectoryName(localPath);
                    string fileNameWithoutExt = Path.GetFileNameWithoutExtension(localPath);
                    string extension = Path.GetExtension(localPath);

                    // Generate a new distinct file name to completely avoid original file locks
                    string newFileName = $"{fileNameWithoutExt}_rotated{extension}";
                    string newLocalPath = Path.Combine(directory, newFileName);

                    if (orderChanged)
                    {
                        using (PdfDocument newDocument = new PdfDocument())
                        {
                            foreach (var pageInfo in sortedPages)
                            {
                                PdfPageBase importedPage = newDocument.ImportPage(loadedDocument, pageInfo.pageNo - 1);

                                if (pageInfo.rotationNeeded != 0)
                                {
                                    int currentRotation = (int)loadedDocument.Pages[pageInfo.pageNo - 1].Rotation * 90;
                                    int targetRotation = (currentRotation + pageInfo.rotationNeeded) % 360;
                                    if (targetRotation < 0) targetRotation += 360;

                                    newDocument.Pages[newDocument.Pages.Count - 1].Rotation = GetRotationAngle(targetRotation);
                                }
                            }

                            newDocument.Save(newLocalPath);
                        }
                    }
                    else if (rotationNeeded)
                    {
                        foreach (var pageInfo in sortedPages)
                        {
                            if (pageInfo.rotationNeeded != 0)
                            {
                                PdfLoadedPage page = loadedDocument.Pages[pageInfo.pageNo - 1] as PdfLoadedPage;
                                if (page != null)
                                {
                                    int currentRotation = (int)page.Rotation * 90;
                                    int targetRotation = (currentRotation + pageInfo.rotationNeeded) % 360;
                                    if (targetRotation < 0) targetRotation += 360;

                                    page.Rotation = GetRotationAngle(targetRotation);
                                }
                            }
                        }

                        loadedDocument.Save(newLocalPath);
                    }

                    // Update DB to point to the new rotated PDF
                    string newUrl = newLocalPath.Replace(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot", "https://smswizard.challenorfinance.co.za").Replace("\\", "/");
                    string updateSql = "UPDATE ApplicationFiles SET URL = @URL, FileName = @FileName WHERE ID = @ID";
                    using (var connection = new SqlConnection(_db.ConnectionString()))
                    {
                        await connection.OpenAsync();
                        await connection.ExecuteAsync(updateSql, new { URL = newUrl, FileName = newFileName, ID = fileId });
                    }
                }
            }
        }

        private async Task RotateAndScaleImageAsync(string fileId, string imagePath, List<PageRotation> rotations)
        {
            await StandardizeImageToPdfAsync(fileId, imagePath, rotations);
            
            // Clean up the original image if standardizing created a PDF and renamed the link
            string pdfPath = Path.ChangeExtension(imagePath, ".pdf");
            if (File.Exists(imagePath) && pdfPath != imagePath)
            {
                try
                {
                    File.Delete(imagePath);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error deleting original image file {imagePath}: {ex.Message}");
                }
            }
        }

        private async Task MarkAsRotatedInDbAsync(string fileId)
        {
            string updateSql = "UPDATE ApplicationFiles SET isRotated = 1 WHERE ID = @ID";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(updateSql, new { ID = fileId });
            }
        }

        private async Task UpdatePageOCRStatusAsync(string fileId, int pageNo, bool success, string error, string jsonOutput = null, string method = null, long? tokenCount = null)
        {
            string updateSql = @"
                UPDATE pageRotations 
                SET isOCR = @isOCR, OCRError = @OCRError, 
                    IsProcessingPage = 0, PageProcessingFinished = GETDATE(),
                    GeminiJson = ISNULL(@GeminiJson, GeminiJson),
                    ExtractionMethod = @ExtractionMethod,
                    TotalTokensPerPage = @TotalTokensPerPage
                WHERE FileID = @FileID AND pageNo = @PageNo";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    await connection.ExecuteAsync(updateSql, new
                    {
                        isOCR = success ? 1 : 0,
                        OCRError = error,
                        GeminiJson = jsonOutput,
                        ExtractionMethod = method,
                        TotalTokensPerPage = tokenCount,
                        FileID = fileId,
                        PageNo = pageNo
                    });

                    // Aggregate file-level tokens whenever page-level tokens are saved
                    await AggregateAndSaveFileTokensAsync(fileId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating page OCR status: {ex.Message}");
            }
        }

        private async Task UpdateFileTokensAsync(string fileId, long? statsTokens)
        {
            string updateSql = @"
                UPDATE ApplicationFiles
                SET StatsTokensUsed = @StatsTokensUsed,
                    TotalTokensUsed = ISNULL(@StatsTokensUsed, 0) + (
                        SELECT ISNULL(SUM(TotalTokensPerPage), 0)
                        FROM pageRotations
                        WHERE FileID = @FileID
                    )
                WHERE ID = @FileID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    await connection.ExecuteAsync(updateSql, new { StatsTokensUsed = statsTokens, FileID = fileId });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating file tokens: {ex.Message}");
            }
        }

        private async Task AggregateAndSaveFileTokensAsync(string fileId)
        {
            string updateSql = @"
                UPDATE ApplicationFiles
                SET TotalTokensUsed = ISNULL(StatsTokensUsed, 0) + (
                    SELECT ISNULL(SUM(TotalTokensPerPage), 0)
                    FROM pageRotations
                    WHERE FileID = @FileID
                )
                WHERE ID = @FileID";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    await connection.ExecuteAsync(updateSql, new { FileID = fileId });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error aggregating file tokens: {ex.Message}");
            }
        }

        private string CleanGeminiJson(string rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
                return string.Empty;

            string cleaned = rawJson.Trim();

            // Remove markdown code block markers
            if (cleaned.StartsWith("```"))
            {
                int jsonStartIndex = cleaned.IndexOf('{');
                int jsonEndIndex = cleaned.LastIndexOf('}');
                if (jsonStartIndex >= 0 && jsonEndIndex > jsonStartIndex)
                {
                    cleaned = cleaned.Substring(jsonStartIndex, jsonEndIndex - jsonStartIndex + 1);
                }
                else
                {
                    if (cleaned.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
                    {
                        cleaned = cleaned.Substring(7);
                    }
                    else if (cleaned.StartsWith("```"))
                    {
                        cleaned = cleaned.Substring(3);
                    }

                    if (cleaned.EndsWith("```"))
                    {
                        cleaned = cleaned.Length >= 3 ? cleaned.Substring(0, cleaned.Length - 3) : string.Empty;
                    }
                    cleaned = cleaned.Trim();
                }
            }

            // Extract the first matched JSON object { ... } or array [ ... ] if there is surrounding text
            int firstCurly = cleaned.IndexOf('{');
            int lastCurly = cleaned.LastIndexOf('}');
            int firstSquare = cleaned.IndexOf('[');
            int lastSquare = cleaned.LastIndexOf(']');

            int startIdx = -1;
            int endIdx = -1;

            if (firstCurly >= 0 && lastCurly > firstCurly)
            {
                startIdx = firstCurly;
                endIdx = lastCurly;
            }

            if (firstSquare >= 0 && lastSquare > firstSquare)
            {
                if (startIdx == -1 || firstSquare < startIdx)
                {
                    startIdx = firstSquare;
                    endIdx = lastSquare;
                }
            }

            if (startIdx >= 0 && endIdx > startIdx)
            {
                cleaned = cleaned.Substring(startIdx, endIdx - startIdx + 1);
            }

            return cleaned;
        }

        private async Task UpdateApplicationDetailsAsync(BandStatementExtract _Extract, string ApplicationID, IDbTransaction transaction = null)
        {
            if (_Extract == null) return;

            string updateSql = @"UPDATE       ApplicationData
SET                BankName = @BankName, Branch = @Branch, AccountNo = @AccountNo, AccountType = @AccountType
WHERE        (ApplicationID = @ApplicationID)";

            object accountNoVal = DBNull.Value;
            if (!string.IsNullOrEmpty(_Extract.accountNumber))
            {
                string cleanAccountNo = new string(_Extract.accountNumber.Where(char.IsDigit).ToArray());
                if (!string.IsNullOrEmpty(cleanAccountNo) && decimal.TryParse(cleanAccountNo, out decimal parsedAcc))
                {
                    accountNoVal = parsedAcc;
                }
            }

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                if (transaction == null)
                {
                    await connection.OpenAsync();
                    await connection.ExecuteAsync(updateSql, new
                    {
                        ApplicationID = ApplicationID,
                        BankName = _Extract.bankName,
                        Branch = _Extract.branchCode,
                        AccountNo = accountNoVal,
                        AccountType = _Extract.accountType
                    });
                }
                else
                {
                    await transaction.Connection.ExecuteAsync(updateSql, new
                    {
                        ApplicationID = ApplicationID,
                        BankName = _Extract.bankName,
                        Branch = _Extract.branchCode,
                        AccountNo = accountNoVal,
                        AccountType = _Extract.accountType
                    }, transaction);
                }
            }
        }

        public async Task UpdateApplicationEmploymentDetailsAsync(dtoPayslip _Extract, string ApplicationID)
        {
            if (_Extract == null) return;

            //clsDatabase _db = new clsDatabase();
            string insertSql = @"UPDATE ApplicationData
                         SET Months_employed = @monthsEmplyed, EmployerName = @EmployerName, Phone_work_area_code = @WorkCode, 
                             Phone_work_number = @WorkNo, EmployerAddress1 = @Address1, EmployerAddress2 = @Address2, 
                             EmployerClockNo = @Clockno, EmployerOcupation = @Ocupation, EmployerNetSalery = @NetSalery, 
                             EmployerHowLongYears = @Years, EmployerHowLongMonths = @Months, EmployerDepartment = @Department, 
                             EmployerPayDate = @Payday, EmployerNameOfSupervisor = @Supervisor, EmployerHREmail = @HREmail
                         WHERE (ApplicationID = @ApplicationID)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                using (var sqlTransaction = connection.BeginTransaction())
                {
                    try
                    {
                        using (var command = new SqlCommand(insertSql, connection, sqlTransaction))
                        {
                            command.Parameters.Add("@ApplicationID", SqlDbType.Int).Value = ApplicationID;
                            command.Parameters.Add("@monthsEmplyed", SqlDbType.NVarChar, 255).Value = "" ?? (object)DBNull.Value;

                            // 1. Keep '?' on employer
                            // 2. Remove '?' from companyname (strings don't strictly need it, but it's safe)
                            command.Parameters.Add("@EmployerName", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employer?.companyname ?? (object)DBNull.Value;

                            // FIX 1: Remove '?' from tel_code and tel
                            // The '?' after employer protects the whole chain.
                            command.Parameters.Add("@WorkCode", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employer?.tel_code?.ToString() ?? (object)DBNull.Value;
                            command.Parameters.Add("@WorkNo", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employer?.tel?.ToString() ?? (object)DBNull.Value;

                            command.Parameters.Add("@Address1", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employer?.address ?? (object)DBNull.Value;
                            command.Parameters.Add("@Address2", SqlDbType.NVarChar, 255).Value = "" ?? (object)DBNull.Value;

                            command.Parameters.Add("@Clockno", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employee?.employee_number ?? (object)DBNull.Value;
                            command.Parameters.Add("@Ocupation", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employee?.department ?? (object)DBNull.Value;

                            // FIX 2: Remove '?' from net_pay (double)
                            command.Parameters.Add("@NetSalery", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.summary?.net_pay.ToString() ?? (object)DBNull.Value;

                            // FIX 3: Remove '?' from years/months (int)
                            command.Parameters.Add("@Years", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employee?.years_employed.ToString() ?? (object)DBNull.Value;
                            command.Parameters.Add("@Months", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employee?.months_employed.ToString() ?? (object)DBNull.Value;

                            command.Parameters.Add("@Department", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employee?.department ?? (object)DBNull.Value;
                            command.Parameters.Add("@Payday", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.pay_day ?? (object)DBNull.Value;
                            command.Parameters.Add("@Supervisor", SqlDbType.NVarChar, 255).Value = _Extract.extracted_data.employee?.supervisor ?? (object)DBNull.Value;
                            command.Parameters.Add("@HREmail", SqlDbType.NVarChar, 255).Value = "" ?? (object)DBNull.Value;

                            await command.ExecuteNonQueryAsync();
                        }
                        sqlTransaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        sqlTransaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<bool> CopyDatatoReport(string ApplicationID)
        {
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();

                // 1. Deactivate any previous active report
                string deactivateSql = "UPDATE AffordabilityReport SET Active = 0 WHERE ApplicationId = @ApplicationID AND Active = 1";
                using (var deactivateCmd = new SqlCommand(deactivateSql, connection))
                {
                    deactivateCmd.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    await deactivateCmd.ExecuteNonQueryAsync();
                }

                // 2. Always create a new ID and insert the active report header
                string reportID = _db.Get_NextNo("AfordabilityR", "", 0);
                string insertHeaderSql = @"INSERT INTO AffordabilityReport (AffordabilityReportId, ApplicationId, ReportDate, Status, Active)
                                   VALUES (@ReportID, @ApplicationID, GETDATE(), N'InProgress', 1)

                                   UPDATE ApplicationsBankTransactions
                                   SET AffordabilityReportId = @ReportID
                                   WHERE ApplicationID = @ApplicationID AND AffordabilityReportId IS NULL";
                using (var insertCmd = new SqlCommand(insertHeaderSql, connection))
                {
                    insertCmd.Parameters.AddWithValue("@ReportID", reportID);
                    insertCmd.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    await insertCmd.ExecuteNonQueryAsync();
                }

                // 3. Insert fresh Salary items from bank transactions for this report
                string insertItemsSql = @"
            INSERT INTO AffordabilityItem (AffordabilityReportId, ItemType, Source, Date, Description, Amount, IsRecurring, isManual, Notes, IsDebit)
            SELECT @ReportID, 'Salary', 'BankStatement', TransactionDate, 'Salary', AmountIn, 1, 0, NULL, 0
            FROM ApplicationsBankTransactions
            WHERE (Category = 'Salary') AND (ApplicationID = @ApplicationID) AND (AffordabilityReportId = @ReportID)";

                using (var insertItemsCmd = new SqlCommand(insertItemsSql, connection))
                {
                    insertItemsCmd.Parameters.AddWithValue("@ReportID", reportID);
                    insertItemsCmd.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    await insertItemsCmd.ExecuteNonQueryAsync();
                }

                // 4. Continue with existing processing logic
                await CleanDescriptions(ApplicationID);
                await CopyAdditionalReport(ApplicationID, reportID);
                await CopyExpencesReport(ApplicationID, reportID);
                await CopyExpencesFeesReport(ApplicationID, reportID);
                await CopyDebitOrdersReport(ApplicationID, reportID);
                await CopyExperianReport(ApplicationID, reportID);
                await CopyExperianReportNLR(ApplicationID, reportID);
                await UpdateAffordabilityReport(ApplicationID);

                await CreateLog(new ApplicationProgressLogDto
                {
                    ApplicationID = Convert.ToDecimal(ApplicationID),
                    StepName = "Bank Statement OCR",
                    Status = "Inprogress",
                    Notes = "Completed"
                });

                return true;
            }
        }

        public async Task<bool> CopyDatatoReport_OLD(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                string ID = _db.Get_NextNo("AfordabilityR", "", 0);
                connection.Open();
                string updateSql = @"INSERT INTO AffordabilityReport
                          (AffordabilityReportId, ApplicationId, ReportDate, Status)
VALUES        (" + ID + @"," + ApplicationID + @", GETDATE(), N'InProgress')
 
Insert into AffordabilityItem
SELECT " + ID + @" as 'AffordabilityReportId', 'Salary' as 'ItemType', 'BankStatement' as 'Source', TransactionDate,'Salary' as Description , AmountIn, 1 as 'Recuring', 0 as isManual, null as Notes,0 as IsDebit
FROM 
    ApplicationsBankTransactions
WHERE
    (Category = 'Salary') AND (ApplicationsBankTransactions.ApplicationID = " + ApplicationID + ");";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ID);
                    command.ExecuteNonQuery();
                }

                await CleanDescriptions(ApplicationID);
                await CopyAdditionalReport(ApplicationID, ID);
                await CopyExpencesReport(ApplicationID, ID);
                await CopyExpencesFeesReport(ApplicationID, ID);
                await CopyDebitOrdersReport(ApplicationID, ID);
                await CopyExperianReport(ApplicationID, ID);
                await UpdateAffordabilityReport(ApplicationID);
                await CreateLog(new ApplicationProgressLogDto
                {
                    ApplicationID = Convert.ToDecimal(ApplicationID),
                    StepName = "Bank Statement OCR",
                    Status = "Inprogress",
                    Notes = $"Completed"
                });
                return true;
            }
        }

        private async Task CopyAdditionalReport(string ApplicationID, string ID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"WITH RecurringTransactions AS (
    -- 1. Identify pairs of (Description, AmountIn) that appear more than once
    SELECT
        Description
    FROM
        ApplicationsBankTransactions
    WHERE
        
        AmountIn IS NOT NULL AND AmountIn > 100 AND
        (Category Like '%OtherIncome%') AND
        (ApplicationID = " + ApplicationID + @") AND (AffordabilityReportId = " + ID + @")
    GROUP BY
        Description
    HAVING
        -- This is the key: filter to only include combinations that occurred at least twice
        COUNT(Id) > 1
)

insert into [dbo].[AffordabilityItem]
  SELECT " + ID + @" as 'AffordabilityReportId', 'AdditionalIncome' as 'ItemType', 'BankStatement' as 'Source', T.TransactionDate, T.Description , T.AmountIn, 1 as 'Recuring', 0 as isManual, null as Notes,0 as IsDebit
    -- You can add other fields like AmountIn, Fee, RunningTotal if needed
FROM
    ApplicationsBankTransactions AS T
INNER JOIN
    RecurringTransactions AS R
    ON T.Description = R.Description
WHERE AmountIn <> 0 AND T.AffordabilityReportId = " + ID + @"
ORDER BY
    T.Description,
    T.AmountIn,
    T.TransactionDate";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private async Task CopyExpencesReport(string ApplicationID, string ID)
        {
            // clsDatabase _db = new clsDatabase(configuration);
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"WITH RecurringTransactions AS (
    SELECT
        Description,
        AmountOut
    FROM
        ApplicationsBankTransactions
    WHERE
        
        AmountOut IS NOT NULL AND AmountOut > 100 AND
        (ApplicationID = " + ApplicationID + @") AND (Category Like '%MonthlyExpence%') AND (AffordabilityReportId = " + ID + @")
    GROUP BY
        Description,
        AmountOut
    HAVING
        -- This is the key: filter to only include combinations that occurred at least twice
        COUNT(Id) > 1
)

insert into [dbo].[AffordabilityItem]
SELECT " + ID + @" as 'AffordabilityReportId', 'MonthlyExpense' as 'ItemType', 'BankStatement' as 'Source', T.TransactionDate, T.Description , T.AmountOut, 1 as 'Recuring', 0 as isManual, null as Notes,0 as IsDebit

FROM
    ApplicationsBankTransactions AS T
INNER JOIN
    RecurringTransactions AS R
    ON T.Description = R.Description
    AND T.AmountOut = R.AmountOut
WHERE T.AffordabilityReportId = " + ID + @"
ORDER BY
    T.Description,
    T.AmountOut,
    T.TransactionDate";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private async Task CopyExpencesFeesReport(string ApplicationID, string ID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"WITH RecurringTransactions AS (
    SELECT
       SUM(AmountOut) as AmountOut,
       EOMONTH(TransactionDate) AS TransactionMonth
    FROM
       ApplicationsBankTransactions
    WHERE
       AmountOut IS NOT NULL AND
       ApplicationID = " + ApplicationID + @" AND 
       Category Like '%fees%' AND (AffordabilityReportId = " + ID + @")
    GROUP BY
       EOMONTH(TransactionDate)
)

INSERT INTO [dbo].[AffordabilityItem] 
     (AffordabilityReportId, ItemType, Source, Date, Description, Amount, IsRecurring, IsManual, Notes, IsDebit)
SELECT 
    " + ID + @" as 'AffordabilityReportId', 
    'MonthlyExpense' as 'ItemType', 
    'BankStatement' as 'Source', 
    COALESCE(MAX(TransactionMonth), GETDATE()), -- Uses the most recent month from the data (e.g., 2026-03-31)
    'Average Monthly Fees' as Description, 
    COALESCE(AVG(AmountOut), 0), 
    1 as 'Recuring', 
    0 as isManual, 
    NULL as Notes,
    0 as IsDebit
FROM
    RecurringTransactions;";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private async Task CopyExperianReport(string ApplicationID, string ID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"insert into [dbo].[AffordabilityItem]
SELECT     '" + ID + @"' as id,  'ExperianAccount' AS ItemType, 'Experian' AS Source, CPA_Accounts.OPEN_DATE, CPA_Accounts.SUBSCRIBER_NAME, CPA_Accounts.INSTALMENT_AMOUNT, 1 AS isRecurring, 0 AS isManual, 
                         NULL AS Notes,0 as IsDebit
FROM            AffordabilityReport INNER JOIN
                         CreditReport INNER JOIN
                         CPA_Accounts ON CreditReport.CC_ENQUIRY_ID = CPA_Accounts.CC_ENQUIRY_ID ON AffordabilityReport.ApplicationId = CreditReport.ApplicationID
WHERE        (CreditReport.ApplicationID = " + ApplicationID + @") and (CPA_Accounts.STATUS_CODE_DESC = 'OPEN/CURRENT' OR CPA_Accounts.STATUS_CODE_DESC = 'TERMS EXTENDED') AND (Not(SUBSCRIBER_NAME like '%Challenor%')) AND (AffordabilityReport.AffordabilityReportId = " + ID + ")";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private async Task CopyExperianReportNLR(string ApplicationID, string ID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"insert into [dbo].[AffordabilityItem]
SELECT     '" + ID + @"' as id,  'ExperianAccount' AS ItemType, 'Experian' AS Source, NLR_Accounts.OPEN_DATE, NLR_Accounts.SUBSCRIBER_NAME, NLR_Accounts.INSTALMENT_AMOUNT, 1 AS isRecurring, 0 AS isManual, 
                         NULL AS Notes,0 as IsDebit
FROM            AffordabilityReport INNER JOIN
                         CreditReport INNER JOIN
                         NLR_Accounts ON CreditReport.CC_ENQUIRY_ID = NLR_Accounts.CC_ENQUIRY_ID ON AffordabilityReport.ApplicationId = CreditReport.ApplicationID
WHERE        (CreditReport.ApplicationID = " + ApplicationID + @") and (NLR_Accounts.STATUS_CODE_DESC = 'OPEN/CURRENT' OR NLR_Accounts.STATUS_CODE_DESC = 'TERMS EXTENDED') AND (Not(SUBSCRIBER_NAME like '%Challenor%')) AND (AffordabilityReport.AffordabilityReportId = " + ID + ")";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }
        private async Task CopyDebitOrdersReport(string ApplicationID, string ID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"WITH RecurringTransactions AS (
    SELECT
        Description, ApplicationID
    FROM
        ApplicationsBankTransactions
    WHERE
        
        AmountOut IS NOT NULL AND
        (ApplicationID = " + ApplicationID + @") AND (Category like '%DebitOrder%') AND (AffordabilityReportId = " + ID + @")
    GROUP BY
        Description, ApplicationID
    HAVING
        -- This is the key: filter to only include combinations that occurred at least twice
        COUNT(Id) > 1
)
 
  insert into [dbo].[AffordabilityItem]
    SELECT " + ID + @" as 'AffordabilityReportId', 'DebitOrder' AS 'ItemType', 'BankStatement' AS 'Source', T.TransactionDate, T.Description + case when T.AccountNumber is null then '' else T.AccountNumber end as Description, T.AmountOut AS AmountOut, 1 AS 'Recuring', 0 AS isManual, NULL AS Notes,0 as IsDebit
FROM            ApplicationsBankTransactions AS T INNER JOIN
                         RecurringTransactions AS R ON T.Description = R.Description AND T.ApplicationID = R.ApplicationID
WHERE T.AffordabilityReportId = " + ID + @"
GROUP BY T.Description, T.TransactionDate, T.AccountNumber, T.AmountOut
ORDER BY T.Description, T.TransactionDate";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private async Task CleanDescriptions(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Banking App Immediate Payment: ', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'PAYSHAP PAYMENT FROM', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'CREDIT TRANSFER', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'IB PAYMENT TO', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'REAL TIME TRANSFER FROM', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Digital Payments', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Banking App Transfer to', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Transfer Transfer', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Uncategorised', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Clothing & Shoes', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Banking App Transfer Received from', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Payment Received', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Other Income', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Transfer', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'—', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'-', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'_', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'0', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'1', '')  WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'2', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'3', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'4', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'5', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'6', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'7', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'8', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'9', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'(', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N')', '') WHERE        (ApplicationID = " + ApplicationID + @")
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N':', '') WHERE        (ApplicationID = " + ApplicationID + @")";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        public async Task<bool> UpdateAffordabilityReport(string ApplicationID)
        {
            decimal livingexpense = await GetLivingCost(ApplicationID);
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"WITH MonthlySums AS (
    -- 1. First, get the SUM of transactions for each item type, grouped by month
    SELECT
        AI.AffordabilityReportId,
        AI.ItemType,
        EOMONTH(AI.Date) AS TransactionMonth,
        SUM(AI.Amount) AS TotalPerMonth,
        IsDebit
    FROM
        dbo.AffordabilityItem AS AI
    INNER JOIN
        dbo.AffordabilityReport AS AR ON AI.AffordabilityReportId = AR.AffordabilityReportId
    WHERE
        AR.ApplicationId = " + ApplicationID + @"
        -- We only need to sum these types by month
        AND AI.ItemType IN ('Salary','ExperianAccount', 'MonthlyExpense', 'AdditionalIncome', 'Fees') AND (AI.IsManual = 0)
    GROUP BY
        AI.AffordabilityReportId,
        AI.ItemType,
        EOMONTH(AI.Date),
        IsDebit
),
MonthlySumsManual AS (
    -- 1. First, get the SUM of transactions for each item type, grouped by month
    SELECT
        AI.AffordabilityReportId,
        AI.ItemType,
        EOMONTH(AI.Date) AS TransactionMonth,
        SUM(AI.Amount) AS TotalPerMonth,
        IsDebit
    FROM
        dbo.AffordabilityItem AS AI
    INNER JOIN
        dbo.AffordabilityReport AS AR ON AI.AffordabilityReportId = AR.AffordabilityReportId
    WHERE
        AR.ApplicationId = " + ApplicationID + @"
        -- We only need to sum these types by month
        AND AI.ItemType IN ('Salary','ExperianAccount', 'MonthlyExpense', 'AdditionalIncome', 'Fees') AND (AI.IsManual = 1)
    GROUP BY
        AI.AffordabilityReportId,
        AI.ItemType,
        EOMONTH(AI.Date),
        IsDebit
),
AverageMonthlyAggregates AS (
    -- 2. Now, average those monthly sums
    SELECT
        AffordabilityReportId,
        AVG(CASE WHEN ItemType = 'Salary' THEN TotalPerMonth END) AS TotalSalary,
        AVG(CASE WHEN ItemType = 'ExperianAccount' THEN TotalPerMonth END) AS TotalDebitOrder,
        AVG(CASE WHEN ItemType = 'MonthlyExpense' THEN TotalPerMonth END) AS TotalMonthlyExpense,
        AVG(CASE WHEN ItemType = 'AdditionalIncome' AND IsDebit = 1 THEN TotalPerMonth END) AS TotalAdditionalIncome,
        AVG(CASE WHEN ItemType = 'Fees' THEN TotalPerMonth END) AS TotalFees
    FROM
        MonthlySums
    GROUP BY
        AffordabilityReportId
),
SumMonthlyManualAggregates AS (
    -- 2. Now, average those monthly sums
    SELECT
        AffordabilityReportId,
        SUM(CASE WHEN ItemType = 'Salary' THEN TotalPerMonth END) AS TotalSalary,
        SUM(CASE WHEN ItemType = 'ExperianAccount' THEN TotalPerMonth END) AS TotalDebitOrder,
        SUM(CASE WHEN ItemType = 'MonthlyExpense' THEN TotalPerMonth END) AS TotalMonthlyExpense,
        SUM(CASE WHEN ItemType = 'AdditionalIncome' and IsDebit = 1  THEN TotalPerMonth END) AS TotalAdditionalIncome,
        SUM(CASE WHEN ItemType = 'Fees' THEN TotalPerMonth END) AS TotalFees
    FROM
        MonthlySumsManual
    GROUP BY
        AffordabilityReportId
),
SalaryAggregate AS (
    -- 3. Handle Salary separately, as it's a simple AVG (as per your original query)
    SELECT
        AR.AffordabilityReportId,
        AVG(AI.Amount) AS TotalSalary
    FROM
        dbo.AffordabilityItem AS AI
    INNER JOIN
        dbo.AffordabilityReport AS AR ON AI.AffordabilityReportId = AR.AffordabilityReportId        
    WHERE
        AR.ApplicationId = " + ApplicationID + @"
        AND AI.ItemType = 'Salary'
    GROUP BY
        AR.AffordabilityReportId
)
-- 4. Perform the update by joining all our prepared data
UPDATE AR
SET
    -- Use ISNULL to prevent setting a column to NULL if no data exists (e.g., no salary)
    AR.SystemCalculatedSalary = ISNULL(AMA.TotalSalary, 0) + ISNULL(MSM.TotalSalary, 0),
    AR.SystemCalculatedDebitOrders = ISNULL(AMA.TotalDebitOrder, 0) + ISNULL(MSM.TotalDebitOrder, 0),
    AR.SystemCalculatedExpenses = ISNULL(AMA.TotalMonthlyExpense, 0) + ISNULL(msm.TotalMonthlyExpense, 0),
    AR.SystemCalculatedAdditionalIncome = ISNULL(AMA.TotalAdditionalIncome, 0) + ISNULL(MSM.TotalAdditionalIncome, 0),
    AR.VettedFinalSalary = ISNULL(AMA.TotalSalary, 0) + ISNULL(MSM.TotalSalary, 0),
    AR.VettedFinalDebitOrders = ISNULL(AMA.TotalDebitOrder, 0) + ISNULL(MSM.TotalDebitOrder, 0),
    AR.VettedFinalExpenses = ISNULL(AMA.TotalMonthlyExpense, 0) + ISNULL(msm.TotalMonthlyExpense, 0),
    AR.VettedFinalAdditionalIncome = ISNULL(AMA.TotalAdditionalIncome, 0) + ISNULL(MSM.TotalAdditionalIncome, 0),
    AR.LivingExpenses = " + await CalculateAffordability(livingexpense) + @"
FROM
    dbo.AffordabilityReport AS AR
-- Use LEFT JOINs in case a report is missing one type of data
LEFT JOIN
    AverageMonthlyAggregates AS AMA ON AR.AffordabilityReportId = AMA.AffordabilityReportId
LEFT JOIN
    SalaryAggregate AS SA ON AR.AffordabilityReportId = SA.AffordabilityReportId
    LEFT Join 
    SumMonthlyManualAggregates as MSM on AR.AffordabilityReportId = MSM.AffordabilityReportId
WHERE
    AR.ApplicationId = " + ApplicationID + " AND AR.Active = 1;";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    command.ExecuteNonQuery();
                    return true;
                }
            }
            return false;
        }

        public async Task<bool> FinalizeBankStatementOCRAsync(string fileId, string ApplicationID)
        {
            // Check if all pages for this file are successfully processed
            string checkSql = "SELECT COUNT(*) FROM pageRotations WHERE FileID = @FileID AND (isOCR = 0 OR isOCR IS NULL)";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                int unprocessedCount = await connection.ExecuteScalarAsync<int>(checkSql, new { FileID = fileId });
                if (unprocessedCount > 0)
                {
                    return false;
                }
            }

            // 1. Refresh the report aggregation
            await CopyDatatoReport(ApplicationID);

            // 2. Mark the file as processed and NOT processing anymore
            string finalizeSql = @"
                UPDATE ApplicationFiles 
                SET isOCR = 1, 
                    IsProcessing = 0,
                    ErrorMessage = NULL,
                    Error = 0
                WHERE ID = @FileID AND DocumentType = 'Bank Statements'";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(finalizeSql, new { FileID = fileId });
            }

            return true;
        }

        public async Task MarkPageIgnoredAsync(string fileId, int pageNo, string reason)
        {
            await UpdatePageOCRStatusAsync(fileId, pageNo, true, "Ignored: " + reason, "{\"transactions\":[]}");
        }



        private void UpdateOCRError(string ID, string Error)
        {
            if (long.TryParse(ID, out long fileId))
            {
                HandleFileFailureAsync(fileId, Error, "Bank Statements").Wait();
            }
        }

        private void UpdateOCRPaySlipsError(string ID, string Error)
        {
            if (long.TryParse(ID, out long fileId))
            {
                HandleFileFailureAsync(fileId, Error, "Pay Slips / Letter from employer").Wait();
            }
        }

        private void UpdateOCRIDError(string ID, string Error)
        {
            if (long.TryParse(ID, out long fileId))
            {
                HandleFileFailureAsync(fileId, Error, "ID Document").Wait();
            }
        }

        private async Task<bool> HandleFileFailureAsync(long fileId, string errorMessage, string documentType)
        {
            if (IsJsonError(errorMessage))
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    // 1. Increment ResetCounter and get new value
                    string incrementSql = @"
                        UPDATE ApplicationFiles 
                        SET ResetCounter = ISNULL(ResetCounter, 0) + 1 
                        OUTPUT INSERTED.ResetCounter 
                        WHERE ID = @ID";
                    
                    int newResetCounter = await connection.ExecuteScalarAsync<int>(incrementSql, new { ID = fileId });

                    // 2. Threshold Check
                    if (newResetCounter > 3)
                    {
                        // Stop automated retries, mark as errored and require manual intervention
                        string stopSql = @"
                            UPDATE ApplicationFiles 
                            SET isOCR = 1, 
                                IsProcessing = 0, 
                                Error = 1, 
                                ErrorMessage = 'JSON Error - Manual Intervention Required' 
                            WHERE ID = @ID";
                        await connection.ExecuteAsync(stopSql, new { ID = fileId });
                        return false; // Circuit breaker tripped
                    }
                    else
                    {
                        // Auto-reset: clear isOCR and IsProcessing to allow retry
                        string resetSql = @"
                            UPDATE ApplicationFiles 
                            SET isOCR = 0, 
                                IsProcessing = 0, 
                                Error = 0, 
                                ErrorMessage = @ErrorMessage 
                            WHERE ID = @ID";
                        string retryMessage = $"Auto-reset {newResetCounter}/3 due to JSON Error: {errorMessage}";
                        await connection.ExecuteAsync(resetSql, new { ID = fileId, ErrorMessage = retryMessage });
                        return true; // Auto-reset successful
                    }
                }
            }
            else
            {
                // Standard non-JSON error handling
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    if (documentType == "Bank Statements")
                    {
                        string updateSql = @"UPDATE       ApplicationFiles
SET                ErrorMessage = @Error,  isOCR = 1, Error = 1, IsProcessing = 0
WHERE        (ID = @ID)";
                        await connection.ExecuteAsync(updateSql, new { ID = fileId, Error = errorMessage });
                    }
                    else
                    {
                        string updateSql = @"UPDATE       ApplicationFiles
SET                AIMessage = @Error,  isOCR = 1, Error = 0, IsProcessing = 0
WHERE        (ID = @ID)";
                        await connection.ExecuteAsync(updateSql, new { ID = fileId, Error = errorMessage });
                    }
                }
                return false;
            }
        }

        private bool IsJsonError(string errorMessage)
        {
            if (string.IsNullOrEmpty(errorMessage)) return false;
            return errorMessage.Contains("JSON Error", StringComparison.OrdinalIgnoreCase) ||
                   errorMessage.Contains("invalid JSON", StringComparison.OrdinalIgnoreCase) ||
                   errorMessage.Contains("JsonException", StringComparison.OrdinalIgnoreCase) ||
                   errorMessage.Contains("JsonReaderException", StringComparison.OrdinalIgnoreCase) ||
                   errorMessage.Contains("deserialization", StringComparison.OrdinalIgnoreCase);
        }

        private void UpdateOCRStatus(string ID, string Message)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                string updateSql = @"UPDATE       ApplicationFiles
SET                AiMessage = @Message, ErrorMessage = NULL,  isOCR = 1, Error = 0
WHERE        (ID = @ID) AND (DocumentType = 'Bank Statements')";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ID", ID);
                    command.Parameters.AddWithValue("@Message", Message);
                    command.ExecuteNonQuery();
                }
            }
        }
        private void UpdateOCRStatusPayslip(string ID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                string updateSql = @"UPDATE       ApplicationFiles
SET                ErrorMessage = NULL,  isOCR = 1, Error = 0
WHERE        (ID = @ID) AND (DocumentType = 'Pay Slips / Letter from employer')";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ID", ID);
                    command.ExecuteNonQuery();
                }
            }
        }

        private void UpdateOCRStatusID(string ID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                string updateSql = @"UPDATE       ApplicationFiles
SET                ErrorMessage = NULL,  isOCR = 1, Error = 0
WHERE        (ID = @ID) AND (DocumentType = 'ID Document')";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ID", ID);
                    command.ExecuteNonQuery();
                }
            }
        }
        public async Task<decimal> GetLivingCost(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();

            string ssql = @"WITH MonthlySums AS (
    -- 1. First, get the SUM of transactions for each item type, grouped by month
    SELECT
        AI.AffordabilityReportId,
        AI.ItemType,
        EOMONTH(AI.Date) AS TransactionMonth,
        SUM(AI.Amount) AS TotalPerMonth
    FROM
        dbo.AffordabilityItem AS AI
    INNER JOIN
        dbo.AffordabilityReport AS AR ON AI.AffordabilityReportId = AR.AffordabilityReportId
    WHERE
        AR.ApplicationId = " + ApplicationID + @"
        AND AI.ItemType IN ('DebitOrder', 'MonthlyExpense', 'AdditionalIncome')
    GROUP BY
        AI.AffordabilityReportId,
        AI.ItemType,
        EOMONTH(AI.Date)
),
MonthlyTotals AS (
    SELECT
        AR.AffordabilityReportId,
        -- Group by Year and Month to get a single total for each month
        FORMAT(AI.Date, 'yyyy-MM') AS MonthPeriod, 
        SUM(AI.Amount) AS MonthlySum,
        AR.ApplicationId
    FROM
        dbo.AffordabilityItem AS AI
    INNER JOIN
        dbo.AffordabilityReport AS AR ON AI.AffordabilityReportId = AR.AffordabilityReportId
    WHERE
        AR.ApplicationId = " + ApplicationID + @"
        AND AI.ItemType = 'Salary'
    GROUP BY
        AR.AffordabilityReportId,
        FORMAT(AI.Date, 'yyyy-MM'), ApplicationId
),
AverageMonthlyAggregates AS (
    -- 2. Now, average those monthly sums
    SELECT
        AffordabilityReportId,
        AVG(CASE WHEN ItemType = 'DebitOrder' THEN TotalPerMonth END) AS TotalDebitOrder,
        AVG(CASE WHEN ItemType = 'MonthlyExpense' THEN TotalPerMonth END) AS TotalMonthlyExpense,
        AVG(CASE WHEN ItemType = 'AdditionalIncome' THEN TotalPerMonth END) AS TotalAdditionalIncome
    FROM
        MonthlySums
    GROUP BY
        AffordabilityReportId
),
SalaryAggregate AS (
    -- 3. Handle Salary separately (simple AVG of all salary transactions)
    SELECT
        AffordabilityReportId,
        AVG(MonthlySum) AS TotalSalary
        FROM 
         MonthlyTotals
    GROUP BY
        AffordabilityReportId, ApplicationId
),
AdditionalIncome as (
Select ApplicationID, AdditionalIncome From ApplicationData Where ApplicationID = " + ApplicationID + @"
)
-- 4. Select the results instead of updating
SELECT
    AR.AffordabilityReportId,
    
    -- These are the new calculated values
    ISNULL(SA.TotalSalary, 0) AS CalculatedSalary,
    ISNULL(AMA.TotalDebitOrder, 0) AS CalculatedDebitOrder,
    ISNULL(AMA.TotalMonthlyExpense, 0) AS CalculatedExpense,
    ISNULL(AI.AdditionalIncome, 0) AS CalculatedAdditionalIncome
    
FROM
    dbo.AffordabilityReport AS AR
-- Use LEFT JOINs in case a report is missing one type of data
LEFT JOIN
    AverageMonthlyAggregates AS AMA ON AR.AffordabilityReportId = AMA.AffordabilityReportId
LEFT JOIN
    SalaryAggregate AS SA ON AR.AffordabilityReportId = SA.AffordabilityReportId
    Left Join
    AdditionalIncome as AI On AR.ApplicationId = AI.ApplicationID
WHERE
    AR.ApplicationId = " + ApplicationID + @";
            ";
            decimal livingCost = 0;
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlCommand cmd = new SqlCommand(ssql, connection);
                await connection.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        try
                        {
                            livingCost = reader.GetDecimal(reader.GetOrdinal("CalculatedSalary")) + reader.GetDecimal(reader.GetOrdinal("CalculatedAdditionalIncome"));
                        }
                        catch
                        {
                            livingCost = reader.GetDecimal(reader.GetOrdinal("CalculatedSalary"));
                        }

                    }
                }
            }
            return livingCost;
        }

        public async Task<decimal?> CalculateAffordability(decimal income)
        {
            // Rule 1: Decline
            // If income < R 1 500.00 then decline
            if (income < 1500.00m)
            {
                return 0; // Represents the "decline" status
            }

            // Rule 2: >= R 1 500.00 and < R 6 250.00
            // We already know income is >= 1500, so we only check the upper bound.
            if (income < 6250.00m)
            {
                // Formula: (( Income – 800.00 ) x 0.0675 ) + 800.00
                return ((income - 800.00m) * 0.0675m) + 800.00m;
            }

            // Rule 3: >= R 6 250.00 and < R 25 000.00
            if (income < 25000.00m)
            {
                // Formula: (( Income – 1168.00 ) x 0.0900 ) + 1 168.00
                // Note: Corrected 0.0900.00 to 0.09m
                return ((income - 1168.00m) * 0.09m) + 1168.00m;
            }

            // Rule 4: >= R 25 000.00 and < R 50 000.00
            if (income < 50000.00m)
            {
                // Formula: (( Income – 2855.00 ) x 0.0820 ) + 2855.00
                // Note: Corrected 0.0820.00 to 0.082m
                return ((income - 2855.00m) * 0.082m) + 2855.00m;
            }

            // Rule 5: >= R 50 000.00
            // If the code reaches this point, the income is >= 50,000.00
            else
            {
                // Formula: (( Income – 4905.00 ) x 0.0675 ) + 4905.00
                // Note: Corrected 0.0675.00 to 0.0675m
                return ((income - 4905.00m) * 0.0675m) + 4905.00m;
            }
        }

        public async Task<ServiceResponse<bool>> CreateLog(ApplicationProgressLogDto logEntry)
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<bool>();

            // SQL to insert a new log entry. LogID is auto-generated.
            const string sql = @"
                INSERT INTO dbo.ApplicationProgressLog 
                    (ApplicationID, StepName, StartDate, EndDate, Status, UserID, Notes, isWizard)
                VALUES 
                    (@ApplicationID, @StepName, GETDATE(), GETDATE(), @Status, @UserID, @Notes, @isWizard)";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@ApplicationID", logEntry.ApplicationID);
                        command.Parameters.AddWithValue("@StepName", logEntry.StepName);
                        command.Parameters.AddWithValue("@Status", logEntry.Status);
                        command.Parameters.AddWithValue("@UserID", (object)logEntry.UserID ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Notes", (object)logEntry.Notes ?? DBNull.Value);
                        command.Parameters.AddWithValue("@isWizard", logEntry.isWizard);

                        await connection.OpenAsync();
                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        response.Success = rowsAffected > 0;
                        response.Data = rowsAffected > 0;
                        response.Message = rowsAffected > 0 ? $"Log entry '{logEntry.StepName}' created successfully." : "Failed to create log entry.";
                    }
                }
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Data = false;
                response.Message = $"An error occurred while creating the log entry: {ex.Message}";
                return response;
            }
        }

        private async Task HandleDocumentFailureAsync(string fileId, string ApplicationID, string expectedType, string failureReason, string detailMessage)
        {
            string message = detailMessage ?? $"The uploaded file for {expectedType} is incorrect or failed audit. Please reload a valid document.";

            // 1. Mark file as error/processed (Wait: don't delete if it's just audit failure? User said "mark as deleted" earlier)
            // If it's the wrong doc, mark as deleted. If it's just audit failure, maybe just Error = 1.
            // But the user's previous request said "mark it as deleted" when incorrect. 
            // The recent request says "Consultant or Dealer will need to load a new file".
            // So marking as deleted is appropriate.
            string deleteSql = "UPDATE ApplicationFiles SET isDeleted = 0, isOCR = 1, Error = 1, ErrorMessage = @Error , IsProcessing = 0 WHERE ID = @ID";
            
            // 2. Insert Log
            string logSql = @"
                INSERT INTO dbo.ApplicationProgressLog 
                    (ApplicationID, StepName, StartDate, EndDate, Status, Notes, isWizard)
                VALUES 
                    (@ApplicationID, @StepName, GETDATE(), GETDATE(), 'Error', @Notes, 1)";

            // 3. Insert Application Note
            //string noteSql = @"
            //    INSERT INTO ApplicationNotes (ApplicationID, Message, Timestamp, Sender, UserID)
            //    VALUES (@ApplicationID, @Note, GETDATE(), 'System', NULL)";

            string resetSql = "UPDATE ApplicationData SET DataCapturedDate = NULL WHERE ApplicationID = @ApplicationID";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Delete/Error flag
                        await connection.ExecuteAsync(deleteSql, new { ID = fileId, Error = failureReason }, transaction);

                        // Add Log
                        await connection.ExecuteAsync(logSql, new 
                        { 
                            ApplicationID = ApplicationID, 
                            StepName = expectedType + " OCR", 
                            Notes = $"File stopped: {failureReason}. {detailMessage}" 
                        }, transaction);

                        //// Add Application Note
                        //await connection.ExecuteAsync(noteSql, new 
                        //{ 
                        //    ApplicationID = ApplicationID, 
                        //    Note = message 
                        //}, transaction);

                        // 4. Reset DataCapturedDate
                        await connection.ExecuteAsync(resetSql, new { ApplicationID = ApplicationID }, transaction);

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<bool> ReplaceImageWithPdfAsync(int fileId, int applicationId, IFormFile newFile)
        {
            // 1. Get original file details
            string getSql = @"SELECT URL, DocumentType FROM ApplicationFiles WHERE ID = @ID";
            string oldUrl = "";
            string docType = "";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                var original = await connection.QueryFirstOrDefaultAsync<dynamic>(getSql, new { ID = fileId });
                if (original == null) return false;
                oldUrl = original.URL;
                docType = original.DocumentType;
            }

            // 2. Determine physical paths
            // Logic from DocumentController: https://smswizard.challenorfinance.co.za -> C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot
            string oldPath = oldUrl.Replace("https://smswizard.challenorfinance.co.za", @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot").Replace("/", "\\");
            string directory = Path.GetDirectoryName(oldPath);
            string newFileName = Path.GetFileNameWithoutExtension(oldPath) + ".pdf";
            string newPath = Path.Combine(directory, newFileName);
            string newUrl = oldUrl.Substring(0, oldUrl.LastIndexOf('/') + 1) + newFileName;

            // 3. Save new file
            using (var stream = new FileStream(newPath, FileMode.Create))
            {
                await newFile.CopyToAsync(stream);
            }

            // 4. Update Database
            string deleteSql = "UPDATE ApplicationFiles SET isDeleted = 1 WHERE ID = @ID";
            string insertSql = @"INSERT INTO ApplicationFiles 
                                (ApplicationID, DocumentType, URL, FileName, DateUploaded, isDeleted, Error)
                                VALUES 
                                (@ApplicationID, @DocType, @URL, @FileName, GETDATE(), 0, 0)";

            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await connection.ExecuteAsync(deleteSql, new { ID = fileId }, transaction);
                        await connection.ExecuteAsync(insertSql, new 
                        { 
                            ApplicationID = applicationId, 
                            DocType = docType, 
                            URL = newUrl, 
                            FileName = newFileName 
                        }, transaction);
                        
                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
        private async Task ApplyRotationsToFileAsync(string fileId, List<PageRotation> rotations)
        {
            if (rotations == null || !rotations.Any(r => r.rotationNeeded != 0)) return;

            try
            {
                // 1. Get File Path from DB
                string sql = "SELECT URL FROM ApplicationFiles WHERE ID = @ID";
                string url = "";
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    url = await connection.QueryFirstOrDefaultAsync<string>(sql, new { ID = fileId });
                }

                if (string.IsNullOrEmpty(url)) return;

                // 2. Resolve Local Path
                string localPath = url.Replace("https://smswizard.challenorfinance.co.za", @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot").Replace("/", "\\");
                if (!File.Exists(localPath)) return;

                string extension = Path.GetExtension(localPath).ToLower();

                if (extension == ".pdf")
                {
                    await RotatePdfAsync(localPath, rotations);
                }
                else if (extension == ".jpg" || extension == ".jpeg" || extension == ".png")
                {
                    await StandardizeImageToPdfAsync(fileId, localPath, rotations);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error applied server-side rotation: {ex.Message}");
            }
        }

        private async Task RotatePdfAsync(string localPath, List<PageRotation> rotations)
        {
            byte[] fileBytes = await File.ReadAllBytesAsync(localPath);
            using (PdfLoadedDocument loadedDocument = new PdfLoadedDocument(fileBytes))
            {
                bool wasModified = false;
                foreach (var rot in rotations)
                {
                    if (rot.rotationNeeded == 0) continue;
                    if (rot.pageNo > loadedDocument.Pages.Count) continue;

                    PdfLoadedPage page = loadedDocument.Pages[rot.pageNo - 1] as PdfLoadedPage;
                    if (page != null)
                    {
                        int currentRotation = (int)page.Rotation * 90;
                        int targetRotation = (currentRotation + rot.rotationNeeded) % 360;
                        page.Rotation = GetRotationAngle(targetRotation);
                        wasModified = true;
                    }
                }

                if (wasModified)
                {
                    loadedDocument.Save(localPath);
                }
            }
        }

        private async Task StandardizeImageToPdfAsync(string fileId, string imagePath, List<PageRotation> rotations)
        {
            int rotationNeeded = (rotations != null && rotations.Count > 0) ? rotations[0].rotationNeeded : 0;
            string pdfPath = Path.ChangeExtension(imagePath, ".pdf");

            using (PdfDocument document = new PdfDocument())
            {
                document.PageSettings.Size = PdfPageSize.A4;
                document.PageSettings.Orientation = PdfPageOrientation.Portrait;
                PdfPage page = document.Pages.Add();

                byte[] imageBytes = await File.ReadAllBytesAsync(imagePath);
                using (MemoryStream ms = new MemoryStream(imageBytes))
                {
                    PdfImage image = PdfImage.FromStream(ms);
                    float margin = 20;
                    float availableWidth = page.GetClientSize().Width - (margin * 2);
                    float availableHeight = page.GetClientSize().Height - (margin * 2);
                    float scale = Math.Min(availableWidth / image.Width, availableHeight / image.Height);
                    if (scale > 1.0f) scale = 1.0f;

                    float finalWidth = image.Width * scale;
                    float finalHeight = image.Height * scale;
                    float x = (page.GetClientSize().Width - finalWidth) / 2;
                    float y = (page.GetClientSize().Height - finalHeight) / 2;

                    if (rotationNeeded != 0)
                    {
                        page.Rotation = GetRotationAngle(rotationNeeded);
                    }

                    page.Graphics.DrawImage(image, x, y, finalWidth, finalHeight);
                }
                document.Save(pdfPath);
            }

            // Update DB to point to the new PDF
            string newUrl = imagePath.Replace(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot", "https://smswizard.challenorfinance.co.za").Replace("\\", "/");
            newUrl = Path.ChangeExtension(newUrl, ".pdf");
            string updateSql = "UPDATE ApplicationFiles SET URL = @URL, FileName = @FileName WHERE ID = @ID";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(updateSql, new { URL = newUrl, FileName = Path.GetFileName(pdfPath), ID = fileId });
            }
        }

        private PdfPageRotateAngle GetRotationAngle(int angle)
        {
            angle = (angle % 360 + 360) % 360;
            if (angle == 90) return PdfPageRotateAngle.RotateAngle90;
            if (angle == 180) return PdfPageRotateAngle.RotateAngle180;
            if (angle == 270) return PdfPageRotateAngle.RotateAngle270;
            return PdfPageRotateAngle.RotateAngle0;
        }

        private int GetQualityScore(string quality)
        {
            if (string.IsNullOrEmpty(quality)) return 0;
            return quality.Trim().ToLower() switch
            {
                "high" => 3,
                "medium" => 2,
                "low" => 1,
                "unreadable" => 0,
                _ => 0
            };
        }

        private async Task<GeminiPrompt> GetGeminiPrompt(string PromptKey, string ApplicationID = null)
        {
            GeminiPrompt geminiPrompt = new GeminiPrompt();
            string ssql = @"SELECT TOP 1 *
                            FROM GeminiPrompts
                            WHERE PromptKey = @PromptName";
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlCommand cmd = new SqlCommand(ssql, connection);
                cmd.Parameters.AddWithValue("@PromptName", PromptKey);
                await connection.OpenAsync();
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        geminiPrompt.PromptInstruction = reader["PromptInstruction"].ToString();
                        geminiPrompt.PromptInstruction = geminiPrompt.PromptInstruction.Replace("{{Today}}", DateTime.Now.ToString("yyyy/MM/dd"));

                        if (!string.IsNullOrEmpty(ApplicationID) && (PromptKey == "BankStatementStats" || PromptKey == "Payslips" || PromptKey == "IDDocument"))
                        {
                            string surname = await GetApplicationSurname(ApplicationID);
                            geminiPrompt.PromptInstruction = geminiPrompt.PromptInstruction.Replace("{{Surname}}", surname);
                        }

                        geminiPrompt.JsonSchemaDefinition = reader["JsonSchemaDefinition"].ToString();
                    }
                }
            }
            return geminiPrompt;
        }

        private async Task<string> GetApplicationSurname(string ApplicationID)
        {
            string sql = "SELECT Surname FROM ApplicationData WHERE ApplicationID = @ApplicationID";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                return await connection.QueryFirstOrDefaultAsync<string>(sql, new { ApplicationID = ApplicationID }) ?? "";
            }
        }

        private BandStatementTransactionsExtract ParseFlatTransactions(string flatContent)
        {
            var extract = new BandStatementTransactionsExtract
            {
                transactions = new List<Transaction>()
            };

            if (string.IsNullOrEmpty(flatContent))
                return extract;

            var lines = flatContent.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (line.StartsWith("```")) continue; // Skip markdown headers if present

                // Skip header if it is present
                if (line.StartsWith("date|", StringComparison.OrdinalIgnoreCase) || 
                    line.StartsWith("transaction|", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var parts = line.Split('|');
                if (parts.Length < 7)
                {
                    continue;
                }

                var transaction = new Transaction
                {
                    date = parts[0].Trim(),
                    description = parts[1].Trim(),
                    accountNumber = string.IsNullOrWhiteSpace(parts[2]) ? null : parts[2].Trim(),
                    category = string.IsNullOrWhiteSpace(parts[3]) ? null : parts[3].Trim()
                };

                if (decimal.TryParse(parts[4].Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal debitVal))
                {
                    transaction.debit = debitVal;
                }
                else
                {
                    transaction.debit = null;
                }

                if (decimal.TryParse(parts[5].Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal creditVal))
                {
                    transaction.credit = creditVal;
                }
                else
                {
                    transaction.credit = null;
                }

                if (decimal.TryParse(parts[6].Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal balanceVal))
                {
                    transaction.Balance = balanceVal;
                }
                else
                {
                    transaction.Balance = null;
                }

                extract.transactions.Add(transaction);
            }

            return extract;
        }

        private async Task ResetApplicationDataCapturedDate(string ApplicationID)
        {
            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    string sql = "UPDATE ApplicationData SET DataCapturedDate = NULL WHERE ApplicationID = @ApplicationID";
                    await connection.OpenAsync();
                    await connection.ExecuteAsync(sql, new { ApplicationID = ApplicationID });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error resetting DataCapturedDate for application {ApplicationID}: {ex.Message}");
            }
        }

        public async Task<string> ExtractDateFromUrlAsync(string url)
        {
            string htmlContent = "";
            try
            {
                using (var httpClient = new System.Net.Http.HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
                    htmlContent = await httpClient.GetStringAsync(url);

                    if (url.Contains("tfs.fic.gov.za"))
                    {
                        try
                        {
                            string apiResponse = await httpClient.GetStringAsync("https://tfs.fic.gov.za/web/api/search/lastupdatedate");
                            htmlContent += $"\n\n--- DYNAMIC API DATA ---\n{apiResponse}";
                        }
                        catch (Exception apiEx)
                        {
                            Console.WriteLine($"Error fetching dynamic api data: {apiEx.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching URL content: {ex.Message}");
                return "{\"error\": \"Failed to fetch URL: " + ex.Message + "\"}";
            }

            var modelEndpoint = $"projects/{_projectId}/locations/{_location}/publishers/google/models/{_modelName}";
            var systemPrompt = @"You are an expert data scraper and analyzer.
Your task is to identify and extract the 'Last Update Date and Time' from the provided webpage content. The user mentioned this is located in the bottom right corner of the page.
Look carefully at the HTML layout, footer, span elements (such as PersonLastUpdatedspan or EntityLastUpdatedspan), text, or the attached DYNAMIC API DATA if present.

Respond ONLY with a single minified JSON object containing:
{
  ""lastUpdateDate"": ""YYYY-MM-DD HH:mm:ss"",
  ""explanation"": ""Brief explanation of where the date and time was found""
}";

            var request = new GenerateContentRequest
            {
                Model = modelEndpoint,
                GenerationConfig = new GenerationConfig
                {
                    MaxOutputTokens = 1000,
                    ResponseMimeType = "application/json",
                    Temperature = 0.0f
                },
                Contents =
                {
                    new Content
                    {
                        Role = "USER",
                        Parts =
                        {
                            new Part { Text = systemPrompt },
                            new Part { Text = $"Target URL: {url}\n\nWebpage content:\n{htmlContent}" }
                        }
                    }
                }
            };

            try
            {
                GenerateContentResponse response = await _predictionServiceClient.GenerateContentAsync(request);
                string jsonOutput = response.Candidates[0].Content.Parts[0].Text;
                jsonOutput = CleanGeminiJson(jsonOutput);

                using (var jsonDoc = JsonDocument.Parse(jsonOutput))
                {
                    if (jsonDoc.RootElement.TryGetProperty("lastUpdateDate", out var dateProp))
                    {
                        string extractedDateStr = dateProp.GetString();
                        if (!string.IsNullOrEmpty(extractedDateStr) && DateTime.TryParse(extractedDateStr, out DateTime parsedDate))
                        {
                            string insertSql = @"
                                INSERT INTO WebsiteLastUpdates (Url, LastUpdateDate, CheckedDate, RawResponse)
                                VALUES (@Url, @LastUpdateDate, GETDATE(), @RawResponse)";
                            
                            using (var connection = new SqlConnection(_db.ConnectionString()))
                            {
                                await connection.OpenAsync();
                                await connection.ExecuteAsync(insertSql, new
                                {
                                    Url = url,
                                    LastUpdateDate = parsedDate,
                                    RawResponse = jsonOutput
                                });
                            }
                        }
                    }
                }

                return jsonOutput;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calling Gemini or saving to DB: {ex.Message}");
                return "{\"error\": \"Gemini or DB error: " + ex.Message + "\"}";
            }
        }
    }
}
