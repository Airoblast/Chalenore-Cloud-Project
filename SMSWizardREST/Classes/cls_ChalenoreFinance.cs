using DataBase;
using System.Data.SqlClient;
using System.Data;
using Newtonsoft.Json;
using static SMSWizardREST.Model.Messages;
using SMSWizardREST.Model;
using System.Xml.Linq;
using System.Net;
using System.IO;
using System.Collections.Generic;
using System.Runtime;

namespace SMSWizardREST.Classes
{
    public class cls_ChalenoreFinance
    {
        public Task start(string body)
        {

            clsDatabase _clsDatabase = new clsDatabase();
            _clsDatabase.WriteToEventLog(body);
            if (body.Contains("messages"))
            {
                try
                {
                    var MyMsg = new WHReceiveMSG();
                    MyMsg = JsonConvert.DeserializeObject<WHReceiveMSG>(body);
                    int i = 0;
                    foreach (var Msg in MyMsg.messages)
                    {


                        //if (MyMsg.messages[i].from_me == true)
                        //{
                            CheckWhatsApp(MyMsg.messages[0].from, MyMsg.messages[0].chat_id);
                        //    try
                        //    {
                        //        if (MyMsg.messages[0].chat_id.Contains("@"))
                        //        {
                                    if (MyMsg.messages[0].type == "image")
                                    {
                            string Cell = "";
                            try
                            {
                                Cell = MyMsg.messages[0].chat_id.Substring(0, 11);
                               
                            }
                            catch
                            {

                            }
                            byte[] data;
                                        using (WebClient client = new WebClient())
                                        {
                                            data = client.DownloadData(MyMsg.messages[0].image.link);
                                        }
                                        string fileextention = MyMsg.messages[0].image.link;
                                        fileextention = fileextention.Substring(fileextention.Length - 10, 10);
                                        fileextention = fileextention.Substring(fileextention.IndexOf("."), fileextention.Length - fileextention.IndexOf("."));
                                        string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\images\chats\";
                                        if (!Directory.Exists(Savelocation))
                                            Directory.CreateDirectory(Savelocation);
                                        DateTime d = DateTime.Now;
                                        if (!Directory.Exists(Savelocation + d.Year.ToString()))
                                            Directory.CreateDirectory(Savelocation + d.Year.ToString());
                                        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                                            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                                        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                                            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                                        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day))
                                            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day);
                                        Savelocation = Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\";
                                        string url = "https://smswizard.challenorfinance.co.za/images/chats/" + d.Year.ToString() + @"/" + d.Month.ToString() + @"/" + d.Day + @"/";
                                        File.WriteAllBytes(Savelocation + MyMsg.messages[0].id + fileextention, data);
                                        string ConversationID = "";

                                        AddSendMsgtoDBGroup(MyMsg.messages[0].id, "image", Cell, ConversationID, MyMsg.messages[0].timestamp, "", "image", url + MyMsg.messages[0].id + fileextention, MyMsg.messages[0].chat_id, "", MyMsg.messages[0].from_name, MyMsg.messages[0].image.caption, MyMsg.messages[0].from_me.ToString(), "");
                                    }
                                    if (MyMsg.messages[0].type == "document")
                                    {
                            string Cell = "";
                            try
                            {
                                Cell = MyMsg.messages[0].chat_id.Substring(0, 11);

                            }
                            catch
                            {

                            }
                            byte[] data;
                                        using (WebClient client = new WebClient())
                                        {
                                            data = client.DownloadData(MyMsg.messages[0].document.link);
                                        }
                                        string fileextention = MyMsg.messages[0].document.link;
                                        fileextention = fileextention.Substring(fileextention.Length - 10, 10);
                                        fileextention = fileextention.Substring(fileextention.IndexOf("."), fileextention.Length - fileextention.IndexOf("."));
                                        string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\chats\";
                                        if (!Directory.Exists(Savelocation))
                                            Directory.CreateDirectory(Savelocation);
                                        DateTime d = DateTime.Now;
                                        if (!Directory.Exists(Savelocation + d.Year.ToString()))
                                            Directory.CreateDirectory(Savelocation + d.Year.ToString());
                                        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                                            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                                        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                                            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                                        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day))
                                            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day);
                                        Savelocation = Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\";
                                        string url = "https://smswizard.challenorfinance.co.za/documents/chats/" + d.Year.ToString() + @"/" + d.Month.ToString() + @"/" + d.Day + @"/";
                                        File.WriteAllBytesAsync(Savelocation + MyMsg.messages[0].id + fileextention, data);
                                        string ConversationID = "";

