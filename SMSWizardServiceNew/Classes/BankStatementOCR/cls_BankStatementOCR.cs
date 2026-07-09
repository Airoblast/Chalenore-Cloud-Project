using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceCloud.dto;
using SMSWizardServiceCloud.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;

namespace SMSWizardServiceCloud.Classes.BankStatementOCR
{
    public class cls_BankStatementOCR 
    {

     
        private static readonly SemaphoreSlim _proSemaphore = new SemaphoreSlim(3); // Max 3 concurrent Pro bank statements
        private static readonly SemaphoreSlim _flashSemaphore = new SemaphoreSlim(3); // Max 3 concurrent Flash bank statements

        public async Task ProcessBankStatementsAsync()
        {
            List<BankStatementFiles> ToProcess = await GetStatements();
            var tasks = ToProcess.Select(async item =>
            {
                var semaphore = string.Equals(item.Pro_Flash, "Flash", StringComparison.OrdinalIgnoreCase) ? _flashSemaphore : _proSemaphore;
                await semaphore.WaitAsync();
                try
                {
                    await ProcessSingleFileAsync(item);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing file {item.FilePath}: {ex.Message}");
                }
                finally
                {
                    semaphore.Release();
                }
            });
            await Task.WhenAll(tasks);
        }

        private string GetHeroHubConnectionString()
        {
            try
            {
                string exeDirectory = AppContext.BaseDirectory;
                string fileName = "Connection.dll";
                string fullPath = Path.Combine(exeDirectory, fileName);
                string[] allLines = File.ReadAllLines(fullPath);
                if (allLines.Length >= 2)
                {
                    return allLines[1];
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading Connection.dll: {ex.Message}");
            }
            return "";
        }

        private async Task<List<BankStatementFiles>> GetStatements()
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();
            if (string.IsNullOrEmpty(HeroHubConnectionString)) return new List<BankStatementFiles>();

            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);
            var request = new RestRequest("GetBankStatements", Method.Get);
            request.AddHeader("accept", "application/json");
            var response = await client.ExecuteAsync(request);

           if(response.IsSuccessful)
           {
                var statements = JsonConvert.DeserializeObject<ServiceResponse<List<BankStatementFiles>>>(response.Content);
                return statements.Data;
            }
           return new List<BankStatementFiles>();
        }

