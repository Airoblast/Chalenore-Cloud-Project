using HeroHubRest.Interfaces.Gemini;
using HeroHubRest.Interfaces.OCR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedModels.DTO;
using SharedModels.DTO.Gemini;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HeroHubRest.Controllers.Gemini
{
    [Route("[controller]")]
    [ApiController]
    public class ExtractionController : ControllerBase
    {
        private readonly IGeminiExtractor _extractor;
        private readonly IBankStatementOCRService _ocrService;

        public ExtractionController(IGeminiExtractor extractor, IBankStatementOCRService ocrService)
        {
            _extractor = extractor;
            _ocrService = ocrService;
        }
        // --- BANK STATEMENT (UPDATED) ---
        // We just move the prompt here
        [HttpPost("/Gemini/extract-bank-statement")]
        public async Task<IActionResult> ExtractBankStatement(IFormFile file, string ApplicationID, string FileId)
        {
            string prompt = @"BankStatement";

            return await HandleExtraction(file, prompt, ApplicationID, FileId);
        }

        [HttpPost("/Gemini/extract-bank-statement-stats")]
        public async Task<IActionResult> ExtractBankStatementStats(IFormFile file, string ApplicationID, string FileId)
        {
            if (int.TryParse(FileId, out int id))
            {
                await _ocrService.MarkAsProcessingAsync(id);
            }

            string prompt = @"BankStatementStats";

            return await HandleExtraction(file, prompt, ApplicationID, FileId);
        }

        [HttpPost("/Gemini/extract-bank-statement-transactions")]
        public async Task<IActionResult> ExtractBankStatementTransactions(IFormFile file, string ApplicationID, string FileId, int PageNo = 0)
        {
            if (int.TryParse(FileId, out int id) && PageNo > 0)
            {
                await _ocrService.MarkPageAsProcessingAsync(id, PageNo);
            }

            string prompt = @"BankStatementTransactions";

            return await HandleExtraction(file, prompt, ApplicationID, FileId, null, PageNo);
        }

        [HttpPost("/Gemini/extract-bank-statement-transactions-flat")]
        public async Task<IActionResult> ExtractBankStatementTransactionsFlat(IFormFile file, string ApplicationID, string FileId, int PageNo = 0)
        {
            if (int.TryParse(FileId, out int id) && PageNo > 0)
            {
                await _ocrService.MarkPageAsProcessingAsync(id, PageNo);
            }

            string prompt = @"BankStatementTransactionsFlat";

            return await HandleExtraction(file, prompt, ApplicationID, FileId, null, PageNo);
        }

        [HttpPost("/Gemini/mark-as-errored")]
        public async Task<IActionResult> MarkAsErrored(string FileId, string Message)
        {
            if (int.TryParse(FileId, out int id))
            {
                await _ocrService.MarkAsErroredAsync(id, Message);
                return Ok(new { success = true });
            }
            return BadRequest("Invalid FileId");
        }

        [HttpPost("/Gemini/mark-page-ignored")]
        public async Task<IActionResult> MarkPageIgnored(string FileId, int PageNo, string Reason)
        {
            await _extractor.MarkPageIgnoredAsync(FileId, PageNo, Reason);
            return Ok(new { success = true });
        }

        [HttpPost("/Gemini/finalize-bank-statement")]
        public async Task<IActionResult> FinalizeBankStatement(string ApplicationID, string FileId)
        {
            var result = await _extractor.FinalizeBankStatementOCRAsync(FileId, ApplicationID);
            if (!result)
            {
                return BadRequest("Cannot finalize bank statement: not all pages have been successfully processed by Gemini.");
            }
            if (int.TryParse(FileId, out int id))
            {
                await _ocrService.MarkAsFinishedAsync(id);
            }
            return Ok(result);
        }

        [HttpPost("/Gemini/mark-as-rotated")]
        public async Task<IActionResult> MarkAsRotated(string FileId)
        {
            return Ok(await _ocrService.MarkAsRotatedAsync(FileId));
        }

        [HttpPost("/Gemini/rotate-and-order")]
        public async Task<IActionResult> RotateAndOrder(string FileId, [FromBody] List<PageRotation> rotations = null)
        {
            if (string.IsNullOrEmpty(FileId))
            {
                return BadRequest("FileId is required.");
            }
            bool success = await _extractor.RotateAndOrderFileAsync(FileId, rotations);
            if (success)
            {
                return Ok(new { success = true });
            }
            return StatusCode(500, "Failed to rotate and order document.");
        }

        [HttpPost("/Gemini/CopyDataToReport")]
        public async Task<IActionResult> CopyDataToReport(string ApplicationID)
        {
            // Use the common handler, but add our custom audit
            return Ok( await _extractor.CopyDatatoReport(ApplicationID));
        }

        // --- BANK STATEMENT (UPDATED) ---
        // We just move the prompt here
        [HttpPost("/Gemini/extract-bank-statement-all")]
        public async Task<IActionResult> ExtractBankStatementall(IFormFile file, string ApplicationID, string FileId)
        {
            string prompt = @"You are an expert financial analyst and data extractor.
Your task is to process a bank statement and return a comprehensive JSON analysis.

Perform these steps:
1.  Extract all transactions.
2.  For each transaction description, CLEAN it by removing all reference numbers, codes, or trailing digits.
3.  Categorize each transaction. You MUST use one of the following categories:
    - 'Salary': For all salary, wage, or commission payments.
    - 'Debit Order': For all debit orders.
    - 'Other Income': For any other non-salary credit. This category MUST NOT include 'Interest Received'.
    - 'Subscription/Service': For recurring subscriptions, memberships, or non-debit-order service payments (e.g., Netflix, Gym, software).
    - 'Bank Fee': For all bank-initiated charges, account fees, service fees, or interest paid.
    - 'Living Cost': For groceries, restaurants, fuel, or personal shopping.
    - 'Other': For everything else (e.g., ATM withdrawals, one-time transfers, Interest Received).

4.  Perform a mathematical audit: Calculate (Opening Balance + Total Credits - Total Debits) and compare it to the Closing Balance.
5.  Create summaries for 'Salary', 'Debit Order', 'Other Income', and 'Subscription/Service'.
6.  For the 'Debit Order', 'Other Income', and 'Subscription/Service' summaries, you MUST group transactions by their CLEANED description. For each group, provide the total count, total amount, and average amount.
7.  Perform affordability analysis by summarizing total income, fixed expenses, and discretionary spending.

Respond ONLY with a single minified JSON object. Use 'number' for all monetary values, not strings. The schema must be:
{
  ""accountHolderName"": ""string or null"",
  ""accountNumber"": ""string or null"",
  ""statementPeriodStart"": ""YYYY-MM-DD or null"",
  ""statementPeriodEnd"": ""YYYY-MM-DD or null"",
  ""openingBalance"": ""number or null"",
  ""closingBalance"": ""number or null"",
  ""affordabilitySummary"": {
    ""totalIncome"": ""number or null"",
    ""totalFixedExpenses"": ""number or null"",
    ""totalDiscretionarySpending"": ""number or null""
  },
  ""audit"": {
    ""calculatedBalance"": ""number"",
    ""auditStatus"": ""string (Passed or Failed)"",
    ""message"": ""string""
  },
  ""salarySummary"": {
    ""totalSalary"": ""number or null"",
    ""averageSalary"": ""number or null"",
    ""transactions"": [
      { ""date"": ""YYYY-MM-DD"", ""description"": ""string (cleaned)"", ""amount"": ""number"" }
    ]
  },
  ""debitOrderSummary"": {
    ""totalAmount"": ""number or null"",
    ""recurringGroups"": [
      {
        ""description"": ""string (cleaned)"",
        ""count"": ""integer"",
        ""totalAmount"": ""number"",
        ""averageAmount"": ""number""
      }
    ]
  },
  ""otherIncomeSummary"": {
    ""totalAmount"": ""number or null"",
    ""recurringGroups"": [
      {
        ""description"": ""string (cleaned)"",
        ""count"": ""integer"",
        ""totalAmount"": ""number"",
        ""averageAmount"": ""number""
      }
    ]
  },
  ""subscriptionSummary"": {
    ""totalAmount"": ""number or null"",
    ""recurringGroups"": [
      {
        ""description"": ""string (cleaned)"",
        ""count"": ""integer"",
        ""totalAmount"": ""number"",
        ""averageAmount"": ""number""
      }
    ]
  },
  ""allTransactions"": [
    {
      ""date"": ""YYYY-MM-DD"",
      ""description"": ""string (cleaned)"",
      ""category"": ""string (Salary, Debit Order, Other Income, Subscription/Service, Bank Fee, Living Cost, Other)"",
      ""debit"": ""number or null"",
      ""credit"": ""number or null"",
      ""balance"": ""number or null""
    }
  ]
}
";

            return await HandleExtraction(file, prompt, ApplicationID, FileId);
        }

        // --- 1. NEW PAYSLIP EXTRACTOR & AUDIT ---
        [HttpPost("/Gemini/extract-payslip")]
        public async Task<IActionResult> ExtractPayslip(IFormFile file, string ApplicationID, string FileId)
        {
            string prompt = @"Payslips";

            // Use the common handler, but add our custom audit
            return await HandleExtraction(file, prompt, ApplicationID, FileId, PerformPayslipAudit);
        }

        // --- 2. NEW ID DOCUMENT EXTRACTOR & AUDIT ---
        [HttpPost("/Gemini/extract-id-document")]
        public async Task<IActionResult> ExtractIdDocument(IFormFile file, string ApplicationID, string FileId)
        {
            string prompt = @"IDDocument";

            // Use the common handler, but add our custom audit
            return await HandleExtraction(file, prompt, ApplicationID, FileId, PerformIdDocumentAudit);
        }


        // --- PRIVATE HELPER METHODS ---

        /// <summary>
        /// A generic handler for all extraction requests.
        /// </summary>
        private async Task<IActionResult> HandleExtraction(IFormFile file, string prompt, string ApplicationID, string fileId, Func<JsonNode, (bool, string)> auditFunction = null, int pageNo = 0)
        {
            if (file == null || file.Length == 0)
            {
                if (int.TryParse(fileId, out int id))
                {
                    await _ocrService.MarkAsErroredAsync(id, "File is currupt or contains no data");
                }
                return BadRequest("No file uploaded.");
            }

            // 1. Define allowed MIME types (PDF + Common Images)
            var allowedMimeTypes = new List<string>
            {
                "application/pdf",
                "image/jpeg",
                "image/png"
            };
            if (!allowedMimeTypes.Contains(file.ContentType.ToLower()))
            {
                string message = $"Invalid file type: {file.ContentType}. Only PDF, JPG and PNG are supported.";

                if (int.TryParse(fileId, out int id))
                {
                    await _ocrService.MarkAsErroredAsync(id, message);
                }

                await _extractor.CreateLog(new ApplicationProgressLogDto
                {
                    ApplicationID = Convert.ToDecimal(ApplicationID),
                    StepName = prompt + " OCR",
                    Status = "Error",
                    Notes = message,
                    isWizard = true
                });

                return BadRequest(message);
            }
            try
            {
                string jsonResult;
                using (var stream = file.OpenReadStream())
                {
                    jsonResult = await _extractor.ExtractDataFromStream(stream, file.ContentType, prompt, ApplicationID, fileId, pageNo);
                }

                if (string.IsNullOrEmpty(jsonResult))
                {
                    return StatusCode(500, "Error processing the document with Gemini.");
                }

                // Parse the JSON string into a workable object
                var jsonNode = JsonNode.Parse(jsonResult);

                // --- RUN AUDIT ---
                if (auditFunction != null)
                {
                    var (isAuditValid, auditMessage) = auditFunction(jsonNode);
                    // Add the audit results to the JSON object
                    jsonNode["audit"] = new JsonObject
                    {
                        ["passed"] = isAuditValid,
                        ["message"] = auditMessage
                    };
                }

                return Ok(jsonNode);
            }
            catch (JsonException jsonEx)
            {
                if (long.TryParse(fileId, out long parsedFileId))
                {
                    await _ocrService.HandleFileFailureAsync(parsedFileId, $"Gemini returned invalid JSON. Error: {jsonEx.Message}");
                }
                return StatusCode(500, $"Gemini returned invalid JSON. Error: {jsonEx.Message}");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        /// <summary>
        /// Performs a mathematical audit on extracted payslip data.
        /// </summary>
        private (bool, string) PerformPayslipAudit(JsonNode data)
        {
            try
            {
                // 1. Get the values as decimals using the new robust helper
                decimal gross = GetDecimalFromJsonNode(data["summary"]["gross_earnings"]);
                decimal totalDeductions = GetDecimalFromJsonNode(data["summary"]["total_deductions"]);
                decimal netPay = GetDecimalFromJsonNode(data["summary"]["net_pay"]);

                // 2. The rest of your logic is the same
                decimal calculatedNet = gross - totalDeductions;

                if (Math.Abs(calculatedNet - netPay) < 0.01m) // Allow for rounding
                {
                    return (true, "Verification successful. Gross - Deductions = Net Pay.");
                }
                else
                {
                    return (false, $"TAMPERING DETECTED: Gross ({gross}) - Deductions ({totalDeductions}) = {calculatedNet}, but stated Net Pay is {netPay}.");
                }
            }
            catch (FormatException formatEx)
            {
                // A more specific error if the string is not a valid number
                return (false, $"Audit failed. Could not parse number: {formatEx.Message}");
            }
            catch (Exception ex)
            {
                return (false, $"Audit failed. Missing data or other error: {ex.Message}");
            }
        }

        /// <summary>
        /// A robust helper to get a decimal from a JsonNode,
        /// whether it's a JSON number or a string.
        /// </summary>
        private decimal GetDecimalFromJsonNode(JsonNode node)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node), "JSON node is null.");
            }

            // Check if the JSON value is a number
            if (node.GetValueKind() == JsonValueKind.Number)
            {
                return node.GetValue<decimal>();
            }

            // Check if the JSON value is a string
            if (node.GetValueKind() == JsonValueKind.String)
            {
                string strValue = node.GetValue<string>();
                // Parse the string to a decimal
                return Decimal.Parse(strValue, System.Globalization.CultureInfo.InvariantCulture);
            }

            // If it's neither, throw an error
            throw new InvalidCastException($"Cannot convert JSON token of type '{node.GetValueKind()}' to a decimal.");
        }

        /// <summary>
        /// Performs logical validation on an extracted SA ID document.
        /// </summary>
        private (bool, string) PerformIdDocumentAudit(JsonNode data)
        {
            try
            {
                string idNumber = data["id_number"]?.GetValue<string>();
                if (string.IsNullOrEmpty(idNumber) || idNumber.Length != 13)
                {
                    return (false, "Audit failed. ID Number must be 13 digits.");
                }

                // 1. Luhn Algorithm Check
                if (!IsValidLuhn(idNumber))
                {
                    return (false, "TAMPERING DETECTED: ID Number fails Luhn checksum.");
                }

                // 2. Date of Birth Check
                string idDob = idNumber.Substring(0, 6);
                string extractedDob = data["date_of_birth"].GetValue<string>(); // "YYYY-MM-DD"

                // Reformat extracted DOB to match ID DOB (YYMMDD)
                if (DateTime.TryParse(extractedDob, out DateTime dob))
                {
                    string formattedExtractedDob = dob.ToString("yyMMdd");
                    if (idDob != formattedExtractedDob)
                    {
                        return (false, $"Data mismatch. ID number DOB is {idDob} but extracted DOB is {formattedExtractedDob}.");
                    }
                }

                // 3. Gender Check
                int genderDigit = int.Parse(idNumber.Substring(6, 4));
                string idGender = (genderDigit < 5000) ? "Female" : "Male";
                string extractedGender = data["sex"].GetValue<string>();

                if (!idGender.Equals(extractedGender, StringComparison.OrdinalIgnoreCase))
                {
                    return (false, $"Data mismatch. ID number gender is {idGender} but extracted gender is {extractedGender}.");
                }

                return (true, "Verification successful. ID number passes Luhn check and matches extracted DOB/Gender.");
            }
            catch (Exception ex)
            {
                return (false, $"Audit failed. Missing data: {ex.Message}");
            }
        }

        /// <summary>
        /// Validates a 13-digit number using the Luhn checksum algorithm.
        /// </summary>
        private bool IsValidLuhn(string idNumber)
        {
            int sum = 0;
            for (int i = 0; i < idNumber.Length; i++)
            {
                int digit = idNumber[i] - '0';
                if (i % 2 == 0) // Even position (0-indexed)
                {
                    sum += digit;
                }
                else // Odd position
                {
                    int doubled = digit * 2;
                    sum += (doubled > 9) ? (doubled - 9) : doubled;
                }
            }
            return (sum % 10 == 0);
        }

        [HttpPost("/UpdateAfforabilityReport")]
        public async Task<IActionResult> UpdateAffordabilityReport(string ApplicationID)
        {
           
            // Use the common handler, but add our custom audit
            return Ok(await _extractor.UpdateAffordabilityReport(ApplicationID));
        }

        [HttpPost("/Gemini/replace-image-with-pdf")]
        public async Task<IActionResult> ReplaceImageWithPdf(int fileId, int applicationId, IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                await _ocrService.MarkAsErroredAsync(fileId, "File is currupt or contains no data");
                return BadRequest("No file uploaded.");
            }
            bool success = await _extractor.ReplaceImageWithPdfAsync(fileId, applicationId, file);
            if (success) return Ok(new { success = true });
            return StatusCode(500, "Failed to replace image with PDF.");
        }

        [HttpPost("/Gemini/extract-url-update-date")]
        public async Task<IActionResult> ExtractUrlUpdateDate(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return BadRequest("URL is required.");
            }
            var result = await _extractor.ExtractDateFromUrlAsync(url);
            try
            {
                var jsonNode = JsonNode.Parse(result);
                return Ok(jsonNode);
            }
            catch
            {
                return Ok(new { raw = result });
            }
        }
    }
}
