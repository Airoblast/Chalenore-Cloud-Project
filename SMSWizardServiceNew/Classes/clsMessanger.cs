using DocumentFormat.OpenXml.Drawing;
using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceCloud.Classes.ChatBot;
using SMSWizardServiceCloud.Classes.FurnatureVibe;
using SMSWizardServiceCloud.Classes.MetaChatbot;
using SMSWizardServiceCloud.Classes.OutGoing;
using SMSWizardServiceCloud.Classes.Web_Dealers;
using SMSWizardServiceNew.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using System.Web.UI.WebControls;
using System.Windows.Interop;
using ZMD_Service;
using static SMSWizardServiceNew.Models.mod_Contacts;

namespace SMSWizardServiceNew.Classes
{
    internal class clsMessanger
    {
        public async Task CheckandSend()
        {
            try
            {
                cls_GetWebDealers _wd = new cls_GetWebDealers();
                await _wd.Start();
                cls_WebDealerEmail _WebDealerEmail = new cls_WebDealerEmail();
                await _WebDealerEmail.Start();
            }
            catch
            {

            }

            Int32 TotalStatments = await CheckSystemStatementAmount();
            Int32 TotalSend = await CheckTotalSend();
            clsDatabase _db = new clsDatabase();
            if (clsGlobals.CheckandSendActive == true)
            {
                _db.WriteToEventLog("Check and Send runnine");
            }
            else
            {

                clsGlobals.CheckandSendActive = true;
               // _db.WriteToEventLog("Check and Send Start");


                //clsGlobals.StatementsActive = false;

                DeleteBlanks();
                LoadSettings();
                Random rnd = new Random();
                DataTable dt = GetMessagestoSend();
                if (TotalSend >= TotalStatments)
                {
                   
                }
                else
                {
                                  
                    foreach (DataRow row in dt.Rows)
                    {
                        await Task.Delay(rnd.Next(1000, 8000));
                        bool hasWhatsapp = await CheckWhatsApp(row[0].ToString());
                        if (clsGlobals.WhatsApp == "Yes")
                        {
                            if (await CheckStop(row[0].ToString()) == true)
                            {

                                await SendSMS(row[0].ToString(), row[1].ToString(), row[4].ToString(), row[3].ToString());
                            }
                            else if (row[10].ToString() == "True")
                            {
                                await SendSMS(row[0].ToString(), row[1].ToString(), row[4].ToString(), row[3].ToString());
                            }
                            else
                            {
                                if (hasWhatsapp)
                                {
                                    if (row[6].ToString() != null)
                                    {
                                        if (row[6].ToString().ToLower() == "document")
                                        {
                                            await SendWhatsappDocument(row[0].ToString(), row[1].ToString(), row[8].ToString(), row[4].ToString(), row[3].ToString(), row[5].ToString(), row[6].ToString(), row[7].ToString(), row[9].ToString(), row[11].ToString());
                                        }
                                        if (row[6].ToString().ToLower() == "text")
                                        {
                                            await SendWhatsapp(row[0].ToString(), row[1].ToString(), row[4].ToString(), row[3].ToString(), row[5].ToString(), row[6].ToString(), row[7].ToString(), row[11].ToString(), row[12].ToString(), row[13].ToString());
                                        }
                                        if (row[6].ToString().ToLower() == "image")
                                        {
                                            await SendWhatsappimage(row[0].ToString(), row[8].ToString(), row[4].ToString(), row[3].ToString(), row[5].ToString(), row[6].ToString(), row[7].ToString());
                                        }
                                    }


                                }
                                else
                                {
                                    if (row[0].ToString().Contains("C"))
                                    {
                                        return;
                                    }
                                    await SendSMS(row[0].ToString(), row[1].ToString(), row[4].ToString(), row[3].ToString());
                                }
                            }


                        }
                        else
                        {

                            //if (row[0].ToString().Contains("C"))
                            //{
                            //    return;
                            //}
                            //await SendSMS(row[0].ToString(), row[1].ToString(), row[4].ToString(), row[3].ToString());
                        }

                        TotalSend = TotalSend + 1;
                        DateTime _D = DateTime.Now;
                        _db.Runq("UPDATE       ConversationSend SET                Total = " + TotalSend + " WHERE        (DateSend = CONVERT(DATETIME, '" + _D.Year + "-" + _D.Month + "-" + _D.Day + " " + _D.Hour + ":" + _D.Minute + ":00', 102))");

                    }
                }
                try
                {
               
                    cls_ChatBotCheckAndSend _clsMessanger = new cls_ChatBotCheckAndSend();
                    await _clsMessanger.CheckandSend();
                   
                }
                catch
                {

                }

                try
                {

                   
                    clsCheckandSendOutgoing _clsMessanger = new clsCheckandSendOutgoing();
                    await _clsMessanger.CheckandSend();
                  
                }
                catch
                {

                }
                try
                {
                 
                    cls_BulkandStatements _clsMessanger = new cls_BulkandStatements();
                    await _clsMessanger.CheckandSend();

                }
                catch
                {

                }

                

                LoadStatuses();
                DeleteoldRemoteSend();
                clsGlobals.CheckandSendActive = false;
               // _db.WriteToEventLog("Check and Send Done");
            }
        }

