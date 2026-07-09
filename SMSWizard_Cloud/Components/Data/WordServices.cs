using MudBlazor;
using Syncfusion.DocIO;
using Syncfusion.DocIO.DLS;
using Syncfusion.DocIORenderer;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Security;

namespace SMSWizard_Cloud.Components.Data
{
    public class WordService
    {
        public MemoryStream ConvertWordtoPDF(string DocName, string IDNo, string PDFName)
        {
            long n = 0;
            n = IDNo.Length;
            while (n < 13)
            {
                IDNo = "0" + IDNo;
                n = n + 1;
            }
            //Open the file as Stream
            using (FileStream sourceStreamPath = new FileStream(DocName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                //Open an existing Word document.
                using (WordDocument document = new WordDocument(sourceStreamPath, FormatType.Automatic))
                {
                    //Instantiation of DocIORenderer for Word to PDF conversion
                    using (DocIORenderer render = new DocIORenderer())
                    {
                        //Converts Word document into PDF document
                        using (PdfDocument pdfDocument = render.ConvertToPDF(document))
                        {
                            PdfSecurity security = pdfDocument.Security;
                            security.KeySize = PdfEncryptionKeySize.Key256BitRevision6;
                            security.Algorithm = PdfEncryptionAlgorithm.AES;
                            //Customize permission in the document
                            security.Permissions = PdfPermissionsFlags.Print | PdfPermissionsFlags.FullQualityPrint;
                            //Provide owner and user password
                            security.OwnerPassword = "SyncOPÜ256PDF";
                            security.UserPassword = IDNo;
                            //Saves the Word document to MemoryStream.
                            MemoryStream stream = new MemoryStream();
                            pdfDocument.Save(stream);
                            stream.Position = 0;
                            DocName = DocName.Replace("docx", "pdf");
                            DocName = DocName.Replace("C_", "");
                            Stream docStream = File.Create(Path.GetFullPath(PDFName));
                            pdfDocument.Save(docStream);
                            pdfDocument.Dispose();
                            docStream.Dispose();
                                return stream;
                        }
                    }
                }
            }
        }
    }
}