        private async Task ProcessStatement(BankStatementFiles statementdetails)
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();
            if (string.IsNullOrEmpty(HeroHubConnectionString)) return;

            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);
            var request = new RestRequest($"ProcessBankStatementOCR?PDFFilePath={statementdetails.FilePath}&ApplicationID={statementdetails.ApplicationID}&Id={statementdetails.id}", Method.Post);
            request.AddHeader("accept", "application/json");
            var response = await client.ExecuteAsync(request);
        }

        private async Task ProcessSingleFileAsync(BankStatementFiles file)
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();
            if (string.IsNullOrEmpty(HeroHubConnectionString)) return;

            if (!File.Exists(file.FilePath))
            {
                throw new FileNotFoundException("File not found at specified path.", file.FilePath);
            }

            try
            {
                byte[] fileBytes = File.ReadAllBytes(file.FilePath);
                string fileName = Path.GetFileName(file.FilePath);
                var options = new RestClientOptions(HeroHubConnectionString);
                options.Timeout = TimeSpan.FromMinutes(10);
                var client = new RestClient(options);

                // --- STEP 1: Get Stats ---
                var statsRequest = new RestRequest($"/Gemini/extract-bank-statement-stats?ApplicationID={file.ApplicationID}&FileId={file.id}", Method.Post);
                statsRequest.AddFile("file", fileBytes, fileName, "application/pdf");
                var statsResponse = await client.ExecuteAsync(statsRequest);

                if (!statsResponse.IsSuccessful)
                {
                    throw new Exception($"Stats extraction failed: {statsResponse.StatusCode}. {statsResponse.Content}");
                }

                // Parse stats to get page count and rotations
                var statsJson = statsResponse.Content;
                var extractStats = JsonConvert.DeserializeObject<BandStatementExtract>(statsJson);
                
                // --- STOP IF FAILED VALIDATION OR AUDIT ---
                bool isMathError = extractStats?.audit?.message?.Contains("MATHEMATICAL_BALANCING_ERROR") == true;
                if (extractStats?.audit != null && 
                    (extractStats.audit.is_correct_document_type == false || 
                     (extractStats.audit.auditStatus == "Failed" && !isMathError)))
                {
                    Console.WriteLine($"Stopping extraction for file {file.id} because it failed validation/audit. Reason: {extractStats.audit.message}");
                    return; // EXIT - Do not continue to page extraction
                }

                // --- STEP 2: Process Per Page ---
                bool allPagesSuccessful = true;
                using (MemoryStream outerStream = new MemoryStream(fileBytes))
                using (PdfSharp.Pdf.PdfDocument outerDocument = PdfSharp.Pdf.IO.PdfReader.Open(outerStream, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
                {
                    int totalPages = outerDocument.PageCount;
                    int ignoredPagesCount = 0;
                    for (int i = 0; i < totalPages; i++)
                    {
                        int pageIndex = i;
                        try
                        {
                            byte[] pagePdfBytes;
                            using (PdfSharp.Pdf.PdfDocument newDocument = new PdfSharp.Pdf.PdfDocument())
                            {
                                PdfSharp.Pdf.PdfPage page = newDocument.AddPage(outerDocument.Pages[pageIndex]);

                                // Apply rotation if needed (based on extractStats)
                                var rotation = extractStats.pageRotations?.FirstOrDefault(r => r.pageNo == (pageIndex + 1))?.rotationNeeded ?? 0;
                                if (rotation != 0)
                                {
                                    int currentRotation = page.Rotate;
                                    int targetRotation = (currentRotation + rotation) % 360;
                                    page.Rotate = targetRotation;
                                }

                                using (MemoryStream pageMs = new MemoryStream())
                                {
                                    newDocument.Save(pageMs, false);
                                    pagePdfBytes = pageMs.ToArray();
                                }
                            }

                            // Try to send sliced PDF page to HeroHub using the flat endpoint first
                            var pageRequest = new RestRequest($"/Gemini/extract-bank-statement-transactions-flat?ApplicationID={file.ApplicationID}&FileId={file.id}&PageNo={pageIndex + 1}", Method.Post);
                            pageRequest.AddFile("file", pagePdfBytes, $"page_{pageIndex + 1}.pdf", "application/pdf");
                            var pageResponse = await client.ExecuteAsync(pageRequest);

                            if (!pageResponse.IsSuccessful)
                            {
                                Console.WriteLine($"Flat endpoint failed for page {pageIndex + 1} for file {file.id}, trying fallback: {pageResponse.Content}");
                                // Fallback to the original JSON endpoint
                                var fallbackRequest = new RestRequest($"/Gemini/extract-bank-statement-transactions?ApplicationID={file.ApplicationID}&FileId={file.id}&PageNo={pageIndex + 1}", Method.Post);
                                fallbackRequest.AddFile("file", pagePdfBytes, $"page_{pageIndex + 1}.pdf", "application/pdf");
                                pageResponse = await client.ExecuteAsync(fallbackRequest);
                            }

                            if (!pageResponse.IsSuccessful)
                            {
                                string pageError = $"Failed to process page {pageIndex + 1} for file {file.id}: {pageResponse.Content}";
                                Console.WriteLine(pageError);
                                allPagesSuccessful = false;

                                // Call server to mark file as error
                                var errorRequest = new RestRequest("/Gemini/mark-as-errored", Method.Post);
                                errorRequest.AddQueryParameter("FileId", file.id.ToString());
                                errorRequest.AddQueryParameter("Message", pageError);
                                await client.ExecuteAsync(errorRequest);
                                break;
                            }
                        }
                        catch (Exception ex)
                        {
                            string catchError = $"Error processing page {pageIndex + 1} for file {file.id}: {ex.ToString()}";
                            Console.WriteLine(catchError);

                            // Check if this error is the known Syncfusion key/value null exception that can be ignored
                            if (ex.Message.IndexOf("Value cannot be null", StringComparison.OrdinalIgnoreCase) >= 0 && 
                                (ex.Message.IndexOf("key", StringComparison.OrdinalIgnoreCase) >= 0 || ex.Message.IndexOf("Parameter name: key", StringComparison.OrdinalIgnoreCase) >= 0))
                            {
                                Console.WriteLine($"Ignoring known Syncfusion/PDF exception for page {pageIndex + 1} of file {file.id}.");
                                ignoredPagesCount++;
                                // Call server to mark page as ignored so finalization is not blocked
                                var ignoreRequest = new RestRequest("/Gemini/mark-page-ignored", Method.Post);
                                ignoreRequest.AddQueryParameter("FileId", file.id.ToString());
                                ignoreRequest.AddQueryParameter("PageNo", (pageIndex + 1).ToString());
                                ignoreRequest.AddQueryParameter("Reason", ex.ToString());
                                await client.ExecuteAsync(ignoreRequest);
                                continue; // Proceed to next page
                            }

                            allPagesSuccessful = false;

                            // Call server to mark file as error
                            var errorRequest = new RestRequest("/Gemini/mark-as-errored", Method.Post);
                            errorRequest.AddQueryParameter("FileId", file.id.ToString());
                            errorRequest.AddQueryParameter("Message", catchError);
                            await client.ExecuteAsync(errorRequest);
                            break;
                        }
                    }

                    if (allPagesSuccessful && ignoredPagesCount == totalPages)
                    {
                        string allIgnoredError = $"All {totalPages} pages of file {file.id} were ignored due to processing errors.";
                        Console.WriteLine(allIgnoredError);
                        allPagesSuccessful = false;

                        // Call server to mark file as error
                        var errorRequest = new RestRequest("/Gemini/mark-as-errored", Method.Post);
                        errorRequest.AddQueryParameter("FileId", file.id.ToString());
                        errorRequest.AddQueryParameter("Message", allIgnoredError);
                        await client.ExecuteAsync(errorRequest);
                    }
                }

                if (allPagesSuccessful)
                {
                    // Call the rotation and order endpoint FIRST
                    var rotateRequest = new RestRequest($"/Gemini/rotate-and-order?FileId={file.id}", Method.Post);
                    var rotateResponse = await client.ExecuteAsync(rotateRequest);

                    if (rotateResponse.IsSuccessful)
                    {
                        // Finalize OCR status on server only after rotation is complete
                        var finalizeRequest = new RestRequest($"/Gemini/finalize-bank-statement?ApplicationID={file.ApplicationID}&FileId={file.id}", Method.Post);
                        var finalizeResponse = await client.ExecuteAsync(finalizeRequest);
                        if (!finalizeResponse.IsSuccessful)
                        {
                            Console.WriteLine($"Finalize failed for file {file.id}: {finalizeResponse.Content}");
                        }
                    }
                    else
                    {
                        string rotateError = $"Failed to rotate and order file {file.id}: {rotateResponse.Content}";
                        Console.WriteLine(rotateError);
                        
                        // Call server to mark file as error
                        var errorRequest = new RestRequest("/Gemini/mark-as-errored", Method.Post);
                        errorRequest.AddQueryParameter("FileId", file.id.ToString());
                        errorRequest.AddQueryParameter("Message", rotateError);
                        await client.ExecuteAsync(errorRequest);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ProcessSingleFileAsync for FileId {file.id}: {ex.Message}");
            }
        }
    }
}
