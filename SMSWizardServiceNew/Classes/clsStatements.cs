using OpenPop.Mime;
using Pop3EmailReader;
using RestSharp;
using SMSWizardServiceNew.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using Newtonsoft.Json;
using SMSWizardServiceNew.Classes;
using static SMSWizardServiceNew.Models.mod_Contacts;
using ZMD_Service.Classes;
using DocumentFormat.OpenXml.Spreadsheet;
using ClosedXML.Excel;
using System.Diagnostics;

namespace SMSWizardServiceCloud.Classes
{
    internal class clsStatements
    {
        public async Task Start()
        {
            clsDatabase _db = new clsDatabase();
            try
            {
                

                  
                  await  checkmails();
                 
            }
            catch(Exception ex) 
            {
                
                _db.WriteToEventLog(ex.Message);
            }

        }

        private async Task SendWhatsApp(string fileName, string path, string cellNo)
        {
            Byte[] bytes = File.ReadAllBytes(path);
            String file = Convert.ToBase64String(bytes);
            var options = new RestClientOptions("https://gate.whapi.cloud/messages/document");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            request.AddHeader("authorization", "Bearer VbPEOv5F4c2c7Nb7jxMG5C9rrXMiB5oz");
            request.AddJsonBody("{\"media\":\"data:application/pdf;name="+ fileName + ";base64," + file + "\",\"to\":\""+ cellNo + "\"}", false);
            var response = await client.PostAsync(request);


        }
        private async Task checkmails()
        {
            //await SendStatementReport();
            clsGlobals.StatementsActive = true;
            clsDatabase _db = new clsDatabase();
            var client = new MailRepository();
            try
            {
                
                client.Connect(hostname: "mail.challenorfinance.co.za", username: "statements@challenorfinance.co.za", password: "$tate202407XVII", port: 110, isUseSsl: false);

                var allMail = client.GetMail();

                foreach (var mail in allMail)
                {
                    try
                    {


                        var subject = mail.Message.Headers.Subject;
                        var to = string.Join(",", mail.Message.Headers.To.Select(m => m.Address));
                        var from = mail.Message.Headers.From.Address;
                        var message = GetMessageBodyAsText(mail.Message);
                        var Base45string = "";
                        string GuidId = Guid.NewGuid().ToString();
                        string AccountNo = subject.Replace(@"Challenor Finance Statement for ", "");
                        AccountNo = AccountNo.Replace(@"\", "");
                        AccountNo = AccountNo.Substring(1, 8);
                        AccountNo = AccountNo.Replace(" ", "");
                        AccountNo = AccountNo.Replace("-", "");
                        AccountNo = AccountNo.Replace("\n", "");

                        string AccountID = message;
                        AccountID = AccountID.Replace("Customer ID: ", "$");
                        AccountID = AccountID.Replace(" ", "");
                        AccountID = AccountID.Replace("\n", "");
                        AccountID = AccountID.Substring(AccountID.IndexOf("$") + 1, 13);

                        string attachmentdirectory = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\" + AccountID + @"\Challenor_Finance_Statement";

                        var attachments = client.GetAttachments(mail.Message, GuidId, attachmentdirectory, AccountID, "Statement");
                        
                        string CellTo;
                        string CellTo2;
                        CellTo = message.Replace("Customer Cell No:", "$");
                        CellTo2 = message.Replace("WhatsApp No:", "#");
                        CellTo = CellTo.Substring(CellTo.IndexOf("$") + 1, 11);
                        CellTo2 = CellTo2.Substring(CellTo2.IndexOf("#") + 1, 12);
                        CellTo = CellTo.Replace(" ", "");
                        CellTo2 = CellTo2.Replace(" ", "");
                        CellTo2 = CellTo2.Replace("\n", "");

                        string email = message.Replace("Customer Email:", "&");
                        email = email.Substring(email.IndexOf("&") + 1, (message.IndexOf("Customer Cell No:") - 17) - email.IndexOf("&") - 3);
                        email = email.Replace(" ", "");
                        email = email.Replace("\r\n", "");

                        message = @"<p>Dear Customer,</p>
<p>Please find attached your Correct Monthly Statement. To ensure your privacy, the attachment is password-protected, and the password to open it is your ID number.</p>
<p>Best Regards, <br /><br />Challenor Finance</p>";
                       // email = "";
                        if (email != "")
                        {
                            try
                            {
                               // email = "carel@evolve-ss.co.za";
                                EMail eMail = new EMail();
                                eMail.SendMailStatement(email, subject, message, "", attachmentdirectory + ".pdf", "", "", "billing@challenorfinance.co.za");
                                AddFailedStatement(AccountNo, "Email", email);
                            }
                            catch(Exception ex)
                            {
                                AddFailedStatement(AccountNo, ex.Message, "");
                            }

                        }
                        else
                        {
                           // CellTo = "0824474251";
                            if (CellTo.StartsWith("0"))
                            {
                                try
                                {
                                    CellTo = "27" +  CellTo.Substring(1, 9);
                                }
                                catch
                                {
                                    CellTo = "";
                                }
                            }
                            if (await CheckWhatsApp(CellTo2))
                            {

                                //Byte[] bytes = File.ReadAllBytes(attachmentdirectory);
                                //String file = Convert.ToBase64String(bytes);
                                //_db.InsertRemoteSendStatements(CellTo, "Please find attached your Challenor Finance Monthly Statement. To ensure your privacy, the attachment is password-protected, and the password to open it is your ID number.", "AutoStatement", "", "text", "", "");


                                ///////////// Send WhatsApp ///////////////

                                 _db.InsertRemoteSendTepmplateStatement(CellTo2, "challenor_finance_statement", "http://smswizard.challenorfinance.co.za/Documents/Statements/"+ AccountID + "/Challenor_Finance_Statement.pdf");
                                
                                AddFailedStatement(AccountNo, "WhatsApp",  CellTo2);

                                //AddFailedStatement(AccountNo, "Failed Not Sending Whatsapp", CellTo);
                            }
                            else if (await CheckWhatsApp(CellTo))
                            {

                                //Byte[] bytes = File.ReadAllBytes(attachmentdirectory);
                                //String file = Convert.ToBase64String(bytes);
                                //_db.InsertRemoteSendStatements(CellTo, "Please find attached your Challenor Finance Monthly Statement. To ensure your privacy, the attachment is password-protected, and the password to open it is your ID number.", "AutoStatement", "", "text", "", "");


                                ///////////// Send WhatsApp ///////////////

                                _db.InsertRemoteSendTepmplateStatement(CellTo, "challenor_finance_statement", "http://smswizard.challenorfinance.co.za/Documents/Statements/" + AccountID + "/Challenor_Finance_Statement.pdf");

                                AddFailedStatement(AccountNo, "WhatsApp", CellTo);

                                //AddFailedStatement(AccountNo, "Failed Not Sending Whatsapp", CellTo);
                            }
                            else
                            {
                                AddFailedStatement(AccountNo, "Failed", CellTo);
                            }

                           
                        }

            client.Delete(mail.MessageNumber);


                    }
                    catch (Exception ex)
                    {

            client.Delete(mail.MessageNumber);


                        _db.WriteToEventLog(ex.Message);
                    }
                }


                client.Disconect();
             //  await SendStatementReport();
                clsGlobals.StatementsActive = false;
                //cls_EmailSend _SendEmails = new cls_EmailSend();
                //_SendEmails.Start();
            }
            catch (Exception ex)
            {
                clsGlobals.StatementsActive = false;
                _db.WriteToEventLog(ex.Message);
                client.Disconect();
                //_db.WriteToEventLog(ex.Message);
            }
        }

        private async Task SendStatementReport()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT   format(FailedStatements.AccountID, '0000000000000') AS ClientID, FailedStatements.Date, FailedStatements.Status, FailedStatements.ToAddress, data.Acc, data.Name
FROM         data INNER JOIN
                         LatestAccount ON data.Acc = LatestAccount.Expr1 RIGHT OUTER JOIN
                         FailedStatements ON LatestAccount.ID_No = CAST(format(FailedStatements.AccountID, '0000000000000') AS varchar)
WHERE     (FailedStatements.Date > DATEADD(day, - 7, GETDATE()))
order by FailedStatements.Date";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if (dt.Rows.Count != 0)
            {
                XLWorkbook wb = new XLWorkbook();
                wb.Worksheets.Add(dt, "Sheet1");
                DateTime _dt = DateTime.Now;

                var path = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\Statements\Data\DataTableExcel" + _dt.Day + _dt.Month + _dt.Year + _dt.Millisecond + ".xlsx";
                wb.SaveAs(path);
                wb.Dispose();
                EMail _mail = new EMail();
                // await _mail.SendMail(" carel@evolve-ss.co.za", "Completed Mailing List: " + Selectedtemplate, "", "", check, "", "", "noreply@challenorfinance.co.za");
                //_mail.SendMail("debbiet@challenorfinance.co.za", "Completed Statements: ", "", "", path, "", "");
                 //_mail.SendMail("carel@evolve-ss.co.za", "Completed Statements: ", "", "", path, "", "", "billing@challenorfinance.co.za");
                _mail.SendMail("debbiet@challenorfinance.co.za", "Completed Statements: ", "", "", path, "", "", "billing@challenorfinance.co.za");
            }


        }

        private static string GetMessageBodyAsText(OpenPop.Mime.Message message)
        {
            try
            {
                List<MessagePart> list = message.FindAllTextVersions();

                // First let's try getting the plain text part:
                foreach (MessagePart part in list)
                {
                    if (part != null)
                    {
                        return part.GetBodyAsText();
                    }
                }

                // Now let's try getting the HTML part
                MessagePart html = message.FindFirstHtmlVersion();
                if (html != null)
                {
                    return html.GetBodyAsText();
                }
                return null;
            }
            catch (Exception exc)
            {
                // Handle your exception here
                return null;
            }
        }

        private async Task<bool> CheckWhatsApp(string Cell)
        {
            if(Cell == "")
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

        private void AddFailedStatement(string AccountID, string Status, string ToAddress)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO FailedStatements
                         (AccountID, HasWhatsApp, HasEmail, Date, Status, ToAddress)
VALUES        (@Account, 'No', 'No', GETDATE(), @Status, @ToAddress)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Account", SqlDbType.NVarChar).Value = AccountID;
                cmd.Parameters.Add("@ToAddress", SqlDbType.NVarChar).Value = ToAddress;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = Status;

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
