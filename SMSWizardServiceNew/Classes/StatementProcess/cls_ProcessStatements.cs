using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Spreadsheet;
using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceCloud.dto;
using SMSWizardServiceNew.Classes;
using SMSWizardServiceNew.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Interop;
using ZMD_Service;
using ZMD_Service.Classes;
using static SMSWizardServiceNew.Models.mod_Contacts;

namespace SMSWizardServiceCloud.Classes.StatementProcess
{
    internal class cls_ProcessStatements
    {
        public async Task Start()
        {
            // This method will be used to process statements
            DataTable data = await GetData();
            DataTable MailingListdata = await GetMailingData();
            clsDatabase _db = new clsDatabase();
            foreach (DataRow row in data.Rows)
            {

                ServiceResponse<bool> statement =  await ProcessStatement(row["AccountNo"].ToString(), row["BatchNo"].ToString(), row["ID_No"].ToString());
                if (statement.Data)
                {
                   bool processed = false;
                    if (row["Email"].ToString() != "")
                    {
                        try
                        {
                            string subject = MailingListdata.Rows[0][1].ToString();
                            subject = subject.Replace("{Account no}", row["AccountNo"].ToString());
                            subject = subject.Replace("{Name}", row["Initials"].ToString() + " " + row["Surname"].ToString());
                            string msg = MailingListdata.Rows[0][2].ToString();
                            msg = msg.Replace("{Account no}", row["AccountNo"].ToString());
                            msg = msg.Replace("{Name}", row["Initials"].ToString() + " " + row["Surname"].ToString());
                            msg = msg + MailingListdata.Rows[0][11].ToString();
                            string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\" + row["ID_No"].ToString().Replace(" ", "") + @"\Challenor_Finance_Statement.pdf";

                            EMail eMail = new EMail();
                            eMail.SendMailStatement(row["Email"].ToString(), subject, msg, "", attachmentdirectory, "", "", "billing@challenorfinance.co.za");
                            await UpdateStatus(row["BatchNo"].ToString(), "Email Send", row["AccountNo"].ToString());
                            processed = true;
                            // AddFailedStatement(AccountNo, "Email", email);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(ex.Message);
                            processed = false;
                            //AddFailedStatement(AccountNo, ex.Message, "");
                        }

                    }
                    if (!processed)
                    {
                        string CellTo = row["WhatsApp"].ToString();
                        string CellTo2 = row["Cellphone"].ToString();
                        if (CellTo.StartsWith("0"))
                        {
                            try
                            {
                                CellTo = "27" + CellTo.Substring(1, 9);
                            }
                            catch
                            {
                                CellTo = "";
                            }
                        }
                        if (CellTo2.StartsWith("0"))
                        {
                            try
                            {
                                CellTo2 = "27" + CellTo2.Substring(1, 9);
                            }
                            catch
                            {
                                CellTo2 = "";
                            }
                        }
                        if (await CheckNo(CellTo))
                        {

                           
                            _db.InsertRemoteSendTepmplateStatement(CellTo, "challenor_finance_statement", "http://smswizard.challenorfinance.co.za/Documents/Statements/" + row["ID_No"].ToString().Replace(" ", "") + "/Challenor_Finance_Statement.pdf");
                            await UpdateStatus(row["BatchNo"].ToString(), "WhatsApp Send", row["AccountNo"].ToString());
                            
                            //AddFailedStatement(AccountNo, "Failed Not Sending Whatsapp", CellTo);
                        }
                        else if (await CheckNo(CellTo2))
                        {
                           
                            _db.InsertRemoteSendTepmplateStatement(CellTo2, "challenor_finance_statement", "http://smswizard.challenorfinance.co.za/Documents/Statements/" + row["ID_No"].ToString().Replace(" ", "") + "/Challenor_Finance_Statement.pdf");
                            await UpdateStatus(row["BatchNo"].ToString(), "WhatsApp Send", row["AccountNo"].ToString());

                          
                            //AddFailedStatement(AccountNo, "Failed Not Sending Whatsapp", CellTo);
                        }
                        else
                        {
                            try
                            {
                                string SMS;
                                if (Convert.ToDouble(row["TotalArrear"].ToString()) > 0)
                                {
                                    SMS = await GetSMSTemplate(MailingListdata.Rows[0][9].ToString() + " A");
                                }
                                else { SMS = await GetSMSTemplate(MailingListdata.Rows[0][9].ToString()); }
                                SMS = SMS.Replace("{Name}", row["Initials"].ToString() + " " + row["Surname"].ToString());
                                SMS = SMS.Replace("{Account no}", row["AccountNo"].ToString());
                                DateTime EndDate = Convert.ToDateTime(row["EndDate"].ToString());

                                SMS = SMS.Replace("{EndDate}", EndDate.ToString("yyyy-MM-dd"));
                                SMS = SMS.Replace("{Balance}", row["ClosingBalance"].ToString());
                                SMS = SMS.Replace("{Instalment}", row["Instlm"].ToString());
                                SMS = SMS.Replace("{Arrears Amount}", row["TotalArrear"].ToString());
                                string CellToSMS = row["Cellphone"].ToString();
                                if (CellToSMS.StartsWith("0"))
                                {
                                    try
                                    {
                                        CellToSMS = "27" + CellToSMS.Substring(1, 9);
                                    }
                                    catch
                                    {
                                        CellToSMS = "";
                                    }
                                }
                                _db.InsertSMSStatement(CellToSMS, SMS);
                                await UpdateStatus(row["BatchNo"].ToString(), "SMS Send", row["AccountNo"].ToString());
                            }
                            catch (Exception ex)
                            {
                                await UpdateStatus(row["BatchNo"].ToString(), "Error Sending", row["AccountNo"].ToString());
                                _db.WriteToEventLog(ex.Message);
                            }
                           

                           
                        }
                    }
                   
                }

            }

        }

