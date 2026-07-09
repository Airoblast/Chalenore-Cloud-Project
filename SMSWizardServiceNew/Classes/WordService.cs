using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using PdfSharp.Pdf.Security;
using SMSWizardServiceNew.Classes;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMSWizardServiceCloud.Classes
{
    internal class PDFService
    {
        public void AddPasswrod(string FileName, string Password)
        {
            PdfDocument document = PdfReader.Open(FileName);

            PdfSecuritySettings securitySettings = document.SecuritySettings;

            // Setting one of the passwords automatically sets the security level to 
            // PdfDocumentSecurityLevel.Encrypted128Bit.
            securitySettings.UserPassword = Password;
            securitySettings.OwnerPassword = "SyncOPÜ256PDF";

            // Don't use 40 bit encryption unless needed for compatibility reasons
            //securitySettings.DocumentSecurityLevel = PdfDocumentSecurityLevel.Encrypted40Bit;

            // Restrict some rights.
            //securitySettings.PermitAccessibilityExtractContent = false;
            securitySettings.PermitAnnotations = false;
            securitySettings.PermitAssembleDocument = false;
            securitySettings.PermitExtractContent = false;
            securitySettings.PermitFormsFill = false;
            securitySettings.PermitFullQualityPrint = false;
            securitySettings.PermitModifyDocument = false;
            securitySettings.PermitPrint = false;

            // Save the document...
            document.Save(FileName);
            document.Close();
            document.Dispose();
            Byte[] bytes = File.ReadAllBytes(FileName);
            clsGlobals.StatementBase64 = Convert.ToBase64String(bytes);
        }
    }
}
