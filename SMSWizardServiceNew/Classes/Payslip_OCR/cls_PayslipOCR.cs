using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceCloud.dto;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Graphics;
using Syncfusion.Pdf.Parsing;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;


namespace SMSWizardServiceCloud.Classes.Payslip_OCR
{
    public class cls_PayslipOCR
    {
        public async Task ProcessPaysliptsAsync()
        {
            List<BankStatementFiles> ToProcess = await GetStatements();
            foreach (var item in ToProcess)
            {
                try
                {

                    await ProcessSingleFileAsync(item);
                }
                catch {
                
                }
            }
        }

        private async Task<List<BankStatementFiles>> GetStatements()
        {
            string HeroHubConnectionString = "";
            try
            {
                string exeDirectory = AppContext.BaseDirectory;
                string fileName = "Connection.dll";
                string fullPath = Path.Combine(exeDirectory, fileName);
                string[] allLines = File.ReadAllLines(fullPath);
                if (allLines.Length >= 2)
                {
                    HeroHubConnectionString = allLines[1];
                }
            }
            catch (IOException e)
            {
                Console.WriteLine("The file could not be read: " + e.Message);
            }
            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);
            var request = new RestRequest("GetPayslips", Method.Get);
            request.AddHeader("accept", "application/json");
            var response = await client.ExecuteAsync(request);

            if (response.IsSuccessful)
            {
                var statements = JsonConvert.DeserializeObject<ServiceResponse<List<BankStatementFiles>>>(response.Content);
                return statements.Data;
            }
            return new List<BankStatementFiles>();
        }

        private async Task ProcessSingleFileAsync(BankStatementFiles file)
        {
            if (!File.Exists(file.FilePath)) return;

            string HeroHubConnectionString = "";
            try
            {
                string exeDirectory = AppContext.BaseDirectory;
                string fileName1 = "Connection.dll";
                string fullPath = Path.Combine(exeDirectory, fileName1);
                string[] allLines = File.ReadAllLines(fullPath);
                if (allLines.Length >= 2)
                {
                    HeroHubConnectionString = allLines[1];
                }
            }
            catch (IOException e)
            {
                Console.WriteLine("The file could not be read: " + e.Message);
            }

            byte[] fileBytes = File.ReadAllBytes(file.FilePath);
            string fileext = Path.GetExtension(file.FilePath);
            string fileName = Path.GetFileName(file.FilePath);
            var options = new RestClientOptions(HeroHubConnectionString);
            options.Timeout = TimeSpan.FromMinutes(5);
            var client = new RestClient(options);
            
            var postRequest = new RestRequest($"/Gemini/extract-payslip?ApplicationID={file.ApplicationID.ToString()}&FileId={file.id}", Method.Post);
            
            string DocType = "";
            if (fileext.ToLower() == ".pdf") DocType = "application/pdf";
            else if (fileext.ToLower() == ".jpg" || fileext.ToLower() == ".jpeg") DocType = "image/jpeg";
            else if (fileext.ToLower() == ".png") DocType = "image/png";
            else throw new Exception("Unsupported file type: " + fileext);

            postRequest.AddFile("file", fileBytes, fileName, DocType);
            postRequest.AddParameter("ApplicationID", file.ApplicationID.ToString());
            postRequest.Timeout = TimeSpan.FromMinutes(5);

            var postResponse = await client.ExecuteAsync(postRequest);

            if (!postResponse.IsSuccessful && string.IsNullOrEmpty(postResponse.Content))
            {
                throw new Exception($"Gemini endpoint failed: {postResponse.StatusCode}. Response: {postResponse.Content}");
            }

            var jsonResult = postResponse.Content;
            
            try 
            {
                var rootRotations = JsonConvert.DeserializeObject<RootPageRotationsHelper>(jsonResult);
                if (rootRotations != null && rootRotations.pageRotations != null && rootRotations.pageRotations.Any())
                {
                    // Call the new rotation endpoint in HeroHubRest
                    var rotateRequest = new RestRequest($"/Gemini/rotate-and-order?FileId={file.id}", Method.Post);
                    await client.ExecuteAsync(rotateRequest);
                }
                else
                {
                    // If no rotations are returned, call mark-as-rotated to be consistent
                    var markRequest = new RestRequest($"/Gemini/mark-as-rotated?FileId={file.id}", Method.Post);
                    await client.ExecuteAsync(markRequest);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calling rotate/order endpoint for FileId {file.id}: {ex.Message}");
            }

            if (!postResponse.IsSuccessful)
            {
                throw new Exception($"Gemini endpoint failed: {postResponse.StatusCode}. Response: {postResponse.Content}");
            }
        }

        private class RootPageRotationsHelper
        {
            public List<PageRotation> pageRotations { get; set; }
        }
    }
}
