using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceCloud.dto;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.ApplicationManagement
{
    internal class cls_ApplicationManagement
    {

        public async Task Start71421()
        {
            await UpdateFDI();
            bool enableCancellations = true;
           

            DataTable data = await GetData71421(enableCancellations);
            foreach (DataRow row in data.Rows)
            {
                int daysIdle = Convert.ToInt32(row["DaysIdle"]);
                string tempName = (daysIdle >= 28) ? "HUB APP Deal Cancelled Idle" : "HUB APP Idle reminder";

                if (daysIdle >= 28)
                {
                    
                        await SendNotification(row, tempName, false);
                        await CancelApplication(row["ApplicationID"].ToString(), "Canceled due to idling");
                    
                }
                else
                {
                    await SendNotification(row, tempName, true);
                }
            }
        }

        private async Task SendNotification(DataRow row, string TempName, bool Button)
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();

            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);
            
            string appId = row["ApplicationID"].ToString();
            string cellNo = row["Phone_cell"].ToString();
            string name = row["Firstname1"].ToString();

            // Using Method.Post as per ApplicationsController.cs [HttpPost]
            var request = new RestRequest("PostApplicationNotification", Method.Post);
            request.AddQueryParameter("ApplicationID", appId);
            request.AddQueryParameter("TemplateName", TempName);
            request.AddQueryParameter("CellNo", cellNo);
            request.AddQueryParameter("Button", Button);
            request.AddQueryParameter("Par1", name);
            request.AddQueryParameter("Par2", appId);

            request.AddHeader("accept", "application/json");
          
            var response = await client.ExecuteAsync(request);

            if (response.IsSuccessful)
            {
                ServiceResponse<string> result = JsonConvert.DeserializeObject<ServiceResponse<string>>(response.Content);
                Console.WriteLine($"Notification sent for AppID {appId}: {result.Message}");
            }
            else
            {
                Console.WriteLine($"Failed to send notification for AppID {appId}: {response.ErrorMessage}");
            }
        }

        private async Task CancelApplication(string appId, string reason)
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();

            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);

            var request = new RestRequest("CancelApplication", Method.Post);
            request.AddQueryParameter("ApplicationID", appId);
            request.AddQueryParameter("Reason", reason);

            request.AddHeader("accept", "application/json");
            var response = await client.ExecuteAsync(request);

            if (response.IsSuccessful)
            {
                Console.WriteLine($"Application {appId} cancelled successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to cancel application {appId}: {response.ErrorMessage}");
            }
        }

        private async Task SendNotificationConsultant(DataRow row, string TempName)
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();


            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);
            var request = new RestRequest($"PostApplicationNotificationConsultant?ApplicationID={row[0].ToString()}&TemplateName={TempName}&CellNo=123&Button=false&Par1=123", Method.Get);
            request.AddHeader("accept", "application/json");
            var response = await client.ExecuteAsync(request);

            if (response.IsSuccessful)
            {
                ServiceResponse<string> result = JsonConvert.DeserializeObject<ServiceResponse<string>>(response.Content);
                Console.WriteLine(result.Message);

            }
        }

        private async Task UpdateFDI()
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();


            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);
            var request = new RestRequest($"Gemini/extract-url-update-date?url=https%3A%2F%2Ftfs.fic.gov.za%2FPages%2FSearch%23tabs-1", Method.Post);
            request.AddHeader("accept", "application/json");
            var response = await client.ExecuteAsync(request);

            if (response.IsSuccessful)
            {
                //ServiceResponse<string> result = JsonConvert.DeserializeObject<ServiceResponse<string>>(response.Content);
                //Console.WriteLine(result.Message);

            }
        }

        private async Task<DataTable> GetData71421(bool enableCancellations, bool isFirstRun = true)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataTable dt = new DataTable();

            // 1. Determine the exact days list based on cancellations
            string daysList = enableCancellations ? "7, 14, 21" : "7, 14, 21";

            // 2. Build the date filter condition dynamically
            string dateCondition = $"(DATEDIFF(day, DateApplyed, GETDATE()) IN ({daysList}))";

            if (isFirstRun)
            {
                // If it's the first run, we also want anything strictly older than 28 days
                dateCondition = $"({dateCondition} OR DATEDIFF(day, DateApplyed, GETDATE()) > 28)";
            }

            // 3. Construct the final SQL query
            string ssql = $@"SELECT ApplicationID, DateApplyed, Firstname1, Phone_cell, DATEDIFF(day, DateApplyed, GETDATE()) as DaysIdle 
                     FROM ApplicationData 
                     WHERE {dateCondition} AND (Appr_Decl IS NULL) AND (DataCapturedDate IS NULL)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                await connection.OpenAsync(); // Switched to Async since your method is marked async
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
            }
            return dt;
        }

        private async Task<DataTable> GetData71421Old(bool enableCancellations)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataTable dt = new DataTable();
            string daysList = enableCancellations ? "7, 14, 21, 28" : "7, 14, 21";
            string ssql = $@"SELECT ApplicationID, DateApplyed, Firstname1, Phone_cell, DATEDIFF(day, DateApplyed, GETDATE()) as DaysIdle
                            FROM ApplicationData
                            WHERE (DATEDIFF(day, DateApplyed, GETDATE()) IN ({daysList})) AND (Appr_Decl IS NULL) AND (DataCapturedDate IS NULL)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
            }
            return dt;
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

    }
}