                                        AddSendMsgtoDBGroup(MyMsg.messages[0].id, "document", Cell, ConversationID, MyMsg.messages[0].timestamp, "", "document", url + MyMsg.messages[0].id + fileextention, MyMsg.messages[0].chat_id, MyMsg.messages[0].document.file_name, MyMsg.messages[0].from_name, MyMsg.messages[0].document.caption, MyMsg.messages[0].from_me.ToString(), "");
                                        //CreatePDFThumbnail(Savelocation + MyMsg.messages[0].document.file_name, MyMsg.messages[0].id, Savelocation);
                                    }
                                    if (MyMsg.messages[0].type == "text")
                                    {
                                        string Cell = "";
                                        string ConversationID = "";
                                        try
                                        {
                                            Cell = MyMsg.messages[0].chat_id.Substring(0, 11);
                                            ConversationID = "";
                                        }
                                        catch
                                        {

                                        }
                            
                            
                                        try
                                        {
                                            if (MyMsg.messages[0].context.quoted_content.body != null)
                                            {
                                                AddSendMsgtoDBGroup(MyMsg.messages[0].id, MyMsg.messages[0].text.body, Cell, ConversationID, MyMsg.messages[0].timestamp, "", "text", "", MyMsg.messages[0].chat_id, "", MyMsg.messages[0].from_name, "", MyMsg.messages[0].from_me.ToString(), MyMsg.messages[0].context.quoted_content.body);
                                            }
                                            else
                                            {
                                                AddSendMsgtoDBGroup(MyMsg.messages[0].id, MyMsg.messages[0].text.body, Cell, ConversationID, MyMsg.messages[0].timestamp, "", "text", "", MyMsg.messages[0].chat_id, "", MyMsg.messages[0].from_name, "", MyMsg.messages[0].from_me.ToString(), "");
                                            }
                                        }
                                        catch
                                        {
                                            AddSendMsgtoDBGroup(MyMsg.messages[0].id, MyMsg.messages[0].text.body, Cell, ConversationID, MyMsg.messages[0].timestamp, "", "text", "", MyMsg.messages[0].chat_id, "", MyMsg.messages[0].from_name, "", MyMsg.messages[0].from_me.ToString(), "");
                                        }



                        //            }
                        //        }
                           
                        //    }
                        //    catch
                        //    {

                        //    }
                           
                        //}
                        //else
                        //{
                        //    CheckWhatsApp(MyMsg.messages[i].from, MyMsg.messages[i].chat_id);


                        //    if (MyMsg.messages[i].type == "image")
                        //    {
                        //        byte[] data;
                        //        using (WebClient client = new WebClient())
                        //        {
                        //            data = client.DownloadData(MyMsg.messages[i].image.link);
                        //        }
                        //        string fileextention = MyMsg.messages[i].image.link;
                        //        fileextention = fileextention.Substring(fileextention.Length - 10, 10);
                        //        fileextention = fileextention.Substring(fileextention.IndexOf("."), fileextention.Length - fileextention.IndexOf("."));
                        //        string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\images\chats\";
                        //        DateTime d = DateTime.Now;
                        //        if (!Directory.Exists(Savelocation + d.Year.ToString()))
                        //            Directory.CreateDirectory(Savelocation + d.Year.ToString());
                        //        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                        //            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                        //        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                        //            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                        //        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day))
                        //            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day);
                        //        Savelocation = Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\";
                        //        string url = "https://smswizard.challenorfinance.co.za/images/chats/" + d.Year.ToString() + @"/" + d.Month.ToString() + @"/" + d.Day + @"/";
                        //        File.WriteAllBytes(Savelocation + MyMsg.messages[i].id + fileextention, data);
                        //        AddSendMsgtoDB(MyMsg.messages[i].id, "image", MyMsg.messages[i].from, "", MyMsg.messages[i].timestamp, "", "image", url + MyMsg.messages[i].id + fileextention, "");
                        //    }
                        //    if (MyMsg.messages[i].type == "document")
                        //    {
                        //        byte[] data;
                        //        using (WebClient client = new WebClient())
                        //        {
                        //            data = client.DownloadData(MyMsg.messages[i].document.link);
                        //        }
                        //        string fileextention = MyMsg.messages[i].document.link;
                        //        fileextention = fileextention.Substring(fileextention.Length - 10, 10);
                        //        fileextention = fileextention.Substring(fileextention.IndexOf("."), fileextention.Length - fileextention.IndexOf("."));
                        //        string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\documents\chats\";
                        //        DateTime d = DateTime.Now;
                        //        if (!Directory.Exists(Savelocation + d.Year.ToString()))
                        //            Directory.CreateDirectory(Savelocation + d.Year.ToString());
                        //        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                        //            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                        //        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                        //            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                        //        if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day))
                        //            Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day);
                        //        Savelocation = Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\";
                        //        string url = "https://smswizard.challenorfinance.co.za/documents/chats/" + d.Year.ToString() + @"/" + d.Month.ToString() + @"/" + d.Day + @"/";
                        //        File.WriteAllBytes(Savelocation + MyMsg.messages[i].id + fileextention, data);
                        //        AddSendMsgtoDB(MyMsg.messages[i].id, "document", MyMsg.messages[i].from, "", MyMsg.messages[i].timestamp, "", "document", url + MyMsg.messages[i].id + fileextention, "");

                        //    }
                        //    if (MyMsg.messages[i].type == "text")
                        //    {
                        //        try
                        //        {
                        //            if (MyMsg.messages[i].context.quoted_content.body != null)
                        //            {
                        //                AddSendMsgtoDB(MyMsg.messages[i].id, MyMsg.messages[i].text.body, MyMsg.messages[i].from, "", MyMsg.messages[i].timestamp, "", "text", "", MyMsg.messages[i].context.quoted_content.body);
                        //            }
                        //            else
                        //            {
                        //                AddSendMsgtoDB(MyMsg.messages[i].id, MyMsg.messages[i].text.body, MyMsg.messages[i].from, "", MyMsg.messages[i].timestamp, "", "text", "", "");
                        //            }
                        //        }
                        //        catch
                        //        {
                        //            AddSendMsgtoDBGroup
                        //            AddSendMsgtoDB(MyMsg.messages[i].id, MyMsg.messages[i].text.body, MyMsg.messages[i].from, "", MyMsg.messages[i].timestamp, "", "text", "", "");
                        //        }


                        //    }

                        }
                        i++;
                    }

                }
                catch (Exception ex)
                {
                    _clsDatabase.WriteToEventLog(ex.Message);
                }

            }
            if (body.Contains("statuses"))
            {
                try
                {
                    var MyMsg = new WHStatusUpdate();
                    MyMsg = JsonConvert.DeserializeObject<WHStatusUpdate>(body);
                    AddStatusUpdateDB(MyMsg.statuses[0].id, MyMsg.statuses[0].code.ToString(), MyMsg.statuses[0].status, MyMsg.statuses[0].recipient_id, Convert.ToDouble(MyMsg.statuses[0].timestamp));
                }
                catch (Exception ex)
                {
                    _clsDatabase.WriteToEventLog(ex.Message);
                }

            }

            if (body.Contains("{\"groups\""))
            {
                try
                {
                    var MyMsg = new WHGroups();
                    MyMsg = JsonConvert.DeserializeObject<WHGroups>(body);
                    AddGroup(MyMsg.groups[0]);
                    AddParticipant(MyMsg.groups[0].id, MyMsg.groups[0].participants[0].id);
                    UpdateParticipant(MyMsg.groups[0].id, MyMsg.groups[0].participants[0].id, MyMsg.groups[0].participants[0].rank);
                }
                catch (Exception ex)
                {
                    _clsDatabase.WriteToEventLog(ex.Message);
                }
            }

            if (body.Contains("{\"groups_updates\""))
            {
                try
                {
                    var MyMsg = new WHGroup_Update();
                    MyMsg = JsonConvert.DeserializeObject<WHGroup_Update>(body);
                    UpdateGroup(MyMsg.groups_updates[0].after_update);
                    foreach (var item in MyMsg.groups_updates[0].after_update.participants)
                    {
                        UpdateParticipant(MyMsg.groups_updates[0].after_update.id, item.id, item.rank);
                    }
                }
                catch (Exception ex)
                {
                    _clsDatabase.WriteToEventLog(ex.Message);
                }
            }

            if (body.Contains("{\"groups_participants\""))
            {
                try
                {
                    var MyMsg = new WHGroupsParticipants();
                    MyMsg = JsonConvert.DeserializeObject<WHGroupsParticipants>(body);
                    if (MyMsg.groups_participants[0].action == "remove")
                    {
                        foreach (var participants in MyMsg.groups_participants[0].participants)
                        {
                            RemoveParticipant(MyMsg.groups_participants[0].group_id, participants);
                        }
                    }
                    if (MyMsg.groups_participants[0].action == "add")
                    {
                        foreach (var participants in MyMsg.groups_participants[0].participants)
                        {
                            AddParticipant(MyMsg.groups_participants[0].group_id, participants);
                        }
                    }
                    if (MyMsg.groups_participants[0].action == "promote")
                    {
                        foreach (var participants in MyMsg.groups_participants[0].participants)
                        {
                            UpdateParticipant(MyMsg.groups_participants[0].group_id, participants, "admin");
                        }
                    }
                    if (MyMsg.groups_participants[0].action == "demote")
                    {
                        foreach (var participants in MyMsg.groups_participants[0].participants)
                        {
                            UpdateParticipant(MyMsg.groups_participants[0].group_id, participants, "member");
                        }
                    }

                }
                catch (Exception ex)
                {
                    _clsDatabase.WriteToEventLog(ex.Message);
                }
            }

            //_clsDatabase.WriteToEventLog("Challenore Fianance Task Completed");
            return Task.CompletedTask;


        }

        public async Task<string> getConversationActive(string ConversationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT        MessageID, ConversationID, DateSend, SendBy, DATEDIFF(minute, DateSend, GetDate()) as Minlast
FROM            LastSendMsgesInConversation
WHERE (ConversationID = '" + ConversationID + "')";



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
                return "No";
            }
            if (Convert.ToInt16(dt.Rows[0][4].ToString()) <= 500)
            {
                return "Yes";
            }

            return "No";
        }

        public async Task UpdateClient()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        data.Name, data.Acc, case when substring(data.Tel_Home, 0, 1) = 0 then  '27' + Substring(data.Tel_Home, 2, 10) else '27' + data.Tel_Home end AS Cell,
