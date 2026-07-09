using HeroHubRest.Interfaces.DocumentService;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.AspNetCore.Http;

namespace HeroHubRest.Services.Documents
{
    public class DocumentService : IDocumentService
    {
        // 1. Entry point for IFormFile (Web Uploads)
        public async Task<byte[]> GenerateApplicationPackAsync(IFormFile applicationDoc, IFormFile idDoc, IFormFile payslip, IFormFile bankStatement, List<IFormFile> contracts, List<IFormFile> otherDocs)
        {
            var streams = new List<Stream>();
            try
            {
                Stream GetStream(IFormFile f) => f?.OpenReadStream();

                var applicationStream = GetStream(applicationDoc);
                var idStream = GetStream(idDoc);
                var payStream = GetStream(payslip);
                var bankStream = GetStream(bankStatement);
                var contractStreams = contracts?.Select(c => c.OpenReadStream()).ToList();
                var otherStreams = otherDocs?.Select(c => c.OpenReadStream()).ToList();

                return await GenerateApplicationPackFromStreamsAsync(applicationStream, idStream, payStream, bankStream, contractStreams, otherStreams);
            }
            finally
            {
                // Streams are usually managed by the caller or GC, 
                // but you can explicitly dispose here if they were opened locally.
            }
        }

        // 2. Core Method that handles the specific business order
        public async Task<byte[]> GenerateApplicationPackFromStreamsAsync(Stream applicationDoc, Stream idDoc, Stream payslip, Stream bankStatement, List<Stream> contracts, List<Stream> otherDocs)
        {
            var orderedStreams = new List<Stream>();
            if (applicationDoc != null) orderedStreams.Add(applicationDoc);
            if (idDoc != null) orderedStreams.Add(idDoc);
            if (payslip != null) orderedStreams.Add(payslip);
            if (bankStatement != null) orderedStreams.Add(bankStatement);
            if (contracts != null) orderedStreams.AddRange(contracts);
            if (otherDocs != null) orderedStreams.AddRange(otherDocs);

            return await GenerateOrderedPackAsync(orderedStreams);
        }

        // 3. The QuestPDF Merging Logic
        public async Task<byte[]> GenerateOrderedPackAsync(List<Stream> orderedStreams, string vettingNotes = null)
        {
            var tempFilesForCleanup = new List<string>();
            var mergedFilePath = Path.GetTempFileName();
            tempFilesForCleanup.Add(mergedFilePath);

            try
            {
                var pdfFilesToMerge = new List<string>();

                foreach (var stream in orderedStreams)
                {
                    if (stream == null || stream.Length == 0) continue;
                    stream.Position = 0;

                    var tempItemPath = Path.GetTempFileName();
                    tempFilesForCleanup.Add(tempItemPath);

                    try
                    {
                        if (IsPdf(stream))
                        {
                            using (var fs = new FileStream(tempItemPath, FileMode.Create))
                            {
                                await stream.CopyToAsync(fs);
                            }
                            pdfFilesToMerge.Add(tempItemPath);
                        }
                        else
                        {
                            // Create the image page as a separate document
                            var imgDoc = Document.Create(container =>
                            {
                                container.Page(page =>
                                {
                                    page.Size(PageSizes.A4);
                                    page.Margin(1, Unit.Centimetre);
                                    page.Content().Image(stream).FitArea();
                                });
                            });
                            imgDoc.GeneratePdf(tempItemPath);
                            pdfFilesToMerge.Add(tempItemPath);
                        }
                    }
                    catch (Exception ex)
                    {
                        string sourceInfo = "Unknown Stream";
                        if (stream is FileStream fileStream)
                        {
                            sourceInfo = fileStream.Name;
                        }
                        throw new Exception($"Error processing file '{sourceInfo}' (Length: {stream.Length} bytes): {ex.Message}", ex);
                    }
                }

                // Add Vetting Notes
                if (!string.IsNullOrWhiteSpace(vettingNotes))
                {
                    var tempNotesPath = Path.GetTempFileName();
                    tempFilesForCleanup.Add(tempNotesPath);

                    var notesDoc = Document.Create(container =>
                    {
                        container.Page(page =>
                        {
                            page.Size(PageSizes.A4);
                            page.Margin(2, Unit.Centimetre);
                            page.Header().Text("Vetting Notes").FontSize(20).SemiBold();
                            page.Content().PaddingVertical(10).Text(vettingNotes).FontSize(11);
                        });
                    });
                    notesDoc.GeneratePdf(tempNotesPath);
                    pdfFilesToMerge.Add(tempNotesPath);
                }

                if (pdfFilesToMerge.Count == 0)
                    return Array.Empty<byte>();

                var operation = DocumentOperation.LoadFile(pdfFilesToMerge[0]);
                for (int i = 1; i < pdfFilesToMerge.Count; i++)
                {
                    operation = operation.MergeFile(pdfFilesToMerge[i]);
                }

                operation.Save(mergedFilePath);
                return await File.ReadAllBytesAsync(mergedFilePath);
            }
            finally
            {
                foreach (var tempFile in tempFilesForCleanup)
                {
                    try
                    {
                        if (File.Exists(tempFile)) File.Delete(tempFile);
                    }
                    catch { /* ignore cleanup exceptions */ }
                }
            }
        }

        private bool IsPdf(Stream stream)
        {
            if (stream == null || stream.Length < 4) return false;

            long pos = stream.Position;
            byte[] header = new byte[4];
            stream.Read(header, 0, 4);
            stream.Position = pos;

            return System.Text.Encoding.ASCII.GetString(header) == "%PDF";
        }
    }
}
