using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using System.Web.UI;
using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceNew.Models;
using System.Diagnostics;
using System.Runtime.Remoting.Messaging;
using System.IO;
using System.Windows.Interop;
using static ClosedXML.Excel.XLPredefinedFormat;
using ZMD_Service.Classes;
using System.Runtime.InteropServices.WindowsRuntime;
using SMSWizardServiceCloud.Classes.ChatBot;
using static SMSWizardServiceNew.Models.mod_Contacts;
using SMSWizardServiceCloud.Classes.Web_Dealers;
using System.Net.Http;
using SMSWizardServiceCloud.Models;
using Newtonsoft.Json.Linq;

namespace SMSWizardServiceNew.Classes.ChatBot
{
    internal class clsChatBot
    {
        public async Task Start()
        {
           // await GetTemplateDetailsinsights();
           // await GetTemplates();
            cls_ChckOldToConversation _cls_ChckOldToConversation = new cls_ChckOldToConversation();
            await _cls_ChckOldToConversation.Start();
            createfolders("documents");
            createfolders("images");
            bool processed = false;
            clsDatabase _db = new clsDatabase();
            DataTable _msges = await GetMsgesfromEvolve();
            foreach (DataRow row in _msges.Rows)
            {
                if(await CheckStop(row) == true)
                {
                    if(row[2].ToString().ToUpper() == "ALLOW")
                    {

                    }
                    else
                    {
                        SendReply(row[3].ToString(), "Stop WhatsApp");

                        _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");

                        return;
                    }
                   
                }
                try
                {
                    if (await CheckAfterHours(Convert.ToDateTime(row[5].ToString())) == false)
                    {
                        await ProcessOutofOfficeHours(row, "AfterHours");
                    }
                }
                catch
                {
                    return;
                }
                

                if (row[3].ToString() == "27647929419")
                {
                   
                    _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                    return;
                }
                processed = false;
                if (await ProcessMsg(row) == true)
                {
                    processed = true;
                }
                

                if (processed == false)
                {
                    //string Lastmsg = await GetLastMsg(row[3].ToString());
                    //switch(Lastmsg){
                    //    case "1":
                    //        //AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
                    //        SendAccountDetails(row[3].ToString(), row[2].ToString());
                    //        _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                    //        break;

                    //}
                    bool inconversation = await CheckConversationStatus(row[3].ToString());
                    if(inconversation == true)
                    {

                        UpdateSendMsgtoDB( row[1].ToString(), await CheckConversationID(row[3].ToString()));
                        //await SendEmailToteam(await CheckConversationID(row[3].ToString()));
                        //await SendEmailToteam2(await CheckConversationID(row[3].ToString()));
                        _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                        return;
                    }
                    bool inPconversation = await CheckPConversationStatus(row[3].ToString());
                    if (inPconversation == true)
                    {

                        UpdateSendMsgtoDBP(row[1].ToString());
                        _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                        return;
                    }
                    await MarkAsRead(row[1].ToString());
                    //AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
                    SendReply(row[3].ToString(), "NotReconised");
                    _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");

                }
            }

        }

        private async Task GetTemplates()
        {
            string accessToken = "EAAKC1DdADhcBOz2mqdZAvUUx1r0c7dcFcWXl0IIlEDVFpv7D7hbdi8o6CsKqbCkZCD0NcFvR64taJuPZADxelWfb9aniY4tpsSvuo7ZC9ZAwCMqVoZBc0tOg41CmDamaFSJA2svLZAkdlZB8rzPBBG5aqK0gY7sNcarTlM8f3yiEpJn75UztItm6AuTp0ZAZA4ZCJJPJXPgpwZDZD";
            string businessId = "659266633585788";

            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

                HttpResponseMessage response = await client.GetAsync($"https://graph.facebook.com/v22.0/{businessId}/message_templates");
                string jsonResponse = await response.Content.ReadAsStringAsync();

                mod_MessageTemplates templates = JsonConvert.DeserializeObject<mod_MessageTemplates>(jsonResponse);
                Console.WriteLine("Message Templates: " + jsonResponse);

            }
        }

