using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Office2016.Drawing.Charts;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceCloud.dto;
using SMSWizardServiceCloud.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics.Metrics;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.Teds
{
    internal class cls_FVApplications
    {
        private ClientApplicationModel newApplication = new ClientApplicationModel();
        public async Task Start()
        {
            DataTable data = await GetData();
            foreach (DataRow row in data.Rows)
            {
              await  GetData71421(row);
                //await AddToLoanApplicatiions(row);
            }
            
        }

        private async Task<DataTable> GetData()
        {

            clsDatabase _db = new clsDatabase();
            MySqlCommand cmd = new MySqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT application_type, employer, surname, occupation, permanent_contract, firstname1, nettsalary, rsa_id, months_employed, date_of_birth, owner_tenant, address1, address2, Suburb, city, province, postcode, country, loan_amount, loan_amount, applicant_email, phone_work_area_code, phone_work_number, phone_home_area_code, phone_home_number, marital_status, phone_cell, dealer_email_customer, sex, spouse_employed, marketing_question, store_name, sales_person, contact_number, dealership_email, dealer_code, created_by, entry_id, entry_date FROM `FurnatureVibeApplications_internal` WHERE `date_pulled` IS NULL";
            //ssql = @"SELECT application_type, employer, surname, occupation, permanent_contract, firstname1, nettsalary, rsa_id, months_employed, date_of_birth, owner_tenant, address1, address2, Suburb, city, province, postcode, country, loan_amount, loan_amount, applicant_email, phone_work_area_code, phone_work_number, phone_home_area_code, phone_home_number, marital_status, phone_cell, dealer_email_customer, sex, spouse_employed, marketing_question, store_name, sales_person, contact_number, dealership_email, dealer_code, created_by, entry_id, entry_date FROM `TedsloanApplications_internal`";
            //ssql = ?"SELECT * FROM `wpro_gf_entry_meta` WHERE `id` > 0";

            MySqlDataAdapter da = new MySqlDataAdapter();
            using (MySqlConnection connection = new MySqlConnection(_db.ConnectionChalfinMySQL()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            return dt;


        }


        private async Task<bool> GetData71421(DataRow row)
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();
            if (string.IsNullOrEmpty(HeroHubConnectionString)) return false;
          
            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);
            try
            {
                // 1. Prepare Data
                newApplication.IDNo = row[7].ToString();
                newApplication.DealerCode = "418";
                newApplication.Salary = Convert.ToDecimal(row[6].ToString());
                newApplication.AdditionalIncome = Convert.ToDecimal(row[1].ToString());
                newApplication.RentAmount = Convert.ToDecimal(row[3].ToString());
                newApplication.Name = row[5].ToString();

                newApplication.Surname = row[2].ToString();
                newApplication.Address = row[11].ToString();
                newApplication.Suburb = row[13].ToString();
                newApplication.City = row[14].ToString();
                newApplication.DebtReviewChoice = "No";
                newApplication.WhatsappChoice = "Yes";
                newApplication.PostalCode = row[16].ToString();
                newApplication.CellNumber = row[24].ToString();
                newApplication.EmployerStatus = row[4].ToString();

                string UserID = "U0000333";
                newApplication.CreatedByUserID = UserID;

                // 2. Pre-Checks (Client Side only)
              

                // 3. Prepare DTO
                SubmitApplicationRequestDto requestDto = new SubmitApplicationRequestDto
                {
                    ApplicationData = newApplication,
                    UserID = UserID,
                    DealerCode = "418"
                };
                string output = JsonConvert.SerializeObject(requestDto,
                 Newtonsoft.Json.Formatting.None,
                                 new JsonSerializerSettings
                                 {
                                     NullValueHandling = NullValueHandling.Ignore
                                 });
                // 4. Call the Single Endpoint
                var request = new RestRequest("SubmitFullApplication", Method.Post);
               // request.AddHeader("Authorization", "Bearer " + ((await localStorage.GetAsync<LoginResponceModel>("sessionState")).Value).Token);
                request.AddJsonBody(requestDto);

                var response = await client.ExecuteAsync(request);

                if (response.IsSuccessful)
                {
                    var result = JsonConvert.DeserializeObject<ServiceResponse<int>>(response.Content);
                  await  SubmitNotification(result.Data.ToString());

                    await UpdateLoanApplicatiions(row);
                    if (result.Success)
                    {
                        // Success! Navigate to next screen
                        return true;
                    }
                    else
                    {
                        // Logic Failure (Rule failed, or Experian failed)
                        // The server rolled back, so we show the error and stay here/show decline
                        // if (result.Message.Contains("Failed")) // Simple check, refine based on your error messages
                        // {
                      return false;
                        // }
                        // else
                        // {
                        //     await js.InvokeVoidAsync("alert", "Submission failed: " + result.Message);
                        // }
                    }
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                return false;
            }
            
        }

        private async Task SubmitNotification(string ApplicationID)
        {
            string HeroHubConnectionString = GetHeroHubConnectionString();
        

            var options = new RestClientOptions(HeroHubConnectionString);
            var client = new RestClient(options);
            var request = new RestRequest($"PostApplicationNotification?ApplicationID={ApplicationID}&TemplateName={"HUB APP quick check approved"}&CellNo={"123"}&Button={true}&Par1={"1234"}", Method.Post);
           // request.AddHeader("Authorization", "Bearer " + ((await localStorage.GetAsync<LoginResponceModel>("sessionState")).Value).Token);
            request.AddHeader("accept", "application/json");

            try
            {
                var response = await client.ExecuteAsync(request);
                if (response.IsSuccessful)
                {

                }

                // Tutibuzz Hierarchy check and extra notification
                
            }
            catch
            {

            }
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


        private async Task AddToLoanApplicatiions(DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            MySqlCommand cmd = new MySqlCommand();
            DataSet ds = new DataSet();
            
            string ssql = "";

            ssql =
                @"INSERT INTO loanApplications_internal(application_type, employer, surname, occupation, permanent_contract, firstname1, nettsalary, rsa_id, months_employed, date_of_birth, owner_tenant, address1, address2, Suburb, city, province, postcode, country, loan_amount, applicant_email, phone_work_area_code, phone_work_number, phone_home_area_code, phone_home_number, marital_status, phone_cell, dealer_email_customer, sex, spouse_employed, marketing_question, store_name, sales_person, contact_number, dealership_email, dealer_code, created_by, entry_date) 
		VALUES (@application_type,?employer,?surname,?occupation,?permanent_contract,?firstname1,?nettsalary,@rsa_id,?months_employed,?date_of_birth,?owner_tenant,?address1,?address2, ?Suburb
,?city,?province,?postcode,?country,?loan_amount_dealer, ?applicant_email,?phone_work_area_code,?phone_work_number,?phone_home_area_code,?phone_home_number,?marital_status
,?phone_cell,?dealer_email_customer,?sex,?spouse_employed,?marketing_question,?store_name,?sales_person,?contact_number,?dealership_email,?dealer_code, ?created_by, ?entry_date)";
            MySqlConnection da = new MySqlConnection();
            using (MySqlConnection connection = new MySqlConnection(_db.ConnectionChalfinMySQL()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.Parameters.AddWithValue("@application_type", row[0].ToString());
               // cmd.Parameters.Add("?application_type", MySqlDbType.VarChar).Value = row[0].ToString();
                cmd.Parameters.Add("?employer", MySqlDbType.VarChar).Value = row[1].ToString();
                cmd.Parameters.Add("?surname", MySqlDbType.VarChar).Value = row[2].ToString();
                cmd.Parameters.Add("?occupation", MySqlDbType.VarChar).Value = row[3].ToString();
                cmd.Parameters.Add("?permanent_contract", MySqlDbType.VarChar).Value = row[4].ToString();
                cmd.Parameters.Add("?firstname1", MySqlDbType.VarChar).Value = row[5].ToString();
                cmd.Parameters.Add("?nettsalary", MySqlDbType.VarChar).Value = row[6].ToString();
                cmd.Parameters.AddWithValue("@rsa_id", row[7].ToString());
                //cmd.Parameters.Add("?rsa_id", MySqlDbType.VarChar).Value = row[7].ToString();
                cmd.Parameters.Add("?months_employed", MySqlDbType.VarChar).Value = row[8].ToString();
                cmd.Parameters.Add("?date_of_birth", MySqlDbType.VarChar).Value = row[9].ToString();
                cmd.Parameters.Add("?owner_tenant", MySqlDbType.VarChar).Value = row[10].ToString();
                cmd.Parameters.Add("?address1", MySqlDbType.VarChar).Value = row[11].ToString();
                cmd.Parameters.Add("?address2", MySqlDbType.VarChar).Value = row[12].ToString();
                cmd.Parameters.Add("?Suburb", MySqlDbType.VarChar).Value = row[13].ToString();
                cmd.Parameters.Add("?city", MySqlDbType.VarChar).Value = row[14].ToString();
                cmd.Parameters.Add("?province", MySqlDbType.VarChar).Value = row[15].ToString();
                cmd.Parameters.Add("?postcode", MySqlDbType.VarChar).Value = row[16].ToString();
                cmd.Parameters.Add("?country", MySqlDbType.VarChar).Value = row[17].ToString();
                cmd.Parameters.Add("?loan_amount_dealer", MySqlDbType.VarChar).Value = row[18].ToString();
                cmd.Parameters.Add("?applicant_email", MySqlDbType.VarChar).Value = row[20].ToString();
                cmd.Parameters.Add("?phone_work_area_code", MySqlDbType.VarChar).Value = row[21].ToString();
                cmd.Parameters.Add("?phone_work_number", MySqlDbType.VarChar).Value = row[22].ToString();
                cmd.Parameters.Add("?phone_home_area_code", MySqlDbType.VarChar).Value = row[23].ToString();
                cmd.Parameters.Add("?phone_home_number", MySqlDbType.VarChar).Value = row[24].ToString();
                cmd.Parameters.Add("?marital_status", MySqlDbType.VarChar).Value = row[25].ToString();
                cmd.Parameters.Add("?phone_cell", MySqlDbType.VarChar).Value = row[26].ToString();
                cmd.Parameters.Add("?dealer_email_customer", MySqlDbType.VarChar).Value = row[27].ToString();
                cmd.Parameters.Add("?sex", MySqlDbType.VarChar).Value = row[28].ToString();
                cmd.Parameters.Add("?spouse_employed", MySqlDbType.VarChar).Value = row[29].ToString();
                cmd.Parameters.Add("?marketing_question", MySqlDbType.VarChar).Value = row[30].ToString();
                cmd.Parameters.Add("?store_name", MySqlDbType.VarChar).Value = "TEDS HOME STORE PINETOWN";
                cmd.Parameters.Add("?sales_person", MySqlDbType.VarChar).Value = "ANDREW.M";
                cmd.Parameters.Add("?contact_number", MySqlDbType.VarChar).Value = "0714107880";
                cmd.Parameters.Add("?dealership_email", MySqlDbType.VarChar).Value = "chelsea?teds.co.za";
                cmd.Parameters.Add("?dealer_code", MySqlDbType.VarChar).Value = "00785";
                cmd.Parameters.Add("?created_by", MySqlDbType.VarChar).Value = row[36].ToString();
                //cmd.Parameters.Add("?entry_id", MySqlDbType.VarChar).Value = row[36].ToString();
                cmd.Parameters.Add("?entry_date", MySqlDbType.DateTime).Value = DateTime.Now;
                cmd.CommandText = ssql;

                try
                {
                    cmd.ExecuteNonQuery();
                  await  UpdateLoanApplicatiions(row);
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task UpdateLoanApplicatiions(DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            MySqlCommand cmd = new MySqlCommand();
            DataSet ds = new DataSet();

            string ssql = "";

            ssql =
                @"UPDATE       FurnatureVibeApplications_internal
SET                Date_Pulled = ?Date_Pulled
WHERE       entry_id = ?EntityID";
            MySqlConnection da = new MySqlConnection();
            using (MySqlConnection connection = new MySqlConnection(_db.ConnectionChalfinMySQL()))
            {
                connection.Open();
                cmd.Connection = connection;

                // cmd.Parameters.Add("?application_type", MySqlDbType.VarChar).Value = row[0].ToString();

                cmd.Parameters.Add("?EntityID", MySqlDbType.VarChar).Value = row[37].ToString();
                cmd.Parameters.Add("?Date_Pulled", MySqlDbType.DateTime).Value = DateTime.Now;
                cmd.CommandText = ssql;

                try
                {
                    cmd.ExecuteNonQuery();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

    }
}