case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell2
into #Details
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No

						 
SELECT        Conversations.ConversationID, Conversations.ToCell, Conversations.Status, CASE WHEN #Details.Name IS NULL THEN #Details2.Name ELSE #Details.Name END AS ClientName, CASE WHEN #Details.Acc IS NULL 
                         THEN #Details2.Acc ELSE #Details.Acc END AS ClientAcc
FROM            Conversations LEFT OUTER JOIN
                         [#Details] ON [#Details].Cell = CAST(Conversations.ToCell AS varchar) LEFT OUTER JOIN
                         [#Details] AS [#Details2] ON [#Details2].Cell2 = CAST(Conversations.ToCell AS varchar)
WHERE        (Conversations.ClientName IS NULL) AND (NOT (CASE WHEN #Details.Name IS NULL THEN #Details2.Name ELSE #Details.Name END IS NULL))
						
						 
drop table #Details
                         ";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            foreach (DataRow dr in dt.Rows)
            {
                UpdateConversationClientDetails(dr[0].ToString(), dr[3].ToString(), dr[4].ToString());
            }
        }

        private void UpdateConversationClientDetails(string conversationId, string ClientName, string ClientAcc)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       Conversations
SET                ClientName = @Name, ClientAcc = @Acc
WHERE        (ConversationID = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = conversationId;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = ClientName;
                cmd.Parameters.Add("@Acc", SqlDbType.NVarChar).Value = ClientAcc;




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
        private async Task CheckWhatsApp(string Cell, string ID)
        {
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
                AddNoToDB(Cell, "true", ID);


                //if (await CheckAPIWhatsApp(Cell))
                //{ return true; }
                //else { return false; }
            }


        }

        public async Task<string> CheckNextEntryID()
        {
           
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        MAX(entry_id) AS entry_id
FROM            Web_Dealers";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            int i = Convert.ToInt32(dt.Rows[0][0].ToString());
            i++;
            return i.ToString();


        }
        public async Task<string> CheckNextWebDealerID()
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        MAX(entry_id) AS entry_id
FROM            Web_Dealers";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            int i = Convert.ToInt32(dt.Rows[0][0].ToString());
            i++;
            return i.ToString();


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


        public async Task MarkRead(string ConversationID, string Username)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        TeamID, UserID
into #r1
FROM            TeamAccess
where (TeamAccess.UserID = '" + Username + @"');

insert into ConversationRead
SELECT        TeamAccess.UserID, WhatsAppMsges.WhatsAppID, GETDATE() AS ReadDate
FROM            TeamAccess INNER JOIN
                         Teams ON TeamAccess.TeamID = Teams.TeamID INNER JOIN
                         WhatsAppMsges_Meta as  WhatsAppMsges INNER JOIN
                         Conversations ON WhatsAppMsges.Conversation = Conversations.ConversationID INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Teams.TeamID = ConversationLink.TeamUserLink LEFT OUTER JOIN
                         ConversationRead ON TeamAccess.UserID = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID inner join
						 #r1 On TeamAccess.TeamID = #r1.TeamID
WHERE(ConversationRead.ReadDate IS NULL) AND (TeamAccess.UserID <> 'Debbie' AND TeamAccess.UserID <> 'Vera' AND TeamAccess.UserID <> 'Zandi') AND(Conversations.ConversationID = '" + ConversationID + @"');

drop table #r1;

insert into ConversationRead
SELECT        PWords.PName, WhatsAppMsges.WhatsAppID, GETDATE() AS ReadDate
FROM            ConversationLink INNER JOIN
                         Conversations ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords ON ConversationLink.TeamUserLink = PWords.PName LEFT OUTER JOIN
                         WhatsAppMsges_Meta as  WhatsAppMsges ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (ConversationRead.ReadDate IS NULL) AND (PWords.PName = '" + Username + "') AND (Conversations.ConversationID = '" + ConversationID + @"')";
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

        public async Task MarkReadUser(string ConversationID, string Username)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
insert into ConversationRead
SELECT        PWords.PName, WhatsAppMsges.WhatsAppID, GETDATE() AS ReadDate
FROM            ConversationLink INNER JOIN
                         Conversations ON ConversationLink.ConversationID = Conversations.ConversationID INNER JOIN
                         PWords ON ConversationLink.TeamUserLink = PWords.PName LEFT OUTER JOIN
                         WhatsAppMsges_Meta as  WhatsAppMsges ON Conversations.ConversationID = WhatsAppMsges.Conversation LEFT OUTER JOIN
                         ConversationRead ON ConversationLink.TeamUserLink = ConversationRead.UserID AND WhatsAppMsges.WhatsAppID = ConversationRead.WhatsAppID
WHERE        (ConversationRead.ReadDate IS NULL) AND (PWords.PName = '" + Username + "') AND (Conversations.ConversationID = '" + ConversationID + @"')";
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

        public async Task MarkPcRead(string CellID, string Username)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"insert into PConversationRead
SELECT        '" + Username + @"' AS Username, WhatsAppMsges.WhatsAppID, GETDATE() AS ReadDate
FROM            WhatsAppMsges LEFT OUTER JOIN
                         PConversationRead ON WhatsAppMsges.WhatsAppID = PConversationRead.WhatsAppID
WHERE        (PConversationRead.ReadDate IS NULL) AND (WhatsAppMsges.ToNumber = '" + CellID + "') AND (WhatsAppMsges.Pc = 'Yes')";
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

        private void AddSendMsgtoDB(string WhatsAppID, string Msg, string Cell, string Conversation, double DateSend, string SendBy, string msgType, string FileName, string QuotedMsg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (QuotedMsg != "")
            {
                ssql =
                @"INSERT INTO WhatsAppMsges
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSend, InOut, SendBy, msgType, FileName, QuotedMsg)
VALUES        (@MsgID,@WhatsappID,@Msg,@To,@Conversation,@DateSend, 'IN',@SendBy,@msgType,@FileName, @QuotedMsg)";
            }
            else
            {
                ssql =
                @"INSERT INTO WhatsAppMsges
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSend, InOut, SendBy, msgType, FileName)
VALUES        (@MsgID,@WhatsappID,@Msg,@To,@Conversation,@DateSend, 'IN',@SendBy,@msgType,@FileName)";
            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNoCF("WhatsApp", "WM", 6);
                cmd.Parameters.Add("@MsgID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = Msg;
                cmd.Parameters.Add("@To", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Conversation", SqlDbType.NVarChar).Value = Conversation;
                DateTime _sendDate = _db.UnixTimeStampToDateTime(DateSend);
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                if (QuotedMsg != "")
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = QuotedMsg;
                }
                else
                {

                }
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

        private void AddSendMsgtoDBGroup(string WhatsAppID, string Msg, string Cell, string Conversation, double DateSend, string SendBy, string msgType, string FileName, string Chat_id, string File_Name, string From_Name, string Captune, string From_me, string QuotedMsg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = @"INSERT INTO WhatsAppMsges
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSend, InOut, SendBy, msgType, FileName, Chat_ID, File_Name, From_Name";
            if (QuotedMsg != null && QuotedMsg != "")
            {
                ssql = ssql + ", QuotedMsg";
            }
            if (Captune != null)
            {
                ssql = ssql + ", Captune";
            }
            ssql = ssql + ")\n";
            ssql = ssql + "VALUES(@MsgID, @WhatsappID, @Msg, @To, @Conversation, @DateSend, @InOut, @SendBy, @msgType, @FileName, @Chat_id, @File_Name, @From_Name";

            if (QuotedMsg != null && QuotedMsg != "")
            {
                ssql = ssql + ", @QuotedMsg";
            }
            if (Captune != null)
            {
                ssql = ssql + ", @Captune";
            }
            ssql = ssql + ")";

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
                DateTime _sendDate = _db.UnixTimeStampToDateTime(DateSend);
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                cmd.Parameters.Add("@Chat_id", SqlDbType.NVarChar).Value = Chat_id;
                cmd.Parameters.Add("@File_Name", SqlDbType.NVarChar).Value = File_Name;
                if (From_me == "True")
                {
                    cmd.Parameters.Add("@InOut", SqlDbType.NVarChar).Value = "OUT";
                }
                else
                {
                    cmd.Parameters.Add("@InOut", SqlDbType.NVarChar).Value = "IN";
                }
                if (From_Name != null)
                {
                    cmd.Parameters.Add("@From_Name", SqlDbType.NVarChar).Value = From_Name;
                }
                else
                {
                    cmd.Parameters.Add("@From_Name", SqlDbType.NVarChar).Value = cls_Global.Settings.Name;
                }
                if (QuotedMsg != "")
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = QuotedMsg;
                }
                else
                {

                }
                try
                {
                    if (Captune != null)
                    {
                        cmd.Parameters.Add("@Captune", SqlDbType.NVarChar).Value = Captune;
                    }

                }
                catch
                {
                    cmd.Parameters.Add("@Captune", SqlDbType.NVarChar).Value = null;
                }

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

        public async Task PostNewUserToConversation(string UserName, string conversationID, string User)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO WhatsAppMsges
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSend, InOut, SendBy, Synced, NewUser, msgType)
VALUES        (@MsgID,@WhatsAppID,@Message,0,@Conversation, GETDATE(), 'NewUser',@User, GETDATE(), 'True', 'text')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                string MsgID = _db.Get_NextNo("WhatsApp", "WM", 6);
                cmd.Parameters.Add("@MsgID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@WhatsAppID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@Message", SqlDbType.NVarChar).Value = UserName + " Was Added to the conversation";
                cmd.Parameters.Add("@Conversation", SqlDbType.NVarChar).Value = conversationID;
                cmd.Parameters.Add("@User", SqlDbType.NVarChar).Value = User;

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

        public async Task PostTransferConversation( string conversationID , string Team, string User)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO WhatsAppMsges_Meta
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSendReceipt, InOut, SendBy, Synced, NewUser, msgType, PcDone)
VALUES        (@MsgID,@WhatsAppID,@Message, 0,@Conversation, GETDATE(), 'NewUser',@User, GETDATE(), 'True', 'text', 0)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                string MsgID = _db.Get_NextNo("WhatsApp", "WM", 6);
                cmd.Parameters.Add("@MsgID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@WhatsAppID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@Message", SqlDbType.NVarChar).Value = " Conversation was transferred to " + Team;
                cmd.Parameters.Add("@Conversation", SqlDbType.NVarChar).Value = conversationID;
                cmd.Parameters.Add("@User", SqlDbType.NVarChar).Value = User;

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

        private void AddStatusUpdateDB(string WhatsAppID, string Code, string Status, string RecipID, double DateSend)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO WhatsAppStatus
                         (ID, code, status, recipient_id, timestamp)
VALUES        (@WAId,@Code,@Status,@RecipID,@DateSend)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@WAId", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@Code", SqlDbType.NVarChar).Value = Code;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = Status;
                cmd.Parameters.Add("@RecipID", SqlDbType.NVarChar).Value = RecipID;
                DateTime _sendDate = _db.UnixTimeStampToDateTime(DateSend);
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;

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

        public void UpdateAccGuid()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       data
SET                AccGuid = NEWID()
WHERE        (AccGuid IS NULL)";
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


        public bool CheckTeamAdmin(string UserName, string conversationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT DISTINCT PWords.PName, ConversationLink.ConversationID, Teams.TeamID
FROM            ConversationLink INNER JOIN
                         Teams ON ConversationLink.TeamUserLink = Teams.TeamID INNER JOIN
                         TeamManages ON Teams.TeamID = TeamManages.TeamID INNER JOIN
                         PWords ON TeamManages.UserID = PWords.PName
WHERE        (PWords.PName = '" + UserName + "') AND (ConversationLink.ConversationID = '" + conversationID + @"')


";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if (dt.Rows.Count > 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public bool CheckBatchStatement(string BatchNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        BatchNo, Template
FROM            BatchHeader
WHERE        (BatchNo = @BatchNo) AND (Template = 'Statements')


";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@BatchNO", SqlDbType.NVarChar).Value = BatchNo;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if (dt.Rows.Count > 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public async Task<string> GetClient(string Cell, string Detail, string IDNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (Cell.StartsWith("27"))
            {
                Cell = Cell.Substring(2, Cell.Length - 2);
            }
            if (Cell.StartsWith("0"))
            {
                Cell = Cell.Substring(1, Cell.Length - 1);
            }


            ssql = @"SELECT        data.Acc, data.Name, data.Postal_Address, data.Arrears, data.FirstInst, data.LastInst, data.Dealer, data.Goods, data.Bank_Type, data.Bank_Branch, data.Bank_Acc_No, data.DODate, data.Inst, data.Acc_Total, data.Now_Due, 
                         data.CrCtrlr, data.[Full First Name], data.Surname, data.ID_No, data.Emp_No, data.Work_Address, data.Street_Address, data.Cell, data.Tel_Home, data.Tel_Work, data.Tel_Fax, data.Employer, data.Bureaux_Score, 
                         data.Date_Of_Score, data.Auth_No, data.GoodBad, data.SAccCode, data.BDay, data.DealerCode, data.EasyPay, data.Email, data.AUTOID, data.HasWhatsApp, [Last Account].ID_No AS Expr1
FROM            data WITH (NOLOCK) INNER JOIN
                         [Last Account] ON data.ID_No = [Last Account].ID_No AND data.Acc = [Last Account].Expr1
WHERE      (data.Cell like '%" + Cell + "')";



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

        public async Task<DataRow> GetDealerEmail(string Name)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
           


            ssql = @"SELECT        Name, Subject, Msg
FROM            EmailTemplates
WHERE        (Name = '"+ Name +"')";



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
                return null;
            }
            
            return dt.Rows[0];
        }

        public List<MessagePut> DeleteUsersfromTeam(string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"DELETE FROM TeamAccess
WHERE        (TeamID = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = TeamID;




                try
                {
                    cmd.ExecuteNonQuery();
                    List<MessagePut> _MessagePut = new List<MessagePut>();
                    MessagePut _msg = new MessagePut();
                    _msg.success = true;
                    _MessagePut.Add(_msg);
                    return _MessagePut;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    List<MessagePut> _MessagePut = new List<MessagePut>();
                    MessagePut _msg = new MessagePut();
                    _msg.success = false;
                    _MessagePut.Add(_msg);
                    return _MessagePut;
                }

            }
        }

        public bool UpdateConversatioNotifications(string UserName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Notification
                         (UserID, ConversationID, NotificationSend)
SELECT DISTINCT TeamAccess.UserID, Conversations.ConversationID, GETDATE() AS Expr1
FROM            TeamAccess INNER JOIN
                         Teams ON TeamAccess.TeamID = Teams.TeamID INNER JOIN
                         Conversations INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Teams.TeamID = ConversationLink.TeamUserLink LEFT OUTER JOIN
                         Notification ON TeamAccess.UserID = Notification.UserID AND Conversations.ConversationID = Notification.ConversationID
WHERE        (Notification.NotificationSend IS NULL) AND (TeamAccess.UserID = '" + UserName + @"') AND (Conversations.Status = 'Open')

INSERT INTO Notification
                         (UserID, ConversationID, NotificationSend)
SELECT        ConversationLink.TeamUserLink, Conversations.ConversationID, GETDATE() AS Expr1
FROM            PWords INNER JOIN
                         Notification ON PWords.PName = Notification.UserID RIGHT OUTER JOIN
                         Conversations INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID ON Notification.UserID = ConversationLink.TeamUserLink AND Notification.ConversationID = Conversations.ConversationID
WHERE        (Conversations.Status = 'Open') AND (ConversationLink.TeamUserLink = '" + UserName + @"') AND  (Notification.NotificationSend IS NULL)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;




                try
                {
                    cmd.ExecuteNonQuery();
                    return true;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;
                }

            }
        }

        public bool UpdateNonConversatioNotifications(string Username, string Cell)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"Select * 