        private async Task GetTemplateDetails()
        {
            string accessToken = "EAAKC1DdADhcBOz2mqdZAvUUx1r0c7dcFcWXl0IIlEDVFpv7D7hbdi8o6CsKqbCkZCD0NcFvR64taJuPZADxelWfb9aniY4tpsSvuo7ZC9ZAwCMqVoZBc0tOg41CmDamaFSJA2svLZAkdlZB8rzPBBG5aqK0gY7sNcarTlM8f3yiEpJn75UztItm6AuTp0ZAZA4ZCJJPJXPgpwZDZD";
            string businessId = "659266633585788";
            string templateId = "720885657072908";

            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

                HttpResponseMessage response = await client.GetAsync($"https://graph.facebook.com/v22.0/{businessId}/message_templates/{templateId}");
                string jsonResponse = await response.Content.ReadAsStringAsync();

                JObject templateDetails = JObject.Parse(jsonResponse);
                Console.WriteLine("Template Details: " + jsonResponse);
            }
        }

        private async Task GetTemplateDetailsinsights()
        {
            string accessToken = "EAAKC1DdADhcBOz2mqdZAvUUx1r0c7dcFcWXl0IIlEDVFpv7D7hbdi8o6CsKqbCkZCD0NcFvR64taJuPZADxelWfb9aniY4tpsSvuo7ZC9ZAwCMqVoZBc0tOg41CmDamaFSJA2svLZAkdlZB8rzPBBG5aqK0gY7sNcarTlM8f3yiEpJn75UztItm6AuTp0ZAZA4ZCJJPJXPgpwZDZD";
            string businessId = "659266633585788";
            string templateId = "720885657072908";

            

            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

                HttpResponseMessage response = await client.GetAsync($"https://graph.facebook.com/v22.0/{businessId}/message_templates/{templateId}/insights");
                string jsonResponse = await response.Content.ReadAsStringAsync();

                JObject insights = JObject.Parse(jsonResponse);
                Console.WriteLine("Messages Sent: " + insights["messages_sent"]);
                Console.WriteLine("Messages Opened: " + insights["messages_opened"]);

            }
        }
        private async Task SendEmailToteam(string ConversationID)
        {
            string email = await getEmailAddress(ConversationID);
            EMail eMail = new EMail();
            if(email != "")
            {
                eMail.SendMail(email, "New Message in conversation " + ConversationID, "New Message in conversation " + ConversationID, "", "", "", "", "");
            }
            
        }
        private async Task SendEmailToteam2(string ConversationID)
        {
            string email = await getEmailAddress2(ConversationID);
            EMail eMail = new EMail();
            if (email != "")
            {
                eMail.SendMail(email, "New Message in conversation " + ConversationID, "New Message in conversation " + ConversationID, "", "", "", "", "");
            }

        }

        private async Task<string> getEmailAddress(string ConversationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        Teams.Email, Conversations.ConversationID
FROM            Conversations INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID INNER JOIN
                         Teams ON ConversationLink.TeamUserLink = Teams.TeamID
WHERE        (Conversations.ConversationID = @ConversationID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = ConversationID;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            try
            {
                if (dt.Rows.Count > 0)
                {
                    return dt.Rows[0][0].ToString();
                }
            }
            catch
            {
                return "";
            }
           


            return "";
        }
        private async Task<string> getEmailAddress2(string ConversationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        Teams.Email2, Conversations.ConversationID
FROM            Conversations INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID INNER JOIN
                         Teams ON ConversationLink.TeamUserLink = Teams.TeamID
WHERE        (Conversations.ConversationID = @ConversationID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = ConversationID;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            try
            {
                if (dt.Rows.Count > 0)
                {
                    return dt.Rows[0][0].ToString();
                }
            }
            catch
            {
                return "";
            }



            return "";
        }
        private async Task<bool> CheckAfterHours(System.DateTime dateReceved)
        {
            System.DateTime _dt = System.DateTime.Now;
            TimeSpan start = new TimeSpan(08, 0, 0); //10 o'clock
            TimeSpan end = new TimeSpan(16, 30, 0); //12 o'clock
            TimeSpan now = System.DateTime.Now.TimeOfDay;

            if(System.DateTime.Now.DayOfWeek.ToString() == "Saterday")
            {
                 start = new TimeSpan(08, 0, 0); //10 o'clock
                 end = new TimeSpan(13, 30, 0); //12 o'clock
            }
            if (System.DateTime.Now.DayOfWeek.ToString() == "Sunday")
            {
                return false;
            }
            if ((now > start) && (now < end))
            {
                return true;
                //match found
            }
            else { return false; }

        }

        private void createfolders(string type)
        {
            string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\"+ type + @"\chats\";
            System.DateTime d = System.DateTime.Now;
            if (!Directory.Exists(Savelocation + d.Year.ToString()))
                Directory.CreateDirectory(Savelocation + d.Year.ToString());
            if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
            if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
            if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day))
                Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day);
        }
        private async Task<bool> CheckStop(DataRow _msg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        CellNo
FROM            WhatsAppStop
WHERE        (CellNo = @Cell)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = _msg[3].ToString();
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if(dt.Rows.Count > 0)
            {
                return true;
            }

          
            return false;

        }


        private async Task<bool> ProcessMsg(DataRow _msg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        BotOption, OptionType, Team, Triger
FROM            ChatBot
Where (Triger = @Triger )";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Triger", SqlDbType.NVarChar).Value = _msg[2].ToString().ToUpper();
                da.SelectCommand = cmd;
                da.Fill(dt);

            }


            foreach (DataRow row in dt.Rows)
            {
               
                if (_msg[2].ToString().ToUpper() == row[3].ToString())
                {
                    if(row[1].ToString() == "Menu")
                    {
                        Dealer dealer = await CheckWebDealer(_msg[3].ToString().ToUpper());
                        if (dealer != null)
                        {
                            if (await ProcessWebdealerConversation(_msg, row, dealer) == true)
                            {
                                return true;
                            }
                        }
                        else
                        {
                            if (await ProcessMenue(_msg, row) == true)
                            {
                                return true;
                            }
                        }
                        
                    }
                    if (row[1].ToString() == "TeamConversation")
                    {
                        if (await ProcessTeamConversation(_msg, row) == true)
                        {
                            return true;
                        }
                    }
                    if (row[1].ToString() == "Close Conversation")
                    {
                        if (await _CloseConversation(_msg, row) == true)
                        {
                            return true;
                        }
                    }
                    if (row[1].ToString() == "Stop WhatsApp")
                    {
                        if (await _StopWhatsApp(_msg, row) == true)
                        {
                            return true;
                        }
                    }

                    if (row[1].ToString() == "Allow WhatsApp")
                    {
                        if (await _AllowWhatsApp(_msg, row) == true)
                        {
                            return true;
                        }
                    }

                    return false;
                }


            }
            return false ;

        }

        private async Task<bool> _StopWhatsApp(DataRow _msg, DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            await MarkAsRead(_msg[1].ToString());
            StopWhatsApp(_msg[3].ToString());
            SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;
        }

        private async Task<bool> _AllowWhatsApp(DataRow _msg, DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            await MarkAsRead(_msg[1].ToString());
            AllowWhatsApp(_msg[3].ToString());
            SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;
        }

        private async Task<bool> _CloseConversation(DataRow _msg, DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            await MarkAsRead(_msg[1].ToString());
            Closeconversation(_msg[3].ToString());
            SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;
        }

        private async Task<bool> ProcessMenue(DataRow _msg, DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            if (row[0].ToString() == "MainMenu")
            {
                await MarkAsRead(_msg[1].ToString());

                //AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
                SendReply(_msg[3].ToString(), row[0].ToString());
                _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
                return true;
            }
            return false;
        }

        private async Task<bool> ProcessTeamConversation(DataRow _msg, DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            await MarkAsRead(_msg[1].ToString());
            bool inconversation = await CheckConversationStatus(_msg[3].ToString());
            if (inconversation == true)
            {
                SendReply(_msg[3].ToString(), "inconversation");
                _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
                return true;
            }
            // AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
            Newconversation(_msg[3].ToString(), row[2].ToString());

            //SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;
            
        }

        private async Task<bool> ProcessWebdealerConversation(DataRow _msg, DataRow row, Dealer dealer)
        {
            clsDatabase _db = new clsDatabase();
            await MarkAsRead(_msg[1].ToString());
            bool inconversation = await CheckConversationStatus(_msg[3].ToString());
            if (inconversation == true)
            {
                SendReply(_msg[3].ToString(), "inconversation");
                _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
                return true;
            }
            // AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
            NewconversationWbDealer(_msg[3].ToString(), "T000002", dealer);

            //SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;

        }

        private async Task<bool> ProcessOutofOfficeHours(DataRow _msg, string Template)
        {
            clsDatabase _db = new clsDatabase();
            //await MarkAsRead(_msg[1].ToString());
           

            SendReply(_msg[3].ToString(),Template);
           return true;

        }
        private async Task MarkAsRead(string WhatsAppID)
        {
           
           
           
            //string output = ModeltoJsontextMsg(msg);
            var options = new RestClientOptions("https://whapi.evolve-ss.co.za/messages/"+WhatsAppID);
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            request.AddHeader("authorization", "Bearer " + clsGlobals.ChannelToken + "");
            try
            {
                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    MissingMemberHandling = MissingMemberHandling.Ignore
                };
                var response = await client.PutAsync(request);
                var MyMsg = new MessagePut();
                MyMsg = JsonConvert.DeserializeObject<MessagePut>(response.Content, settings);
               
                //return await Task.FromResult(response.Content);
            }
            catch
            {

            }
        }

        private async Task<Dealer> CheckWebDealer(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = @"SELECT       DealerCode, DealerName, Cell, Contact, Owner
FROM            Dealers
WHERE        (Cell Like '%" + CellNo.Substring(2, 9) + @"%')";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                if (dt.Rows.Count == 0)
                {

                    return null;
                }
                else
                {
                    Dealer dealer = new Dealer();
                    dealer.DealerCode = dt.Rows[0][0].ToString();
                    dealer.DealerCode = dt.Rows[0][1].ToString();
                    return dealer;
                }
            }
        }

        private async Task<Boolean> CheckConversationStatus(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        ToCell, ConversationID, Status
FROM            Conversations
WHERE        (ToCell = "+ CellNo +") AND (Status = 'Open')";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                if(dt.Rows.Count == 0)
                {
                    return false;
                }
                else
                {
                    return true;
                }
            }
        }
        private async Task<Boolean> CheckPConversationStatus(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            System.DateTime _dt = System.DateTime.Now;



            ssql = @"SELECT        ToNumber, Pc, DateSend
FROM            WhatsAppMsges
WHERE  (ToNumber = '"+ CellNo + @"') AND     (Pc = 'Yes')  AND ( DateSend > DATEADD(HOUR, -24, GETDATE()))";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                if (dt.Rows.Count == 0)
                {
                    return false;
                }
                else
                {
                    return true;
                }
            }
        }
        private async Task<string> CheckConversationID(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        ToCell, ConversationID, Status
FROM            Conversations
WHERE        (ToCell = " + CellNo + ") AND (Status = 'Open')";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                if (dt.Rows.Count == 0)
                {
                    return "";
                }
                else
                {
                    return dt.Rows[0][1].ToString();
                   
                }
            }
        }

        private async Task<string> GetTemplate(string TemaplateName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        Name, Template
FROM            WhatsappTemplates
WHERE        (Name = '"+ TemaplateName + "')";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                if (dt.Rows.Count == 0)
                {
                    return "";
                }
                else
                {
                    return dt.Rows[0][1].ToString();

                }
            }
        }
        private void UpdateSendMsgtoDB(string WhatsAppID, string Conversation)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       WhatsAppMsges