        private void DeleteoldRemoteSend()
        {
            clsDatabase _db = new clsDatabase();
            _db.Runq(@"Delete
FROM            RemoteSend
WHERE        (DATEDIFF(DAY, DateCreated, GETDATE()) > 7)");
        }
        private async Task<bool> CheckStop(string Cell)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            if (Cell.Contains("@"))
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


            ssql = @"SELECT        CellNo
FROM            WhatsAppStop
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

            if (dt.Rows.Count > 0)
            {
                return true;
            }


            return false;

        }

        private async Task<Int32> CheckSystemStatementAmount()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        TotalConversationPerMin
FROM            System";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }




            return Convert.ToInt32(dt.Rows[0][0].ToString());

        }

        private async Task<Int32> CheckTotalSend()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            DateTime _D = DateTime.Now;

            ssql = @"SELECT        DateSend, Total
FROM            ConversationSend
WHERE        (DateSend = CONVERT(DATETIME, '" + _D.Year + "-" + _D.Month + "-" + _D.Day + " " + _D.Hour + ":" + _D.Minute + ":00', 102))";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }




            try
            {
                return Convert.ToInt32(dt.Rows[0][1].ToString());
            }
            catch
            {
                _db.Runq("INSERT INTO ConversationSend                          (DateSend, Total) VALUES        (CONVERT(DATETIME, '" + _D.Year + "-" + _D.Month + "-" + _D.Day + " " + _D.Hour + ":" + _D.Minute + ":00', 102), 0)");
                _db.Runq("DELETE FROM ConversationSend WHERE        (DateSend < CONVERT(DATETIME, '" + _D.Year + "-" + _D.Month + "-" + _D.Day + " " + _D.Hour + ":" + _D.Minute + ":00', 102))");

                return 0;
            }


        }

        private void LoadStatuses()
        {
            DataTable dt = GetStatusUpdates();
            foreach (DataRow row in dt.Rows)
            {

                clsDatabase _db = new clsDatabase();
                UpdateMsgStatus(row[0].ToString(), row[1].ToString(), Convert.ToDateTime(row[4].ToString()));

                _db.RunqEvolveCF("UPDATE       WhatsAppStatus SET                synced = GETDate() WHERE        (ID = '" + row[0].ToString() + "') AND (code = '" + row[1].ToString() + "')");
            }

        }

        public void LoadSettings()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        APIID, APIPass, APIAddress, BDays, ImportFile, ImportBat, ImportTime, NoofMSG, WhatsApp, WhatsAppToken FROM            System";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            clsGlobals.APIID = dt.Rows[0][0].ToString();
            clsGlobals.APIPass = dt.Rows[0][1].ToString();
            clsGlobals.APIAddress = dt.Rows[0][2].ToString();
            clsGlobals.BDays = dt.Rows[0][3].ToString();
            clsGlobals.ImportFile = dt.Rows[0][4].ToString();
            clsGlobals.ImportBat = dt.Rows[0][5].ToString();
            clsGlobals.ImportTime = dt.Rows[0][6].ToString();
            clsGlobals.NoofMSG = Convert.ToInt16(dt.Rows[0][7].ToString());
            clsGlobals.WhatsApp = dt.Rows[0][8].ToString();
            clsGlobals.ChannelToken = dt.Rows[0][9].ToString();

        }


        private void DeleteBlanks()
        {
            clsDatabase _db = new clsDatabase();
            _db.Runq("DELETE FROM RemoteSend WHERE        (Cell = '')");

        }

        private void DeleteMsgAfterSend(string Code)
        {
            clsDatabase _db = new clsDatabase();
           // _db.Runq("DELETE FROM RemoteSend WHERE        (Code = '" + Code + "')");
            _db.Runq("UPDATE RemoteSend SET          MessageSend = 'True' WHERE  (Code = '" + Code + "')");
        }

        private DataTable GetMessagestoSend()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


           
                ssql = @"SELECT Top 3 Cell, Msg, EMS, SendBy, Code, ConversationID, Type, FileName, Base64, fn, CASE WHEN SendAsSMS IS NULL THEN '' ELSE SendAsSMS END AS SendAsSMS, Pc, Quoted, WhatsAppID
                        FROM     RemoteSend
                        WHERE  (MessageSend is NULL)  AND (SendBy <> 'ChatBot')
                        order by Cell ";
            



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

        private DataTable GetStatusUpdates()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        WhatsAppStatus.*