into #Notification
from Notification
Where UserID = '"+ Username +@"'

INSERT INTO Notification                       
(WhatsAppID, NotificationSend, UserID)
SELECT        WhatsAppMsges.WhatsAppID, GETDATE() AS Expr2, '"+ Username +@"'
FROM            WhatsAppMsges LEFT OUTER JOIN
#Notification AS Notification_1 ON WhatsAppMsges.WhatsAppID = Notification_1.WhatsAppID
WHERE        (Notification_1.WhatsAppID IS NULL) AND (WhatsAppMsges.ToNumber = @Cell)

drop table #Notification";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cell;
                cmd.CommandText = ssql;




                try
                {
                    cmd.ExecuteNonQuery();
                    return true;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;
                }

            }
        }

        public bool AddEmailDealer(string Subject, string Msg, string Email)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSendEmail
                         (Subject, msg, Email)
VALUES        (@Subject,@Msg, @Email)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Subject", SqlDbType.NVarChar).Value = Subject;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = Msg;
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar).Value = Email;




                try
                {
                    cmd.ExecuteNonQuery();

                    return true;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;
                }

            }
        }

        public bool UpdateAuthNo(string ApplicationID, string Authno)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       ApplicationDetails
SET                 Authno = @AuthNo, AuthGen = GETDATE()
WHERE        (ApplicationID = @ApplicationID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@AuthNo", SqlDbType.NVarChar).Value = Authno;
                cmd.Parameters.Add("@ApplicationID", SqlDbType.NVarChar).Value = ApplicationID;




                try
                {
                    cmd.ExecuteNonQuery();

                    return true;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;
                }

            }
        }

        public bool SendAuthNo(string AuthNo,string CellNo)
        {
            if (CellNo.StartsWith("27"))
            {

            }
            else
            {

                if (CellNo.StartsWith("0"))
                {
                    CellNo = CellNo.Substring(1, 9);
                }
                CellNo = "27" + CellNo;
            }
            
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSend
                         (Cell, Msg, EMS, SendBy, SendAsSMS, Type)
VALUES        (@Cell,@Msg, 0, 'Authentication', 'True', 'text')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = CellNo;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = "Authentication ID: " + AuthNo;




                try
                {
                    cmd.ExecuteNonQuery();

                    return true;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;
                }

            }
        }
        public bool SendAuthNoSMS(string AuthNo, string CellNo)
        {
            if (CellNo.StartsWith("27"))
            {

            }
            else
            {

                if (CellNo.StartsWith("0"))
                {
                    CellNo = CellNo.Substring(1, 9);
                }
                CellNo = "27" + CellNo;
            }

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSend
                         (Cell, Msg, EMS, SendBy, SendAsSMS, Type)
VALUES        (@Cell,@Msg, 0, 'Authentication', 'True', 'text')";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = CellNo;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = "Authentication ID: " + AuthNo;




                try
                {
                    cmd.ExecuteNonQuery();

                    return true;
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;
                }

            }
        }

        public async Task<DataTable> getTableNames(string TableName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
           


            ssql = @"SELECT COLUMN_NAME 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE 
 TABLE_NAME = '"+ TableName +"' AND (COLUMN_NAME <> 'Authno') AND (COLUMN_NAME <> 'AuthGen')";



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

        private void AddGroup(WHGroup _group)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Groups
                         (id, name, type, timestamp, Deleted)
VALUES        (@ID,@Name,@Type,@timeStamp, 'false')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _group.id;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _group.name;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _group.type;
                cmd.Parameters.Add("@timeStamp", SqlDbType.DateTime).Value = _db.UnixTimeStampToDateTime(_group.timestamp);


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

        private async void UpdateGroup(WHAfterUpdate _group)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            ssql =
               @"UPDATE       Groups
SET                name = @Name, type = @Type, timestamp = @timeStamp, Deleted = 'false', not_spam = @not_spam";

            if (_group.chat_pic_full != null)
            {
                ssql = ssql + @", Avatar = @Avatar";
            }
            if (_group.announcements != null)
            {
                ssql = ssql + @", announcements = 'true'";
            }
            else
            {
                ssql = ssql + @", announcements = 'false'";
            }
            ssql = ssql + @" WHERE        (id = @ID)";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _group.id;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _group.name;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _group.type;
                cmd.Parameters.Add("@not_spam", SqlDbType.NVarChar).Value = _group.not_spam;
                cmd.Parameters.Add("@timeStamp", SqlDbType.DateTime).Value = _db.UnixTimeStampToDateTime(_group.timestamp);
                if (_group.chat_pic_full != null)
                {
                    cmd.Parameters.Add("@Avatar", SqlDbType.NVarChar).Value = @"https://smswizard.challenorfinance.co.za/images/groups/" + _group.id + ".jpg";
                    await DownloadImageAsync(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\images\Groups\", _group.id, new Uri(_group.chat_pic_full));

                }
                else
                {
                    cmd.Parameters.Add("@Avatar", SqlDbType.NVarChar).Value = @"https://smswizard.challenorfinance.co.za/images/groups/noicon.webp";
                }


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

        private async void RemoveParticipant(string GroupID, string UserID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
           @"DELETE FROM GroupParticipants
WHERE        (GroupID = @GroupID) AND (id = @ID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = UserID;
                cmd.Parameters.Add("@GroupID", SqlDbType.NVarChar).Value = GroupID;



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
        private async void AddParticipant(string GroupID, string UserID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
           @"INSERT INTO GroupParticipants
                         (GroupID, id, rank)
VALUES        (@GroupID,@UserID, 'member')";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@UserID", SqlDbType.NVarChar).Value = UserID;
                cmd.Parameters.Add("@GroupID", SqlDbType.NVarChar).Value = GroupID;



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

        private async void UpdateParticipant(string GroupID, string UserID, string Rank)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
           @"UPDATE       GroupParticipants
SET                rank = @Rank
WHERE        (GroupID = @GroupID) AND (id = @UserID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@UserID", SqlDbType.NVarChar).Value = UserID;
                cmd.Parameters.Add("@GroupID", SqlDbType.NVarChar).Value = GroupID;
                cmd.Parameters.Add("@Rank", SqlDbType.NVarChar).Value = Rank;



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


        private async Task DownloadImageAsync(string directoryPath, string fileName, Uri uri)
        {
            using var httpClient = new HttpClient();

            // Get the file extension
            var uriWithoutQuery = uri.GetLeftPart(UriPartial.Path);
            var fileExtension = Path.GetExtension(uriWithoutQuery);

            // Create file path and ensure directory exists
            var path = Path.Combine(directoryPath, $"{fileName}{fileExtension}");
            Directory.CreateDirectory(directoryPath);

            // Download the image and write to the file
            var imageBytes = await httpClient.GetByteArrayAsync(uri);
            await File.WriteAllBytesAsync(path, imageBytes);
        }

        public async Task MarkReadGroup(string GroupID, string Username)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
SELECT        UserID, WhatsAppID
into #read
FROM            GroupRead
WHERE        (UserID = '" + Username + @"')

insert into GroupRead
SELECT        '" + Username + @"' as UserID, WhatsAppMsges.WhatsAppID, GETDATE() AS ReadDate
FROM            Groups INNER JOIN
                         WhatsAppMsges ON Groups.id = WhatsAppMsges.Chat_ID LEFT OUTER JOIN
                         GroupRead ON WhatsAppMsges.WhatsAppID = GroupRead.WhatsAppID LEFT OUTER JOIN
						 #read ON GroupRead.UserID = #read.UserID AND GroupRead.WhatsAppID = #read.WhatsAppID
						 Where GroupRead.WhatsAppID is null AND (Groups.id = '" + GroupID + @"')

						 drop table #read";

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


        public string GetLogo()
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT  * From Settings";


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

                return dt.Rows[0][7].ToString();


            }

            return "";
        }


    }
}