SET                Conversation = @Conversation
WHERE        (WhatsAppID = @WhatsappID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
               
                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@Conversation", SqlDbType.NVarChar).Value = Conversation;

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
        private void UpdateSendMsgtoDBP(string WhatsAppID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       WhatsAppMsges
SET                Pc = @Pc
WHERE        (WhatsAppID = @WhatsappID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = "Yes";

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

        private void Closeconversation(string Cellno)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       Conversations
SET                Status = 'Close', ClosedBy = 'Client', DateClosed = GETDATE()
WHERE        (Status = 'Open') AND (ToCell = " + Cellno +")";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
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

        private void StopWhatsApp(string Cellno)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO WhatsAppStop
                         (CellNo, DateStopped)
VALUES        ('"+ Cellno +"', GETDATE())";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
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

        private void AllowWhatsApp(string Cellno)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM WhatsAppStop
WHERE        (CellNo = '"+ Cellno +"')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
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

        private void Newconversation(string Cellno, string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Conversations
                         (ConversationID, ToCell, Status, DateOpened)
VALUES        (@ConvID,@Cell, 'Open', GetDate())";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNo("Conversations", "C", 6);
                cmd.Parameters.Add("@ConvID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cellno;
                try
                {
                    cmd.ExecuteNonQuery();
                    LinkNewconversation(MsgID, TeamID);
                    NewconversationLast5Msgs(Cellno, MsgID);
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }
        private void NewconversationWbDealer(string Cellno, string TeamID, Dealer dealer)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Conversations
                         (ConversationID, ToCell, Status, DateOpened, ClientName, ClientAcc)
VALUES        (@ConvID,@Cell, 'Open', GETDATE(),@DealerName,@DealerCode)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNo("Conversations", "C", 6);
                cmd.Parameters.Add("@ConvID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cellno;
                cmd.Parameters.Add("@DealerName", SqlDbType.NVarChar).Value = dealer.name;
                cmd.Parameters.Add("@DealerCode", SqlDbType.NVarChar).Value = dealer.DealerCode;
                try
                {
                    cmd.ExecuteNonQuery();
                    LinkNewconversation(MsgID, TeamID);
                    NewconversationLast5Msgs(Cellno, MsgID);
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private void NewconversationLast5Msgs(string Cellno, string ConversationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       TOP (5) WhatsAppMsges
SET                 Conversation = @Convers
WHERE        (DateSend >= DATEADD(day, - 2, GETDATE())) AND (ToNumber = @Cell) AND (Conversation = '')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                
                cmd.Parameters.Add("@Convers", SqlDbType.NVarChar).Value = ConversationID;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cellno;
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
        private void LinkNewconversation(string ConversationID, string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO ConversationLink
                         (ConversationID, TeamUserLink)
VALUES        (@ConvID,@TeamUser)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ConvID", SqlDbType.NVarChar).Value = ConversationID;
                cmd.Parameters.Add("@TeamUser", SqlDbType.NVarChar).Value = TeamID;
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

        private async void SendReply(string Cell, string template)
        {
            try
            {
                clsDatabase _db = new clsDatabase();
                SqlCommand cmd = new SqlCommand();
                DataSet ds = new DataSet();
                DataTable dt = new DataTable();
                string ssql = "";




                ssql = @"SELECT        Name, Template
FROM            WhatsappTemplates
WHERE        (Name = '" + template + "')";


                SqlDataAdapter da = new SqlDataAdapter();
                using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
                {
                    connection.Open();
                    cmd.Connection = connection;
                    cmd.CommandText = ssql;
                    da.SelectCommand = cmd;
                    da.Fill(dt);

                }

                string msg = dt.Rows[0][1].ToString();
                msg = msg.Replace("%Client%", await GetClient(Cell, "Name", ""));


                _db.InsertRemoteSend(Cell, msg, "ChatBot", await CheckConversationID(Cell), "text", "", "");
            }
            catch
            {

            }
            
        }

        private async Task<string> GetClient(string Cell, string Detail, string IDNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (Cell.StartsWith("27"))
            {
             Cell =   Cell.Substring(2, Cell.Length - 2);
            }
            if (Cell.StartsWith("0"))
            {
                Cell = Cell.Substring(1, Cell.Length - 1);
            }

            if(Detail != "Name")
            {
                ssql = @"SELECT        data.Acc, data.Name, data.Postal_Address, data.Arrears, data.FirstInst, data.LastInst, data.Dealer, data.Goods, data.Bank_Type, data.Bank_Branch, data.Bank_Acc_No, data.DODate, data.Inst, data.Acc_Total, data.Now_Due, 
                         data.CrCtrlr, data.[Full First Name], data.Surname, data.ID_No, data.Emp_No, data.Work_Address, data.Street_Address, data.Cell, data.Tel_Home, data.Tel_Work, data.Tel_Fax, data.Employer, data.Bureaux_Score, 
                         data.Date_Of_Score, data.Auth_No, data.GoodBad, data.SAccCode, data.BDay, data.DealerCode, data.EasyPay, data.Email, data.AUTOID, data.HasWhatsApp, [Last Account].ID_No AS Expr1
FROM            data INNER JOIN
                         [Last Account] ON data.ID_No = [Last Account].ID_No AND data.Acc = [Last Account].Expr1
WHERE      (data.Cell like '%" + Cell + "') AND (data.ID_No = '" + IDNo + "')";
            }
            else
            {
                ssql = @"SELECT        data.Acc, data.Name, data.Postal_Address, data.Arrears, data.FirstInst, data.LastInst, data.Dealer, data.Goods, data.Bank_Type, data.Bank_Branch, data.Bank_Acc_No, data.DODate, data.Inst, data.Acc_Total, data.Now_Due, 
                         data.CrCtrlr, data.[Full First Name], data.Surname, data.ID_No, data.Emp_No, data.Work_Address, data.Street_Address, data.Cell, data.Tel_Home, data.Tel_Work, data.Tel_Fax, data.Employer, data.Bureaux_Score, 
                         data.Date_Of_Score, data.Auth_No, data.GoodBad, data.SAccCode, data.BDay, data.DealerCode, data.EasyPay, data.Email, data.AUTOID, data.HasWhatsApp, [Last Account].ID_No AS Expr1
FROM            data INNER JOIN
                         [Last Account] ON data.ID_No = [Last Account].ID_No AND data.Acc = [Last Account].Expr1
WHERE      (data.Cell like '%" + Cell + "')";
            }


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            if(dt.Rows.Count == 0)
            {
                return "";
            }
            switch (Detail)
            {
                case "Name":
                    return dt.Rows[0][1].ToString();
                case "AccountNo":
                    return dt.Rows[0][0].ToString();
                case "FInstallment":
                    return dt.Rows[0][4].ToString();
                case "LInstallment":
                    return dt.Rows[0][5].ToString();
                case "Arrears":
                    return dt.Rows[0][3].ToString();
                case "AmountDue":
                    return dt.Rows[0][14].ToString();
                case "Installment":
                    return dt.Rows[0][12].ToString();
                case "AccountT":
                    return dt.Rows[0][13].ToString();
            }
            return "";
        }

        private async Task<string> GetLastMsg(string Cell)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            //if (Cell.StartsWith("27"))
            //{
            //    Cell = Cell.Substring(2, Cell.Length - 2);
            //}
            //if (Cell.StartsWith("0"))
            //{
            //    Cell = Cell.Substring(1, Cell.Length - 1);
            //}


            ssql = @"SELECT        MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSend, DateReceipt, DateDelivred, DateRead, InOut, SendBy, ToNumber AS Expr1
FROM            WhatsAppMsges
WHERE        (ToNumber = '"+ Cell +@"') AND (InOut = 'In')" +
"ORDER BY DateSend DESC";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            if (dt.Rows.Count == 0)
            {
                return "";
            }
            else
            {
                return dt.Rows[0][2].ToString();
            }
            
        }

        private async Task<DataTable> GetMsgesfromEvolve()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        WhatsAppMsges.*
FROM            WhatsAppMsges
WHERE        (Synced IS NULL)";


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
        private async void SendAccountDetails(string Cell, string IDNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        Name, Template
FROM            WhatsappTemplates
WHERE        (Name = 'AccountDetails')";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            string msg = dt.Rows[0][1].ToString();
            if(await GetClient(Cell, "AccountNo", IDNo) == "")
            {
                msg = "Account details not found Please reply Help to try again.";
            }
            msg = msg.Replace("%AccountNo%", await GetClient(Cell, "AccountNo", IDNo));
            msg = msg.Replace("%Client%", await GetClient(Cell, "Name", IDNo));
            msg = msg.Replace("%FInstallment%", await GetClient(Cell, "FInstallment", IDNo));
            msg = msg.Replace("%LInstallment%", await GetClient(Cell, "LInstallment", IDNo));
            msg = msg.Replace("%Arrears%", await GetClient(Cell, "Arrears", IDNo));
            msg = msg.Replace("%AmountDue%", await GetClient(Cell, "AmountDue", IDNo));
            msg = msg.Replace("%Installment%", await GetClient(Cell, "Installment", IDNo));
            msg = msg.Replace("%AccountT%", await GetClient(Cell, "AccountT", IDNo));
            _db.InsertRemoteSend(Cell, msg, "ChatBot", "", "text", "", "");
        }

    }
}