FROM            WhatsAppStatus
WHERE        (synced is NULL)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionStringEvolveCF()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            return dt;
        }

        private string GetFooterMsg()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        WhatsappTemplates.*, Name AS Expr1
FROM            WhatsappTemplates
WHERE        (Name = 'FooterMsg')";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionStringEvolveCF()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            return dt.Rows[0][2].ToString();
        }

        private async Task<bool> CheckWhatsApp(string Cell)
        {
            if (Cell.Contains("@"))
            {
                return true;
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
                return false;
                //if (await CheckAPIWhatsApp(Cell))
                //{ return true; }
                //else { return false; }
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
            var options = new RestClientOptions("https://whapi.evolve-ss.co.za/contacts");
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

        private void UpdateMsgStatus(string ID, string Code, System.DateTime SDate)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (Code == "3")
            {
                ssql =
               @"UPDATE       WhatsAppMsges SET                DateDelivred = @Date WHERE        (WhatsAppID = @ID)";
            }
            if (Code == "4")
            {
                ssql =
              @"UPDATE       WhatsAppMsges SET                DateRead = @Date WHERE        (WhatsAppID = @ID)";
            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = ID;
                cmd.Parameters.Add("@Date", SqlDbType.DateTime).Value = SDate;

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

        private async Task SendWhatsapp(string Cell, string msg, string Code, string SendBy, string ConversationID, string msgType, string Filename, string Pc, string Quoted, string WhatsAppID)
        {
            if (Cell.Contains("@"))
            {

            }
            else
            {
                if (Cell.StartsWith("27"))
                {

                }
                else
                {
                    Cell = "27" + Cell;
                }
            }

            var whmsg = new MessageText();
            if (ConversationID == "")
            {
                if (Cell.Contains("@"))
                {

                }
                else
                {
                    msg = msg + GetFooterMsg();
                }
          
               
            }

            msg = msg.Replace(@"#NL", "\n");
            whmsg.body = msg;
            whmsg.to = Cell;
            if(Quoted != "")
            {
                whmsg.quoted = Quoted;
            }
            Random rnd = new Random();
            whmsg.typing_time = rnd.Next(0, 45);
            string output = JsonConvert.SerializeObject(whmsg,
            Newtonsoft.Json.Formatting.None,
                            new JsonSerializerSettings
                            {
                                NullValueHandling = NullValueHandling.Ignore
                            });
            //string output = ModeltoJsontextMsg(msg);
            var options = new RestClientOptions("https://gate.whapi.cloud/messages/text");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            request.AddHeader("authorization", "Bearer " + clsGlobals.ChannelToken + "");
            request.AddJsonBody(output, false);
            try
            {
                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };
                var response = await client.PostAsync(request);
                var MyMsg = new SendRoot();
                MyMsg = JsonConvert.DeserializeObject<SendRoot>(response.Content, settings);
                if(SendBy == "ChatBot")
                {
                    if (MyMsg.message.context != null)
                    {
                        if (MyMsg.message.context.quoted_content.body != null)
                        {
                            AddSendMsgtoDB(MyMsg.message.id, msg, Cell, ConversationID, MyMsg.message.timestamp, SendBy, msgType, Filename, "", Pc, MyMsg.message.context.quoted_content.body);
                        }

                    }
                    else
                    {
                        AddSendMsgtoDB(MyMsg.message.id, msg, Cell, ConversationID, MyMsg.message.timestamp, SendBy, msgType, Filename, "", Pc, "");

                    }
                }
                else
                {
                    if (MyMsg.message.context != null)
                    {
                        if (MyMsg.message.context.quoted_content.body != null)
                        {
                            UpdateSendMsgtoDB(MyMsg.message.id, msg, Cell, ConversationID, MyMsg.message.timestamp, SendBy, msgType, Filename, "", Pc, MyMsg.message.context.quoted_content.body, WhatsAppID);
                        }

                    }
                    else
                    {
                        UpdateSendMsgtoDB(MyMsg.message.id, msg, Cell, ConversationID, MyMsg.message.timestamp, SendBy, msgType, Filename, "", Pc, "", WhatsAppID);

                    }
                }
                DeleteMsgAfterSend(Code);
                //return await Task.FromResult(response.Content);
            }
            catch
            {

            }
        }

        private async Task SendWhatsappDocument(string Cell, string caption, string Base64, string Code, string SendBy, string ConversationID, string msgType, string Filename, string fn, string Pc)
        {
            if (Cell.StartsWith("27"))
            {

            }
            else
            {
                Cell = "27" + Cell;
            }
            var whmsg = new MessageDocument();

            whmsg.media = Base64;
            whmsg.to = Cell;
            whmsg.caption = caption;
            string output = JsonConvert.SerializeObject(whmsg,
            Newtonsoft.Json.Formatting.None,
                            new JsonSerializerSettings
                            {
                                NullValueHandling = NullValueHandling.Ignore
                            });
            //string output = ModeltoJsontextMsg(msg);
            var options = new RestClientOptions("https://gate.whapi.cloud/messages/Document");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            request.AddHeader("authorization", "Bearer " + clsGlobals.ChannelToken + "");
            request.AddJsonBody(output, false);
            try
            {
                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };
                var response = await client.PostAsync(request);
                var MyMsg = new SendRoot();
                MyMsg = JsonConvert.DeserializeObject<SendRoot>(response.Content, settings);
                string msg = "Document Sent";
                AddSendMsgtoDB(MyMsg.message.id, caption, Cell, ConversationID, MyMsg.message.timestamp, SendBy, msgType, Filename, fn, Pc, "");
                //AddSendMsgtoDB(MyMsg.message.id, "Reply 'Stop' to Remove Number, \nOr Please Add us to your Contact List ", Cell, ConversationID, MyMsg.message.timestamp, SendBy, "text", Filename);

                DeleteMsgAfterSend(Code);
                //return await Task.FromResult(response.Content);
            }
            catch
            {

            }
        }

        private async Task SendWhatsappimage(string Cell, string Base64, string Code, string SendBy, string ConversationID, string msgType, string Filename)
        {
            if (Cell.StartsWith("27"))
            {

            }
            else
            {
                Cell = "27" + Cell;
            }
            var whmsg = new MessageDocument();

            whmsg.media = Base64;
            whmsg.to = Cell;
            string output = JsonConvert.SerializeObject(whmsg,
            Newtonsoft.Json.Formatting.None,
                            new JsonSerializerSettings
                            {
                                NullValueHandling = NullValueHandling.Ignore
                            });
            //string output = ModeltoJsontextMsg(msg);
            var options = new RestClientOptions("https://gate.whapi.cloud/messages/image");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            request.AddHeader("authorization", "Bearer " + clsGlobals.ChannelToken + "");
            request.AddJsonBody(output, false);
            try
            {
                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };
                var response = await client.PostAsync(request);
                var MyMsg = new SendRoot();
                MyMsg = JsonConvert.DeserializeObject<SendRoot>(response.Content, settings);
                string msg = "Document Send";
                AddSendMsgtoDB(MyMsg.message.id, msg, Cell, ConversationID, MyMsg.message.timestamp, SendBy, msgType, Filename, "", "", "");
                DeleteMsgAfterSend(Code);
                //return await Task.FromResult(response.Content);
            }
            catch
            {

            }
        }

        private void AddSendMsgtoDB(string WhatsAppID, string Msg, string Cell, string Conversation, double DateSend, string SendBy, string msgType, string FileName, string fn, string Pc, string QuotedMsg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if(QuotedMsg != "")
            {
                ssql =
               @"INSERT INTO WhatsAppMsges
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSend, InOut, SendBy, Synced, msgType, FileName, File_Name, Pc, QuotedMsg)
VALUES        (@MsgID,@WhatsappID,@Msg,@To,@Conversation,@DateSend, 'OUT',@SendBy, GETDATE(),@msgType,@FileName,@file_Name, @Pc, @QuotedMsg)";

            }
            else
            {
                ssql =
               @"INSERT INTO WhatsAppMsges
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSend, InOut, SendBy, Synced, msgType, FileName, File_Name, Pc)
VALUES        (@MsgID,@WhatsappID,@Msg,@To,@Conversation,@DateSend, 'OUT',@SendBy, GETDATE(),@msgType,@FileName,@file_Name, @Pc)";

            }
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNo("WhatsApp", "WM", 6);
                cmd.Parameters.Add("@MsgID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = Msg;
                cmd.Parameters.Add("@To", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Conversation", SqlDbType.NVarChar).Value = Conversation;
                System.DateTime _sendDate = _db.UnixTimeStampToDateTime(DateSend);
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                cmd.Parameters.Add("@file_Name", SqlDbType.NVarChar).Value = fn;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = Pc;
                if(QuotedMsg != "")
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = QuotedMsg;
                }

                try
                {
                    cmd.ExecuteNonQuery();

                }
                catch (Exception ex)
                {
                    UpdateSendMsgtoDB(WhatsAppID, Msg, Cell, Conversation, DateSend, SendBy, Pc);
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private void UpdateSendMsgtoDB(string WhatsAppID, string Msg, string Cell, string Conversation, double DateSend, string SendBy, string msgType, string FileName, string fn, string Pc, string QuotedMsg, string PreWhatsAppID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (QuotedMsg != "")
            {
                ssql =
               @"UPDATE       WhatsAppMsges
SET                 WhatsAppID = @WhatsappID, ToNumber = @To, Conversation = @Conversation, DateSend = @DateSend, InOut = 'OUT', SendBy = @SendBy, Synced = GETDATE(), msgType = @msgType, 
                         FileName = @FileName, File_Name = @file_Name, Pc = @Pc, QuotedMsg = @QuotedMsg
WHERE        (WhatsAppID = @PreWhatAppID)";

            }
            else
            {
                ssql =
               @"UPDATE       WhatsAppMsges
SET                 WhatsAppID = @WhatsappID, ToNumber = @To, Conversation = @Conversation, DateSend = @DateSend, InOut = 'OUT', SendBy = @SendBy, Synced = GETDATE(), msgType = @msgType, 
                         FileName = @FileName, File_Name = @file_Name, Pc = @Pc
WHERE        (WhatsAppID = @PreWhatAppID)";

            }
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
               // string MsgID = _db.Get_NextNo("WhatsApp", "WM", 6);
                //cmd.Parameters.Add("@MsgID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@PreWhatAppID", SqlDbType.NVarChar).Value = PreWhatsAppID;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = Msg;
                cmd.Parameters.Add("@To", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Conversation", SqlDbType.NVarChar).Value = Conversation;
                System.DateTime _sendDate = _db.UnixTimeStampToDateTime(DateSend);
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                cmd.Parameters.Add("@file_Name", SqlDbType.NVarChar).Value = fn;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = Pc;
                if (QuotedMsg != "")
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = QuotedMsg;
                }

                try
                {
                    cmd.ExecuteNonQuery();

                }
                catch (Exception ex)
                {
                    UpdateSendMsgtoDB(WhatsAppID, Msg, Cell, Conversation, DateSend, SendBy, Pc);
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }


        private void UpdateSendMsgtoDB(string WhatsAppID, string Msg, string Cell, string Conversation, double DateSend, string SendBy, string Pc)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       WhatsAppMsges
SET                Message = @Msg, ToNumber = @To, Conversation = @Conversation, DateSend = @DateSend, InOut = 'OUT', SendBy = @SendBy, Synced = GETDATE(), Pc = @Pc
WHERE        (WhatsAppID = @WhatsappID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = Msg;
                cmd.Parameters.Add("@To", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Conversation", SqlDbType.NVarChar).Value = Conversation;
                System.DateTime _sendDate = _db.UnixTimeStampToDateTime(DateSend);
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = Pc;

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

        private async Task SendSMS(string Cell, string msg, string Code, string SendBy)
        {
            string Save_SMS = msg;
            if (Cell.StartsWith("27"))
            {

            }
            else
            {
                Cell = "27" + Cell;
            }
            string msg12 = msg.Replace(" ", "+");
            //msg12 = msg12 + "+https://challenorfinance.co.za/";
            msg = "";
            msg = msg + "number" + "1" + "=" + Cell + "&message" + "1" + "=" + msg12 + "";

            string url = "https://www.xml2sms.gsm.co.za/send?username=challenor&password=f1nanc3&ems=1&" + msg;
            WebRequest request = WebRequest.Create(url);
            request.Method = "GET";
            WebResponse response = request.GetResponse();
            HttpWebResponse myHttpWebResponse = (HttpWebResponse)request.GetResponse();
            string res = myHttpWebResponse.StatusDescription;
            response.Close();
            SaveSMS(Cell, Save_SMS, SendBy);
            DeleteMsgAfterSend(Code);
        }

        private void SaveSMS(string Cell, string msg, string SendBy)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO SavedSMSes
                         (Line, UserN, Msg, Cell, Datesend)
VALUES        (@Line,@UserN,@Msg,@Cell, GETDATE())";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNo("SavedSMS", "SMS", 6);
                cmd.Parameters.Add("@Line", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@UserN", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = msg;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cell;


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
