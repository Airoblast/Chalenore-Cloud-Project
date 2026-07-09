using Dapper;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces.DocumentService;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Data.SqlClient;
using HeroHubRest.Classes;
using SharedModels.DTO;

namespace HeroHubRest.Controllers.Documents
{
    [Route("[controller]")]
    [ApiController]
    public class DocumentController : ControllerBase
    {

        private readonly IDocumentService _documentService;
        private readonly clsDatabase _db;

        public DocumentController(IDocumentService documentService, clsDatabase db)
        {
            _documentService = documentService;
            _db = db;
        }


        [HttpPost("CreateApplicationPack")]
        public async Task<IActionResult> CreateApplicationPack([FromForm] DocumentUploadDto upload)
        {
            // Validate that at least one file is present
            if (upload.IdDocument == null && upload.Payslip == null && upload.BankStatement == null)
            {
                return BadRequest("Please upload at least one document.");
            }

            // Pass the properties from the DTO to your service
            var pdfBytes = await _documentService.GenerateApplicationPackAsync(
                upload.ApplicationDocument,
                upload.IdDocument,
                upload.Payslip,
                upload.BankStatement,
                upload.Contracts,
                upload.OtherDocuments
            );

            string fileName = $"ApplicationPack_{System.DateTime.Now:yyyyMMdd_HHmmss}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }

        [HttpGet("DownloadApplicationPack_Old/{applicationId}")]
        public async Task<IActionResult> DownloadApplicationPack_Old(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();

            // 1. Use YOUR specific query to get file paths
            // Note: I removed TOP(1000) since we are filtering by a single AppID
            string sql = @"
                SELECT 
                    ApplicationFiles.ID, 
                    ApplicationData.ApplicationID, 
                    REPLACE(REPLACE(ApplicationFiles.URL, '/', '\'), 'https:\\smswizard.challenorfinance.co.za', 'C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot') AS filepath, 
                    ApplicationFiles.DocumentType
                FROM ApplicationData 
                INNER JOIN ApplicationFiles ON ApplicationData.ApplicationID = ApplicationFiles.ApplicationID
                WHERE ApplicationData.ApplicationID = @AppId AND isDeleted = 0";

            IEnumerable<dynamic> dbFiles;
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                dbFiles = await connection.QueryAsync(sql, new { AppId = applicationId });
            }

            if (!dbFiles.Any()) return NotFound("No files found for this application.");

            // 2. Prepare streams container
            // We use a list to keep track of opened streams so we can dispose of them later
            var openStreams = new List<FileStream>();

            Stream applicationStream = null;
            Stream idStream = null;
            Stream payStream = null;
            Stream bankStream = null;
            var contractStreams = new List<Stream>();
            var otherStreams = new List<Stream>();

            try
            {
                foreach (var file in dbFiles)
                {
                    string fullPath = (string)file.filepath;
                    string docType = (string)file.DocumentType;

                    // Verify file exists on disk before trying to open
                    if (!System.IO.File.Exists(fullPath))
                    {
                        // Optional: Log that a file in DB is missing on disk
                        continue;
                    }

                    // Open file with Read access and Share.Read (so we don't lock it against other readers)
                    var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    openStreams.Add(fs); // Add to list for cleanup

                    // Categorize based on your DocumentType logic
                    if (docType.Equals("Application", StringComparison.OrdinalIgnoreCase))
                        applicationStream = fs;
                    if (docType.Equals("ID Document", StringComparison.OrdinalIgnoreCase))
                        idStream = fs;
                    else if (docType.Equals("Pay Slips / Letter from employer", StringComparison.OrdinalIgnoreCase))
                        payStream = fs;
                    else if (docType.Equals("Bank Statements", StringComparison.OrdinalIgnoreCase))
                        bankStream = fs;
                    else if (docType.Contains("Contract", StringComparison.OrdinalIgnoreCase))
                        contractStreams.Add(fs);
                    else
                        otherStreams.Add(fs);
                }

                if (openStreams.Count == 0) return NotFound("Files records exist, but the physical files are missing from the server.");

                // 3. Generate PDF using the service we created earlier
                // Ensure your IDocumentService has the 'GenerateApplicationPackFromStreamsAsync' method
                var pdfBytes = await _documentService.GenerateApplicationPackFromStreamsAsync(
                   applicationStream, idStream, payStream, bankStream, contractStreams, otherStreams
                );

                string fileName = $"Pack_{applicationId}_{DateTime.Now:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error generating pack: {ex.Message}");
            }
            finally
            {
                // 4. Cleanup: Close all file streams we opened
                foreach (var stream in openStreams)
                {
                    stream?.Dispose();
                }
            }
        }

        [HttpGet("DownloadApplicationPack/{applicationId}")]
        public async Task<IActionResult> DownloadApplicationPack(int applicationId)
        {
            //clsDatabase _db = new clsDatabase();

            // 1. Fetch only the files that actually exist in the DB
            string sql = @"
        SELECT 
            REPLACE(REPLACE(ApplicationFiles.URL, '/', '\'), 'https:\\smswizard.challenorfinance.co.za', 'C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot') AS filepath, 
            ApplicationFiles.DocumentType
        FROM ApplicationData 
        INNER JOIN ApplicationFiles ON ApplicationData.ApplicationID = ApplicationFiles.ApplicationID
        WHERE ApplicationData.ApplicationID = @AppId AND isDeleted = 0

        SELECT EmploymentNotes 
        FROM ApplicationData 
        WHERE ApplicationID = @AppId;";

            IEnumerable<dynamic> dbFiles;
            string vettingNotes = string.Empty;
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                using (var multi = await connection.QueryMultipleAsync(sql, new { AppId = applicationId }))
                {
                    dbFiles = await multi.ReadAsync<dynamic>();
                    vettingNotes = await multi.ReadFirstOrDefaultAsync<string>();
                }
            }

            if (!dbFiles.Any() && string.IsNullOrEmpty(vettingNotes))
                return NotFound("No documents or notes found for this application.");

            // 2. Define the Sorting Order
            // Files not in this list will be placed at the end (Order 99)
            var sortOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        { "CFApplicationForm", 1 },
        { "AgreementSigned", 2 },
        { "ID Document", 3 },
        { "FIC", 4 },
        { "Pay Slips / Letter from employer", 5 },
        { "Bank Statements", 6 },
        { "CFDebitformSigned", 7 },
        { "Credit Report", 8 },
        { "Employment Confirmation", 9 },
        { "Selfie With ID", 10 },
                {"AuthFormSigned" , 11  }
    };

            // 3. Sort the database records in memory
            // This handles the "Skipping": We are sorting the *dbFiles* list. 
            // If "FIC" is missing from dbFiles, it simply isn't here to be sorted.
            var sortedDbFiles = dbFiles.OrderBy(f =>
            {
                string type = (string)f.DocumentType;
                return sortOrder.TryGetValue(type, out int order) ? order : 99;
            }).ToList();

            var openStreams = new List<Stream>();

            try
            {
                // 4. Open streams only for files that exist physically
                foreach (var file in sortedDbFiles)
                {
                    string fullPath = (string)file.filepath;

                    // Safety Check: If file is in DB but missing on disk, SKIP it.
                    //if (System.IO.File.Exists(fullPath))
                    //{
                    //    var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    //    openStreams.Add(fs);
                    //}
                    if (System.IO.File.Exists(fullPath))
                    {
                        // Use FileOptions.Asynchronous if needed, but the key is keeping the stream open
                        var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                        openStreams.Add(fs);
                    }
                }

                if (openStreams.Count == 0) return NotFound("File records found, but physical files are missing.");

                // 5. Send the final clean list to the service
                var pdfBytes = await _documentService.GenerateOrderedPackAsync(openStreams, vettingNotes);

                string fileName = $"Pack_{applicationId}_{DateTime.Now:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error generating pack: {ex.Message}");
            }
            finally
            {
                // 6. Cleanup
                foreach (var stream in openStreams)
                {
                    stream?.Dispose();
                }
            }
        }
    }
}