        private async Task<string> GetSMSTemplate(string TemplateName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = @"SELECT        MsgTemplates.Msg
FROM            MsgTemplates
WHERE        (Name = '"+ TemplateName +"')";
            //ssql = @"SELECT * FROM `wpro_gf_entry_meta` WHERE `id` > 0";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                return dt.Rows[0][0].ToString();
            }
        }
        private async Task<bool> CheckWhatsApp(string Cell)
        {
            if (Cell == "")
            {
                return false;
            }
            if (Cell.StartsWith("27"))
            {

            }
            else
            {
                Cell = "27" + Cell;
            }
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        CellNo, HasWhatsApp
FROM            ClientWhatsApp
WHERE        (CellNo = @Cell)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cell;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if (dt.Rows.Count == 0)
            {
                if (await CheckAPIWhatsApp(Cell))
                { return true; }
                else { return false; }
            }
            else
            {
                if (dt.Rows[0][1].ToString() == "false")
                {
                    return false;
                }
                else
                {
                    return true;
                }
            }

        }
        private async Task<bool> CheckNo(string Cell)
        {

            MessagePut _MessagePut = new MessagePut();

            var client = new HttpClient();
            string url = "https://smswizardrest.challenorfinance.co.za/GetCheckClientCell?Cell=" + Cell;
            client.BaseAddress = new Uri(url);
            HttpResponseMessage response = await client.GetAsync("");
            if (response.IsSuccessStatusCode)
            {
                string content = response.Content.ReadAsStringAsync().Result;
                try
                {
                    // var MyMsg = new MailingLists();
                    MessagePut result = JsonConvert.DeserializeObject<MessagePut>(content);
                    return result.success;

                }
                catch
                {
                    _MessagePut.success = false;
                    return _MessagePut.success;
                }

            }
            else
            {

                _MessagePut.success = false;
                return _MessagePut.success;

            }
        }

