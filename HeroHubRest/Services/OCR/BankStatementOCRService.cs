using Dapper;
using DocumentFormat.OpenXml.Office2010.Excel;
using HeroHubRest.Classes;
using HeroHubRest.Interfaces.OCR;
using System.Data.SqlClient;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using PdfSharpCore.Drawing;
using HeroHubRest.Classes;
using SharedModels.DTO;
using SkiaSharp;
using Syncfusion.OCRProcessor;
using Syncfusion.Pdf.Graphics;
using Syncfusion.Pdf.Parsing;
using Syncfusion.PdfToImageConverter;
using System;
using System.Data;
using System.Drawing;
using static HeroHubRest.Classes.cls_TransactionsCapitec;

namespace HeroHubRest.Services.OCR
{
    public class BankStatementOCRService : IBankStatementOCRService
    {
        private readonly IConfiguration _configuration;
        private readonly clsDatabase _db;


        public BankStatementOCRService(IConfiguration configuration, clsDatabase db)
        {
            _configuration = configuration;
            _db = db;
        }

        private bool IsNativeTextPdf(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return false;
            }

            try
            {
                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    using (PdfLoadedDocument loadedDocument = new PdfLoadedDocument(stream))
                    {
                        int pagesToInspect = Math.Min(loadedDocument.Pages.Count, 3);
                        int totalTextLength = 0;
                        for (int i = 0; i < pagesToInspect; i++)
                        {
                            string text = loadedDocument.Pages[i].ExtractText();
                            if (!string.IsNullOrWhiteSpace(text))
                            {
                                totalTextLength += text.Trim().Length;
                            }
                        }
                        return totalTextLength > 100;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error classifying PDF {filePath}: {ex.Message}");
                return false;
            }
        }

        public async Task<ServiceResponse<List<BankStatementFiles>>> GetAllUnprocessedBankStatementsAsync()
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<BankStatementFiles>>();

            // 1. Get all raw files first (same query as before)
            const string sql = @"
              SELECT        
    ApplicationFiles.ID, 
    ApplicationData.ApplicationID, 
    REPLACE(REPLACE(ApplicationFiles.URL, '/', '\'), 'https:\\smswizard.challenorfinance.co.za', 'C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot') AS filepath, 
    ApplicationFiles.URL, 
    ApplicationFiles.DocumentType, 
    ApplicationFiles.isOCR, 
    ApplicationFiles.Pro_Flash, 
    ApplicationData.DataCapturedDate
FROM            
    ApplicationData 
INNER JOIN
    ApplicationFiles ON ApplicationData.ApplicationID = ApplicationFiles.ApplicationID
WHERE        
    (ApplicationFiles.isOCR IS NULL OR ApplicationFiles.isOCR = 0) 
    AND (ApplicationFiles.IsProcessing IS NULL OR ApplicationFiles.IsProcessing = 0) 
    AND (ApplicationFiles.DocumentType = 'Bank Statements') 
    AND (ApplicationFiles.IsDeleted IS NULL OR ApplicationFiles.IsDeleted = 0)
ORDER BY 
    CASE WHEN ApplicationData.DataCapturedDate IS NOT NULL THEN 0 ELSE 1 END,
    ApplicationFiles.DateUploaded;"; // Ensure we don't pick up already deleted ones

            try
            {
                List<BankStatementFiles> allFiles;
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    var result = await connection.QueryAsync<BankStatementFiles>(sql);
                    allFiles = result.ToList();
                }

                var finalProcessingList = new List<BankStatementFiles>();

                // 2. Group by ApplicationID to find duplicates
                var groupedFiles = allFiles.GroupBy(x => x.ApplicationID);

                foreach (var group in groupedFiles)
                {
                    // If multiple bank statements exist for one application
                    if (group.Count() > 1)
                    {
                        try
                        {
                            // Merge them, update DB, and get the new single file object
                            var mergedFile = await MergeAndRecordBankStatements(group.ToList());
                            if (mergedFile != null)
                            {
                                finalProcessingList.Add(mergedFile);
                            }
                        }
                        catch (Exception ex)
                        {
                            // If merge fails, log it locally or skip. 
                            // For now, we continue to next group to not block other apps.
                            Console.WriteLine($"Failed to merge files for App {group.Key}: {ex.Message}");
                        }
                    }
                    else
                    {
                        // If single file, just add it to the list
                        finalProcessingList.Add(group.First());
                    }
                }

                // 3. Classify and update Pro_Flash in database if not set
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    foreach (var file in finalProcessingList)
                    {
                        if (string.IsNullOrEmpty(file.Pro_Flash))
                        {
                            bool isNative = IsNativeTextPdf(file.FilePath);
                            file.Pro_Flash = isNative ? "Flash" : "Pro";
                            
                            const string updateModelSql = "UPDATE ApplicationFiles SET Pro_Flash = @Pro_Flash WHERE ID = @ID";
                            await connection.ExecuteAsync(updateModelSql, new { Pro_Flash = file.Pro_Flash, ID = file.id });
                        }
                    }
                }

                response.Data = finalProcessingList;
                response.Message = finalProcessingList.Count > 0 ? "Progress BankStatement retrieved successfully." : "No BankStatement entries found.";
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred while retrieving the progress BankStatement: {ex.Message}";
                response.Data = new List<BankStatementFiles>();
                return response;
            }
        }