        private async Task<bool> CheckAPIWhatsApp(string Cell)
        {
            var checkContact = new CheckContact();
            checkContact.blocking = "wait";

            List<string> contactList = new List<string>();
            contactList.Add(Cell);

            checkContact.contacts = contactList;

            string output = JsonConvert.SerializeObject(checkContact,
            Newtonsoft.Json.Formatting.None,
                            new JsonSerializerSettings
                            {
                                NullValueHandling = NullValueHandling.Ignore
                            });
            var options = new RestClientOptions("https://gate.whapi.cloud/contacts");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            request.AddHeader("authorization", "Bearer " + clsGlobals.ChannelToken + "");
            request.AddJsonBody(output, false);
            var response = await client.PostAsync(request);
            var MyContact = new CheckContactSuccess();
            MyContact = JsonConvert.DeserializeObject<CheckContactSuccess>(response.Content);

            if (MyContact.contacts[0].status == "valid")
            {
                AddNoToDB(Cell, "true", MyContact.contacts[0].wa_id);
                return true;
            }
            return false;

        }
        private void AddNoToDB(string cell, string status, string WhatsAppID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO ClientWhatsApp
                         (CellNo, HasWhatsApp, WhatsAppID)
VALUES        (@Cell,@Status,@WaID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = cell;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = status;
                cmd.Parameters.Add("@WaID", SqlDbType.NVarChar).Value = WhatsAppID;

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

        private async Task<ServiceResponse<bool>> ProcessStatement(string AccountNo, string BatchNo, string ClientID)
        {
            // This method will be used to process a single statement
         
            var options = new RestClientOptions(@"https://smswizardrest.challenorfinance.co.za/GetStatement?BatchID=" + BatchNo + "&AccountId=" + AccountNo + "&ClientID=" + ClientID);
            var _Client = new RestClient(options);
            var request = new RestRequest("", Method.Get);
            request.AddHeader("accept", "application/json");
            var response = await _Client.ExecuteAsync(request);
            try
            {
                return JsonConvert.DeserializeObject<ServiceResponse<bool>>(response.Content);

            }
            catch
            {
                ServiceResponse<bool> _responce = new ServiceResponse<bool>();
                _responce.Data = false;
                return _responce;
            }
        }
      
        private async Task<DataTable> GetData()
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = @"SELECT        BatchHeader.Template, BatchHeader.BatchNo, BatchStatementItems.Status AS Expr2, BatchStatementItems.AccountNo, data.ID_No, BatchStatementItems.Cellphone, BatchStatementItems.WhatsApp, 
                         BatchStatementItems.Email, BatchStatementItems.Initials, BatchStatementItems.Surname, BatchStatementItems.TotalArrear, BatchStatementItems.EndDate, BatchStatementItems.ClosingBalance, 
                         BatchStatementItems.Instlm
FROM            BatchStatementItems INNER JOIN
                         BatchHeader ON BatchStatementItems.BatchNo = BatchHeader.BatchNo INNER JOIN
                         data ON BatchStatementItems.AccountNo = data.Acc
GROUP BY BatchHeader.Template, BatchHeader.BatchNo, BatchStatementItems.Status, BatchStatementItems.AccountNo, data.ID_No, BatchStatementItems.Cellphone, BatchStatementItems.WhatsApp, BatchStatementItems.Email, 
                         BatchStatementItems.Initials, BatchStatementItems.Surname, BatchStatementItems.TotalArrear, BatchStatementItems.EndDate, BatchStatementItems.ClosingBalance, BatchStatementItems.Instlm
HAVING        (BatchStatementItems.Status IS NULL)";
            //ssql = @"SELECT * FROM `wpro_gf_entry_meta` WHERE `id` > 0";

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

        private async Task<DataTable> GetMailingData()
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = @"SELECT        MailingListTemplates.*
FROM            MailingListTemplates
where (Name = 'Statements')";
            //ssql = @"SELECT * FROM `wpro_gf_entry_meta` WHERE `id` > 0";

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

        private async Task UpdateStatus(string BatchNo, string Status, string AccountNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE    BatchStatementItems
SET           Status = @Status
WHERE     (BatchNo = @BatchNo) AND (AccountNo = @AccountNo)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = Status;
                cmd.Parameters.Add("@BatchNo", SqlDbType.NVarChar).Value = BatchNo;
                cmd.Parameters.Add("@AccountNo", SqlDbType.NVarChar).Value = AccountNo;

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