        public async Task MarkAsProcessingAsync(int fileId)
        {
            const string sql = "UPDATE ApplicationFiles SET IsProcessing = 1, ProcessingStarted = GETDATE(), ProcessingFinished = NULL WHERE ID = @ID";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(sql, new { ID = fileId });
            }
        }

        public async Task MarkAsFinishedAsync(int fileId)
        {
            const string sql = "UPDATE ApplicationFiles SET IsProcessing = 0, ProcessingFinished = GETDATE() WHERE ID = @ID";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(sql, new { ID = fileId });
            }
        }
        public async Task MarkAsErroredAsync(int fileId, string errorMessage)
        {
            await HandleFileFailureAsync(fileId, errorMessage);
        }

        public async Task<bool> HandleFileFailureAsync(long fileId, string errorMessage)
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
                const string sql = "UPDATE ApplicationFiles SET Error = 1, ErrorMessage = @ErrorMessage, isOCR = 1, IsProcessing = 0 WHERE ID = @ID";
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    await connection.ExecuteAsync(sql, new { ID = fileId, ErrorMessage = errorMessage });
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

        public async Task MarkPageAsProcessingAsync(int fileId, int pageNo)
        {
            const string sql = @"
                UPDATE pageRotations 
                SET IsProcessingPage = 1, PageProcessingStarted = GETDATE(), PageProcessingFinished = NULL 
                WHERE FileID = @FileID AND pageNo = @PageNo";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(sql, new { FileID = fileId, PageNo = pageNo });
            }
        }

        public async Task<bool> MarkAsRotatedAsync(string fileId)
        {
            const string sql = "UPDATE ApplicationFiles SET isRotated = 1 WHERE ID = @ID";
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(sql, new { ID = fileId });
                return true;
            }
        }

        private async Task<BankStatementFiles> MergeAndRecordBankStatements(List<BankStatementFiles> filesToMerge)
        {
            if (filesToMerge == null || filesToMerge.Count == 0) return null;

            var firstFile = filesToMerge.First();
            string applicationId = firstFile.ApplicationID.ToString();

            // A. Setup Paths
            string sourceDirectory = Path.GetDirectoryName(firstFile.FilePath);
            string newFileName = $"Merged_Statements_{applicationId}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
            string FileNameOnly = newFileName;
            string newFilePath = Path.Combine(sourceDirectory, newFileName);

            // B. Perform PDF Merge using PdfSharpCore
            try
            {
                using (PdfDocument outputDocument = new PdfDocument())
                {
                    foreach (var file in filesToMerge)
                    {
                        if (File.Exists(file.FilePath))
                        {
                            string extension = Path.GetExtension(file.FilePath).ToLower();

                            // --- OPTION 1: It is a PDF file ---
                            if (extension == ".pdf")
                            {
                                try
                                {
                                    using (PdfDocument inputDocument = PdfReader.Open(file.FilePath, PdfDocumentOpenMode.Import))
                                    {
                                        int count = inputDocument.PageCount;
                                        for (int idx = 0; idx < count; idx++)
                                        {
                                            PdfPage page = inputDocument.Pages[idx];
                                            outputDocument.AddPage(page);
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Failed to merge PDF chunk {file.FilePath}: {ex.Message}");
                                }
                            }
                            // --- OPTION 2: It is an Image file (JPG, PNG, BMP, JPEG) ---
                            else if (extension == ".jpg" || extension == ".jpeg" || extension == ".png" || extension == ".bmp" || extension == ".tif" || extension == ".tiff")
                            {
                                try
                                {
                                    using (XImage img = XImage.FromFile(file.FilePath))
                                    {
                                        // Create a new page
                                        PdfPage page = outputDocument.AddPage();

                                        // Set page size to match the image dimensions (preserving resolution for OCR)
                                        // XImage dimensions are usually in points, so this keeps 1:1 scale
                                        page.Width = img.PointWidth;
                                        page.Height = img.PointHeight;

                                        using (XGraphics gfx = XGraphics.FromPdfPage(page))
                                        {
                                            gfx.DrawImage(img, 0, 0, page.Width, page.Height);
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Failed to merge Image chunk {file.FilePath}: {ex.Message}");
                                }
                            }
                        }
                    }

                    // Save the document
                    if (outputDocument.PageCount > 0)
                    {
                        outputDocument.Save(newFilePath);
                    }
                    else
                    {
                        // If no pages were added (e.g. all files failed or were empty), return null
                        return null;
                    }
                }

                // C. Generate the URL for the Database
                string dbUrl = newFilePath
                    .Replace(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot", "https://smswizard.challenorfinance.co.za")
                    .Replace(@"\", "/");

                // D. Update Database (Mark old as deleted/OCR'd and Insert new)
                //clsDatabase _db = new clsDatabase();
                int newFileId = 0;

                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            // 1. Mark old files as Deleted and OCR=1
                            string updateSql = @"UPDATE ApplicationFiles 
                                         SET isDeleted = 1, isOCR = 1 
                                         WHERE ID = @ID";

                            foreach (var file in filesToMerge)
                            {
                                await connection.ExecuteAsync(updateSql, new { ID = file.id }, transaction);
                            }

                            // 2. Insert the new Merged File Record
                            string insertSql = @"INSERT INTO ApplicationFiles 
                                         (ApplicationID, FileName, URL, DocumentType, isOCR, isDeleted) 
                                         OUTPUT INSERTED.ID
                                         VALUES 
                                         (@AppID, @FileName, @URL, 'Bank Statements', 0, 0)";

                            newFileId = await connection.ExecuteScalarAsync<int>(insertSql, new
                            {
                                AppID = firstFile.ApplicationID,
                                URL = dbUrl,
                                FileName = FileNameOnly
                            }, transaction);

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                // E. Return the new BankStatementFiles object
                return new BankStatementFiles
                {
                    id = newFileId,
                    ApplicationID = firstFile.ApplicationID,
                    FilePath = newFilePath,
                    DocumentType = "Bank Statements",
                    isOCR = false
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Critical Error in MergeAndRecordBankStatements: {ex.Message}");
                return null;
            }
        }

        public async Task<ServiceResponse<List<BankStatementFiles>>> GetAllUnprocessedBankStatements_OldAsync()
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<BankStatementFiles>>();
            var logEntries = new List<BankStatementFiles>();

            const string sql = @"
              SELECT        TOP (1000) ApplicationFiles.ID, ApplicationData.ApplicationID, REPLACE(REPLACE(ApplicationFiles.URL, '/', '\'), 'https:\\smswizard.challenorfinance.co.za', 'C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot') 
                         AS filepath, ApplicationFiles.DocumentType, ApplicationFiles.isOCR
FROM            ApplicationData INNER JOIN
                         ApplicationFiles ON ApplicationData.ApplicationID = ApplicationFiles.ApplicationID
WHERE        (ApplicationFiles.isOCR IS NULL) AND (ApplicationFiles.DocumentType = 'Bank Statements') OR
                         (ApplicationFiles.isOCR = 0) AND (ApplicationFiles.DocumentType = 'Bank Statements')";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    // Use Dapper for clean mapping
                    var result = await connection.QueryAsync<BankStatementFiles>(sql);
                    logEntries = result.ToList();
                }

                response.Data = logEntries;
                response.Message = logEntries.Count > 0 ? "Progress BankStatement retrieved successfully." : "No BankStatement entries found.";
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred while retrieving the progress BankStatement: {ex.Message}";
                response.Data = new List<BankStatementFiles>();
                return response;
            }

        }

        public async Task<List<string>> ProcessBankStatementAsync(string pdfFilePath, string ApplicationID, string Id)
        {
            // Define the destination directory for images
            string destinationDirectory = "C:\\Hosting\\ChallenorFinance\\ChallenoreSMSWizard\\wwwroot\\Documents\\Applications\\"+ ApplicationID + "\\Images";
            // Convert PDF to images and get the list of image file paths
            List<string> imageFilePaths = await ConvertPdfToImages(pdfFilePath, destinationDirectory, ApplicationID, Id);
            UpdateOCRStatus(Id);
            // Here you can add additional OCR processing logic if needed
            return await Task.FromResult(imageFilePaths);
        }

        private void UpdateOCRStatus(string ID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                string updateSql = @"UPDATE       ApplicationFiles
SET                isOCR = 1
WHERE        (ID = @ID) AND (DocumentType = 'Bank Statements')";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ID", ID);
                    command.ExecuteNonQuery();
                }
            }
        }

        private void UpdateOCRError(string ID, string Error)
        {
            if (long.TryParse(ID, out long fileId))
            {
                HandleFileFailureAsync(fileId, Error).Wait();
            }
        }
        public async Task<List<string>> ConvertPdfToImages(string pdfFilePath, string destinationDirectory, string ApplicationID, string Id)
        {
            if (!Directory.Exists(destinationDirectory))
            {
                Directory.CreateDirectory(destinationDirectory);
            }

           
            FileStream inputStream = null;
            PdfToImageConverter imageConverter = new PdfToImageConverter();
            var imageFilePaths = new List<string>(); // Initialize here

                dto_OCRStats _dto_OCRStats = new dto_OCRStats();
            try
            {
                // 1. Load the PDF document
                inputStream = new FileStream(pdfFilePath, FileMode.Open, FileAccess.Read);
                imageConverter.Load(inputStream);

                // --- NEW CONVERSION LOGIC ---

                // Define the zoom factor for high-quality OCR (2.0f is 200%, equivalent to high DPI)
                // You can increase this to 3.0f or 4.0f if 2.0f is not enough.
                const float ZoomFactor = 4.0f;

                int startIndex = 0;
                int endIndex = imageConverter.PageCount - 1;

                // 2. Iterate through the pages and convert each one individually with ZoomFactor
                for (int i = startIndex; i <= endIndex; i++)
                {
                    // Call the Convert overload: Stream Convert(int pageIndex, float zoomFactor, int tileXCount, int tileYCount, int tileX, int tileY)
                    // Use 1 for all tile parameters to convert the whole page at once.
                    using (Stream imageStream = imageConverter.Convert(i, ZoomFactor, 1, 1, 0, 0))
                    {
                        // *** CRITICAL FIX: Reset the stream position ***
                        if (imageStream.CanSeek)
                        {
                            imageStream.Position = 0;
                        }
                        string fileName = Path.GetFileNameWithoutExtension(pdfFilePath);
                        string outputFilePath = Path.Combine(destinationDirectory, $"{fileName}_page_{i + 1}.png");
                        using (MemoryStream ms = new MemoryStream())
                        {
                            imageStream.CopyTo(ms);
                            byte[] imageBytes = ms.ToArray();

                            if (imageBytes.Length == 0) continue;

                            using (SKBitmap bitmap = SKBitmap.Decode(imageBytes))
                            {
                                if (bitmap == null) continue;

                                // FIX: Add using block for SKImage
                                using (SKImage skImage = SKImage.FromBitmap(bitmap))
                                {
                                    // FIX: Add using block for SKData
                                    using (SKData data = skImage.Encode(SKEncodedImageFormat.Png, 100))
                                    {
                                        using (var fileStream = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                                        {
                                            data.SaveTo(fileStream); // Use SKData's SaveTo method to write to the stream
                                        } // The fileStream is immediately flushed, closed, and disposed here.

                                        imageFilePaths.Add(outputFilePath);
                                    } // SKData disposed
                                } // SKImage disposed
                            }
                        } // MemoryStream disposed
                        _dto_OCRStats = await OCRPage(outputFilePath, ApplicationID, _dto_OCRStats); // Call OCRPage
                    }
                }
                // --- END OF NEW CONVERSION LOGIC ---
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error converting PDF: {ex.Message}");
                throw;
            }
            finally
            {
                imageConverter.Dispose();
                inputStream?.Dispose();
            }
            if(_dto_OCRStats.totalTransactions <= 15)
            {
                await CreateLog(new ApplicationProgressLogDto
                {
                    ApplicationID = Convert.ToDecimal(ApplicationID),
                    StepName = "BankStatement OCR",
                    Status = "Error",
                    Notes = $"Unreadable",
                    isWizard = true
                });
                UpdateOCRError(Id, "OCR Processed 0 Transactions - Unreadable Bank Statement"); 
            }
            else
            {
                /////////////Copy data to Report
                ///
                await CopyDatatoReport(ApplicationID);
                
            }

                await CreateLog(new ApplicationProgressLogDto
                {
                    ApplicationID = Convert.ToDecimal(ApplicationID),
                    StepName = "BankStatement OCR",
                    Status = "Inprogress",
                    Notes = $"Completed"
                });


           
            return imageFilePaths;
        }

        private async Task CopyDatatoReport(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {
                string ID = _db.Get_NextNo("AfordabilityR", "", 0);
                connection.Open();
                
                // First, deactivate any previous active report
                string deactivateSql = "UPDATE AffordabilityReport SET Active = 0 WHERE ApplicationId = @ApplicationID AND Active = 1";
                using (var deactivateCmd = new SqlCommand(deactivateSql, connection))
                {
                    deactivateCmd.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    await deactivateCmd.ExecuteNonQueryAsync();
                }

                string updateSql = @"INSERT INTO AffordabilityReport
                          (AffordabilityReportId, ApplicationId, ReportDate, Status, Active)
VALUES        ("+ ID + @"," + ApplicationID + @", GETDATE(), N'InProgress', 1)

UPDATE ApplicationsBankTransactions
SET AffordabilityReportId = " + ID + @"
WHERE ApplicationID = " + ApplicationID + @" AND AffordabilityReportId IS NULL

Insert into AffordabilityItem
SELECT "+ ID + @" as 'AffordabilityReportId', 'Salary' as 'ItemType', 'BankStatement' as 'Source', TransactionDate,'Salary' as Description , AmountIn, 1 as 'Recuring', 0 as isManual, null as Notes
FROM 
    ApplicationsBankTransactions
WHERE
    (Description LIKE N'%Salary%' OR Description LIKE N'%Salaris%') AND (ApplicationsBankTransactions.ApplicationID = "+ ApplicationID +") AND (AffordabilityReportId = " + ID + ");";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ID);
                    command.ExecuteNonQuery();
                }
                await CopyAdditionalReport(ApplicationID, ID);
                await CopyExpencesReport(ApplicationID, ID);
                await CleanDescriptions();
                await CopyDebitOrdersReport(ApplicationID, ID);
                await CleanDescriptions();
                await UpdateAffordabilityReport(ApplicationID);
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
        Description,
        AmountIn
    FROM
        ApplicationsBankTransactions
    WHERE
        
        AmountIn IS NOT NULL AND AmountIn > 100 AND
        NOT(Description Like '%Fuel%') ANd NOT(Description Like '%Groceries%') AND
        (ApplicationID = "+ ApplicationID +@") AND (AffordabilityReportId = " + ID + @")
    GROUP BY
        Description,
        AmountIn
    HAVING
        -- This is the key: filter to only include combinations that occurred at least twice
        COUNT(Id) > 1
)

insert into [dbo].[AffordabilityItem]
  SELECT "+ ID +@" as 'AffordabilityReportId', 'AdditionalIncome' as 'ItemType', 'BankStatement' as 'Source', T.TransactionDate, T.Description , T.AmountIn, 1 as 'Recuring', 0 as isManual, null as Notes
    -- You can add other fields like AmountIn, Fee, RunningTotal if needed
FROM
    ApplicationsBankTransactions AS T
INNER JOIN
    RecurringTransactions AS R
    ON T.Description = R.Description
    AND T.AmountIn = R.AmountIn
WHERE T.AffordabilityReportId = " + ID + @"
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
            //clsDatabase _db = new clsDatabase();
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
        (ApplicationID = "+ ApplicationID +@") AND (NOT(Description like '%Debit%')) AND (NOT(Description like '%Fuel%')) AND (AffordabilityReportId = " + ID + @")
    GROUP BY
        Description,
        AmountOut
    HAVING
        -- This is the key: filter to only include combinations that occurred at least twice
        COUNT(Id) > 1
)

insert into [dbo].[AffordabilityItem]
SELECT "+ ID +@" as 'AffordabilityReportId', 'MonthlyExpense' as 'ItemType', 'BankStatement' as 'Source', T.TransactionDate, T.Description , T.AmountOut, 1 as 'Recuring', 0 as isManual, null as Notes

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
        private async Task CopyDebitOrdersReport(string ApplicationID, string ID)
        {
            //clsDatabase _db = new clsDatabase();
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
        (ApplicationID = "+ ApplicationID +@") AND (Description like '%Debit%') AND (AffordabilityReportId = " + ID + @")
    GROUP BY
        Description,
        AmountOut
    HAVING
        -- This is the key: filter to only include combinations that occurred at least twice
        COUNT(Id) > 1
)

  insert into [dbo].[AffordabilityItem]
    SELECT "+ ID + @" as 'AffordabilityReportId', 'DebitOrder' AS 'ItemType', 'BankStatement' AS 'Source', T.TransactionDate, T.Description, AVG(T.AmountOut) AS AmountOut, 1 AS 'Recuring', 0 AS isManual, NULL AS Notes
FROM            ApplicationsBankTransactions AS T INNER JOIN
                         RecurringTransactions AS R ON T.Description = R.Description
WHERE T.AffordabilityReportId = " + ID + @"
GROUP BY T.Description, T.TransactionDate
ORDER BY T.Description, T.TransactionDate";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private async Task CleanDescriptions()
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Banking App Immediate Payment: ', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Digital Payments', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Banking App Transfer to', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Transfer Transfer', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Eft Debit Order', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Uncategorised', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Clothing & Shoes', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Banking App Transfer Received from', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'DebiCheck Debit', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Registered Debit Order', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Payment Received', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Other Income', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'Transfer', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'—', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'-', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'_', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'0', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'1', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'2', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'3', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'4', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'5', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'6', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'7', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'8', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'9', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N'(', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N')', '')
UPDATE       AffordabilityItem SET  Description = Replace(Description, N':', '')

UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Banking App Immediate Payment: ', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Digital Payments', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Banking App Transfer to', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Transfer Transfer', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Uncategorised', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Clothing & Shoes', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Banking App Transfer Received from', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Payment Received', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Other Income', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'Transfer', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'—', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'-', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'_', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'0', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'1', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'2', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'3', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'4', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'5', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'6', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'7', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'8', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'9', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N'(', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N')', '') WHERE  (Description like '%Debit%')
UPDATE       [dbo].[ApplicationsBankTransactions] SET  Description = Replace(Description, N':', '') WHERE  (Description like '%Debit%')";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private async Task UpdateAffordabilityReport(string ApplicationID)
        {
            //clsDatabase _db = new clsDatabase();
            using (var connection = new SqlConnection(_db.ConnectionString()))
            {

                connection.Open();
                string updateSql = @"WITH AggregatedAffordabilityData AS (
    -- 1. Aggregate all the necessary amounts using conditional aggregation
    SELECT
        AR.AffordabilityReportId,
        SUM(CASE WHEN AI.ItemType = 'Salary' THEN AI.Amount ELSE 0 END) AS TotalSalary,
        SUM(CASE WHEN AI.ItemType = 'DebitOrder' THEN AI.Amount ELSE 0 END) AS TotalDebitOrder,
        SUM(CASE WHEN AI.ItemType = 'MonthlyExpense' THEN AI.Amount ELSE 0 END) AS TotalMonthlyExpense,
        SUM(CASE WHEN AI.ItemType = 'AdditionalIncome' THEN AI.Amount ELSE 0 END) AS TotalAdditionalIncome
    FROM
        dbo.AffordabilityItem AS AI
    INNER JOIN
        dbo.AffordabilityReport AS AR ON AI.AffordabilityReportId = AR.AffordabilityReportId
    -- 2. Filter for the specific ApplicationId in the CTE
    WHERE
        AR.ApplicationId = "+ ApplicationID +@"
    GROUP BY
        AR.AffordabilityReportId
)
-- 3. Perform the update using the aggregated data from the CTE
UPDATE AR
SET
    AR.SystemCalculatedSalary = AAD.TotalSalary,
    AR.SystemCalculatedDebitOrders = AAD.TotalDebitOrder,
    AR.SystemCalculatedExpenses = AAD.TotalMonthlyExpense,
    AR.SystemCalculatedAdditionalIncome = AAD.TotalAdditionalIncome,
    AR.VettedFinalSalary = AAD.TotalSalary,
    AR.VettedFinalDebitOrders = AAD.TotalDebitOrder,
    AR.VettedFinalExpenses = AAD.TotalMonthlyExpense,
    AR.VettedFinalAdditionalIncome = AAD.TotalAdditionalIncome
FROM
    dbo.AffordabilityReport AS AR
INNER JOIN
    AggregatedAffordabilityData AS AAD ON AR.AffordabilityReportId = AAD.AffordabilityReportId
-- 4. Re-confirm the ApplicationId for the update
WHERE
    AR.ApplicationId = "+ ApplicationID +@" AND AR.Active = 1;";
                using (var command = new SqlCommand(updateSql, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    command.ExecuteNonQuery();
                }
            }
        }

        private async Task<dto_OCRStats> OCRPage(string FilePath, string ApplicationID, dto_OCRStats dto_OCRStats)
        {
            string tesseractDataPath = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\Tessdata\";
            using (OCRProcessor processor = new OCRProcessor())
            {
               
                // NewTrans.RemoveFirstTwoPages(@"C:\Hosting\ChallenorFinance\Bank Statements-@f15e2409-ed93-4a8a-92a8-c64398548dd8-@account_statement.pdf", @"C:\Hosting\ChallenorFinance\Bank StatementsNew.pdf");
                //Get stream from the image file. 
               // FileStream stream = new FileStream(Path.GetFullPath(FilePath), FileMode.Open);
                FileStream stream = new FileStream(Path.GetFullPath(FilePath), FileMode.Open);
                //FileStream stream = new FileStream(Path.GetFullPath(@"C:\Hosting\ChallenorFinance\Bank StatementsNew.pdf"), FileMode.Open);
                //PdfLoadedDocument document = new PdfLoadedDocument(stream);

                //Set OCR language to process.
                processor.Settings.Language = Languages.English;
                //processor.TesseractPath = tesseractDataPath;
                //Sets Unicode font to preserve the Unicode characters in a PDF document.
                FileStream fontStream = new FileStream(Path.GetFullPath(@"C:\Hosting\ChallenorFinance\ARIALUNI.ttf"), FileMode.Open);
                processor.UnicodeFont = new PdfTrueTypeFont(fontStream, 8);

                //Perform the OCR process for an image steam.
                string ocrText = processor.PerformOCR(stream, tesseractDataPath);
                if (ocrText.Contains("Money In Money Out Fee*"))/////////////Capitec
                {
                    cls_TransactionsCapitec NewTrans = new cls_TransactionsCapitec();
                    var trans = NewTrans.ParseTransactionsFromText(ocrText);
                    await InsertTransactionsAsync(trans, ApplicationID);
                    byte[] excelFileBytes = NewTrans.ExportTransactionsToExcel(trans);
                    DateTime n = new DateTime();
                    n = DateTime.Now;
                    File.WriteAllBytes(@"C:\Hosting\ChallenorFinance\Transactions"+ n.Second.ToString() +".xlsx", excelFileBytes);
                    processor.Dispose();
                    fontStream.Dispose();
                    dto_OCRStats.totalTransactions = dto_OCRStats.totalTransactions + trans.Count;
                    return dto_OCRStats;
                }

                if (ocrText.Contains("Description Payments Deposits Balance")) /////////////Standard Bank
                {
                    cls_Transactions_SB NewTransSB = new cls_Transactions_SB();
                    var transSB = NewTransSB.ParseTransactionsFromText(ocrText);
                    await InsertTransactionsAsync(transSB, ApplicationID);
                    byte[] excelFileBytes = NewTransSB.ExportTransactionsToExcel(transSB);
                    DateTime n = new DateTime();
                    n = DateTime.Now;
                    File.WriteAllBytes(@"C:\Hosting\ChallenorFinance\Transactions" + n.Second.ToString() + ".xlsx", excelFileBytes);
                    processor.Dispose();
                    fontStream.Dispose();
                    dto_OCRStats.totalTransactions = dto_OCRStats.totalTransactions + transSB.Count;
                    return dto_OCRStats;
                }

                if (ocrText.Contains("www.fnb.co.za"))/////////////FNB
                {
                    cls_Transactions_FNB NewTransSB = new cls_Transactions_FNB();
                    var transSB = NewTransSB.ParseTransactionsFromText(ocrText);
                    await InsertTransactionsAsync(transSB, ApplicationID);
                    byte[] excelFileBytes = NewTransSB.ExportTransactionsToExcel(transSB);
                    DateTime n = new DateTime();
                    n = DateTime.Now;
                    File.WriteAllBytes(@"C:\Hosting\ChallenorFinance\Transactions" + n.Second.ToString() + ".xlsx", excelFileBytes);

                    processor.Dispose();
                    fontStream.Dispose();
                    dto_OCRStats.totalTransactions = dto_OCRStats.totalTransactions + transSB.Count;
                    return dto_OCRStats;
                }

                if (ocrText.Contains("Tran listno |Date Description Fees (R) Debits (R) Credits (R) Balance (R)") || ocrText.Contains("NEDBANK"))/////////////Netbank
                {
                    cls_Transactions_Netbank NewTransSB = new cls_Transactions_Netbank();
                    var transSB = NewTransSB.ParseTransactionsFromText(ocrText, dto_OCRStats.LastBalance);
                 await InsertTransactionsAsync(transSB, ApplicationID);
                    byte[] excelFileBytes = NewTransSB.ExportTransactionsToExcel(transSB);
                    DateTime n = new DateTime();
                    n = DateTime.Now;
                    File.WriteAllBytes(@"C:\Hosting\ChallenorFinance\Transactions" + n.Second.ToString() + ".xlsx", excelFileBytes);
                    int tottrans = transSB.Count;
                    try
                    {
                        processor.Dispose();
                        fontStream.Dispose();
                        dto_OCRStats.LastBalance = transSB[tottrans - 1].RunningTotal;
                        dto_OCRStats.totalTransactions = dto_OCRStats.totalTransactions + transSB.Count;
                        return dto_OCRStats;
                    }
                    catch
                    {
                        processor.Dispose();
                        fontStream.Dispose();
                        dto_OCRStats.totalTransactions = dto_OCRStats.totalTransactions + transSB.Count;
                        return dto_OCRStats;
                    }
                    
                }

                if (ocrText.Contains("Date Transaction Description Amount Balance"))/////////////Absa
                {
                    cls_Transactions_Absa NewTransSB = new cls_Transactions_Absa();
                    var transSB = NewTransSB.ParseTransactionsFromText(ocrText);
                    await InsertTransactionsAsync(transSB, ApplicationID);
                    //byte[] excelFileBytes = NewTransSB.ExportTransactionsToExcel(transSB);
                    //DateTime n = new DateTime();
                    //n = DateTime.Now;
                    //File.WriteAllBytes(@"C:\Hosting\ChallenorFinance\Transactions" + n.Second.ToString() + ".xlsx", excelFileBytes);
                    processor.Dispose();
                    fontStream.Dispose();
                    dto_OCRStats.totalTransactions = dto_OCRStats.totalTransactions + transSB.Count;
                    return dto_OCRStats;
                }




                // To save to a file on your computer:
                // File.WriteAllBytes(@"C:\Hosting\ChallenorFinance\Transactions.xlsx", excelFileBytes);
                //Write the OCR'ed text in text file. 
                using (StreamWriter writer = new StreamWriter(Path.GetFullPath(@"C:\Hosting\ChallenorFinance\Output.txt"), true))
                {
                    writer.WriteLine(ocrText);
                    
                }
                processor.Dispose();
                fontStream.Dispose();
                return dto_OCRStats;
            }
        }
       

            /// <summary>
            /// Adds a list of transactions to the ApplicationsBankTransactions table.
            /// </summary>
            /// <param name="transactions">The list of transactions to insert.</param>
            public async Task InsertTransactionsAsync(List<dto_Transaction> transactions, string ApplicationID)
            {
                if (transactions == null || !transactions.Any()) return;

            //clsDatabase _db = new clsDatabase();
            string insertSql = @"
               INSERT INTO ApplicationsBankTransactions
                         (ApplicationID, TransactionDate, Description, RunningTotal, AmountIn, AmountOut, Fee)
VALUES        (@ApplicationID,@TransactionDate,@Description,@RunningTotal,@AmountIn,@AmountOut,@Fee)";

                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();

                    // Using a transaction ensures that either all inserts succeed, or none do.
                    using (var sqlTransaction = connection.BeginTransaction())
                    {
                        try
                        {
                            foreach (var transaction in transactions)
                            {
                                using (var command = new SqlCommand(insertSql, connection, sqlTransaction))
                                {
                                    // Add parameters to prevent SQL injection
                                    command.Parameters.Add("@ApplicationID", SqlDbType.Int).Value = ApplicationID;
                                    command.Parameters.Add("@TransactionDate", SqlDbType.DateTime).Value = transaction.TransactionDate;
                                    command.Parameters.Add("@Description", SqlDbType.NVarChar, 255).Value = transaction.Description ?? (object)DBNull.Value;
                                    command.Parameters.Add("@AmountIn", SqlDbType.Decimal).Value = transaction.AmountIn;
                                command.Parameters.Add("@AmountOut", SqlDbType.Decimal).Value = transaction.AmountOut;
                                command.Parameters.Add("@Fee", SqlDbType.Decimal).Value = transaction.Fee;
                                command.Parameters.Add("@RunningTotal", SqlDbType.Decimal).Value = transaction.RunningTotal;

                                    await command.ExecuteNonQueryAsync();
                                }
                            }
                            // Commit the transaction if all inserts were successful
                            sqlTransaction.Commit();
                        }
                        catch
                        {
                            // Rollback if any error occurs
                            sqlTransaction.Rollback();
                            throw;
                        }
                    }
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

        public async Task<ServiceResponse<List<BankStatementFiles>>> GetAllUnprocessedPayslipsAsync()
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<BankStatementFiles>>();
            var logEntries = new List<BankStatementFiles>();

            const string sql = @"
              SELECT        TOP (1000) ApplicationFiles.ID, ApplicationData.ApplicationID, REPLACE(REPLACE(ApplicationFiles.URL, '/', '\'), 'https:\\smswizard.challenorfinance.co.za', 'C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot') 
                         AS filepath, ApplicationFiles.DocumentType, ApplicationFiles.isOCR
FROM            ApplicationData INNER JOIN
                         ApplicationFiles ON ApplicationData.ApplicationID = ApplicationFiles.ApplicationID
WHERE        (ApplicationFiles.isOCR IS NULL) AND (ApplicationFiles.DocumentType = 'Pay Slips / Letter from employer') OR
                         (ApplicationFiles.isOCR = 0) AND (ApplicationFiles.DocumentType = 'Pay Slips / Letter from employer')";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    // Use Dapper for clean mapping
                    var result = await connection.QueryAsync<BankStatementFiles>(sql);
                    logEntries = result.ToList();
                }

                response.Data = logEntries;
                response.Message = logEntries.Count > 0 ? "Progress BankStatement retrieved successfully." : "No BankStatement entries found.";
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred while retrieving the progress BankStatement: {ex.Message}";
                response.Data = new List<BankStatementFiles>();
                return response;
            }

        }
        public async Task<ServiceResponse<List<BankStatementFiles>>> GetAllUnprocessedIDAsync()
        {
            //clsDatabase _db = new clsDatabase();
            var response = new ServiceResponse<List<BankStatementFiles>>();
            var logEntries = new List<BankStatementFiles>();

            const string sql = @"
              SELECT        TOP (1000) ApplicationFiles.ID, ApplicationData.ApplicationID, REPLACE(REPLACE(ApplicationFiles.URL, '/', '\'), 'https:\\smswizard.challenorfinance.co.za', 'C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot') 
                         AS filepath, ApplicationFiles.DocumentType, ApplicationFiles.isOCR
FROM            ApplicationData INNER JOIN
                         ApplicationFiles ON ApplicationData.ApplicationID = ApplicationFiles.ApplicationID
WHERE        (ApplicationFiles.isOCR IS NULL) AND (ApplicationFiles.DocumentType = 'ID Document') OR
                         (ApplicationFiles.isOCR = 0) AND (ApplicationFiles.DocumentType = 'ID Document')";

            try
            {
                using (var connection = new SqlConnection(_db.ConnectionString()))
                {
                    await connection.OpenAsync();
                    // Use Dapper for clean mapping
                    var result = await connection.QueryAsync<BankStatementFiles>(sql);
                    logEntries = result.ToList();
                }

                response.Data = logEntries;
                response.Message = logEntries.Count > 0 ? "Progress BankStatement retrieved successfully." : "No BankStatement entries found.";
                return response;
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = $"An error occurred while retrieving the progress BankStatement: {ex.Message}";
                response.Data = new List<BankStatementFiles>();
                return response;
            }

        }



    }
}
