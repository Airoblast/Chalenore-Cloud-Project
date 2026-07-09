using DataBase;
using Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using SMSWizardREST.MetaWhatsapp.Models;
using System.Data;
using System.Net;
using static SMSWizardREST.Model.Messages;

namespace SMSWizardREST.Classes
{
    public class cls_ChalenoreFinanaceMeta
    {

        public async Task start(string body)
        {
           // CleanupOrphanedTriggers();
            clsDatabase _clsDatabase = new clsDatabase();

            if (body.Contains("\"messages\":"))
            {
                var MyMsg = new MetaMessage();
                MyMsg = JsonConvert.DeserializeObject<MetaMessage>(body);
                if (MyMsg.entry[0].changes[0].value.messages[0].type == "image")
                {
                    string ConversationID = "";
                    string Cell = "";
                    string fileextention = ".jpg";
                    try
                    {
                        Cell = MyMsg.entry[0].changes[0].value.contacts[0].wa_id;

                    }
                    catch
                    {

                    }
                    byte[] data;

                    string mediaId = MyMsg.entry[0].changes[0].value.messages[0].image.id; // Replace with actual media ID from webhook
                    string accessToken = "EAAKC1DdADhcBO6W3QlGOgsmn7tMY4wzx1Dv2scQLqzOESZAmL6zbZAWeGq2AdGoBWwZBtINBGgG7q1xTGZB13pCgXDyAU8c7rZAbPVwo95sU11L0BlVOkZCCZCD3j01dPi42eUZBTNyZAZBBpVhq1XYIqFOqmBhAFPRyZAEZCRsJVBmWpoZCmVJKPMuabyiYJOHQGfFkqwZC7FZAAZDZD"; // Replace with your API access token

                    using (HttpClient client = new HttpClient())
                    {
                        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

                        // Step 1: Get the media URL
                        HttpResponseMessage mediaResponse = await client.GetAsync($"https://graph.facebook.com/v22.0/{mediaId}/");
                        string mediaJson = await mediaResponse.Content.ReadAsStringAsync();
                        dynamic mediaData = Newtonsoft.Json.JsonConvert.DeserializeObject(mediaJson);
                        string mediaUrl = mediaData.url;

                        // Step 2: Download the image
                        HttpResponseMessage imageResponse = await client.GetAsync(mediaUrl);
                        byte[] imageBytes = await imageResponse.Content.ReadAsByteArrayAsync();

                        // Save the image locally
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
                        File.WriteAllBytes(Savelocation + mediaId + fileextention, imageBytes);
                        // File.WriteAllBytes("downloaded_image.jpg", imageBytes);
                        string msg = "";
                        try
                        {
                            msg = MyMsg.entry[0].changes[0].value.messages[0].image.caption;
                            if (msg == null) {
                                msg = "";
                            }
                        }
                        catch
                        {

                        }
                       await AddImageMsgToDB(MyMsg.entry[0].changes[0].value.messages[0].id, msg, Cell, ConversationID, MyMsg.entry[0].changes[0].value.messages[0].timestamp, "", "image", url + mediaId + fileextention,"", "");
                        AddNoToDB(Cell, "true", Cell);
                     //   await AddTextMessage(MyMsg.entry[0].changes[0].value.messages[0].id, MyMsg.entry[0].changes[0].value.messages[0].text.body, Cell, ConversationID, MyMsg.entry[0].changes[0].value.messages[0].timestamp, "", MyMsg.entry[0].changes[0].value.messages[0].type, "");
                        Console.WriteLine("Image downloaded successfully!");
                    }
                  
                }
                if (MyMsg.entry[0].changes[0].value.messages[0].type == "document")
                {
                    string ConversationID = "";
                    string Cell = "";
                    string filename = MyMsg.entry[0].changes[0].value.messages[0].document.filename;
                    try
                    {
                        Cell = MyMsg.entry[0].changes[0].value.contacts[0].wa_id;

                    }
                    catch
                    {

                    }
                    byte[] data;

                    string mediaId = MyMsg.entry[0].changes[0].value.messages[0].document.id; // Replace with actual media ID from webhook
                    string accessToken = "EAAKC1DdADhcBO6W3QlGOgsmn7tMY4wzx1Dv2scQLqzOESZAmL6zbZAWeGq2AdGoBWwZBtINBGgG7q1xTGZB13pCgXDyAU8c7rZAbPVwo95sU11L0BlVOkZCCZCD3j01dPi42eUZBTNyZAZBBpVhq1XYIqFOqmBhAFPRyZAEZCRsJVBmWpoZCmVJKPMuabyiYJOHQGfFkqwZC7FZAAZDZD"; // Replace with your API access token

                    using (HttpClient client = new HttpClient())
                    {
                        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

                        // Step 1: Get the media URL
                        HttpResponseMessage mediaResponse = await client.GetAsync($"https://graph.facebook.com/v22.0/{mediaId}/");
                        string mediaJson = await mediaResponse.Content.ReadAsStringAsync();
                        dynamic mediaData = Newtonsoft.Json.JsonConvert.DeserializeObject(mediaJson);
                        string mediaUrl = mediaData.url;

                        // Step 2: Download the image
                        HttpResponseMessage imageResponse = await client.GetAsync(mediaUrl);
                        byte[] imageBytes = await imageResponse.Content.ReadAsByteArrayAsync();

                        // Save the image locally
                        string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\documents\chats\";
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
                        File.WriteAllBytes(Savelocation + mediaId + filename, imageBytes);
                        // File.WriteAllBytes("downloaded_image.jpg", imageBytes);
                        string msg = "";
                        try
                        {
                            msg = MyMsg.entry[0].changes[0].value.messages[0].image.caption;
                            if (msg == null)
                            {
                                msg = "";
                            }
                        }
                        catch
                        {

                        }
                        await AddDocumentMsgToDB(MyMsg.entry[0].changes[0].value.messages[0].id, msg, Cell, ConversationID, MyMsg.entry[0].changes[0].value.messages[0].timestamp, "", "document", url + mediaId + filename, "", "");
                        //   await AddTextMessage(MyMsg.entry[0].changes[0].value.messages[0].id, MyMsg.entry[0].changes[0].value.messages[0].text.body, Cell, ConversationID, MyMsg.entry[0].changes[0].value.messages[0].timestamp, "", MyMsg.entry[0].changes[0].value.messages[0].type, "");
                        AddNoToDB(Cell, "true", Cell);
                        Console.WriteLine("Image downloaded successfully!");
                    }

                }
                if (MyMsg.entry[0].changes[0].value.messages[0].type == "text")
                {
                    string Cell = "";
                    string ConversationID = "";

                    try
                    {
                        Cell = MyMsg.entry[0].changes[0].value.contacts[0].wa_id;
                        ConversationID = "";
                    }
                    catch
                    {
                        
                    }

                    try
                    {
                      await  AddTextMessage(MyMsg.entry[0].changes[0].value.messages[0].id, MyMsg.entry[0].changes[0].value.messages[0].text.body, Cell, ConversationID, MyMsg.entry[0].changes[0].value.messages[0].timestamp, "", MyMsg.entry[0].changes[0].value.messages[0].type, "");
                        AddNoToDB(Cell, "true", Cell);
                    }
                    catch(Exception ex) 
                    {
                        _clsDatabase.WriteToEventLogMeta(ex.Message);
                    }

                }
                if (MyMsg.entry[0].changes[0].value.messages[0].type == "audio")
                {
                    string ConversationID = "";
                    string Cell = "";
                    string filename = Guid.NewGuid().ToString() + ".ogg";
                    try
                    {
                        Cell = MyMsg.entry[0].changes[0].value.contacts[0].wa_id;

                    }
                    catch
                    {

                    }
                    byte[] data;

                    string mediaId = MyMsg.entry[0].changes[0].value.messages[0].audio.id; // Replace with actual media ID from webhook
                    string accessToken = "EAAKC1DdADhcBO6W3QlGOgsmn7tMY4wzx1Dv2scQLqzOESZAmL6zbZAWeGq2AdGoBWwZBtINBGgG7q1xTGZB13pCgXDyAU8c7rZAbPVwo95sU11L0BlVOkZCCZCD3j01dPi42eUZBTNyZAZBBpVhq1XYIqFOqmBhAFPRyZAEZCRsJVBmWpoZCmVJKPMuabyiYJOHQGfFkqwZC7FZAAZDZD"; // Replace with your API access token

                    using (HttpClient client = new HttpClient())
                    {
                        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");

                        // Step 1: Get the media URL
                        HttpResponseMessage mediaResponse = await client.GetAsync($"https://graph.facebook.com/v22.0/{mediaId}/");
                        string mediaJson = await mediaResponse.Content.ReadAsStringAsync();
                        dynamic mediaData = Newtonsoft.Json.JsonConvert.DeserializeObject(mediaJson);
                        string mediaUrl = mediaData.url;

                        // Step 2: Download the image
                        HttpResponseMessage imageResponse = await client.GetAsync(mediaUrl);
                        byte[] imageBytes = await imageResponse.Content.ReadAsByteArrayAsync();

                        // Save the image locally
                        string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\audio\chats\";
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
                        string url = "https://smswizard.challenorfinance.co.za/audio/chats/" + d.Year.ToString() + @"/" + d.Month.ToString() + @"/" + d.Day + @"/";
                        File.WriteAllBytes(Savelocation + mediaId + filename, imageBytes);
                        // File.WriteAllBytes("downloaded_image.jpg", imageBytes);
                        string msg = "";
                        try
                        {
                            msg = "";
                            if (msg == null)
                            {
                                msg = "";
                            }
                        }
                        catch
                        {

                        }
                        await AddDocumentMsgToDB(MyMsg.entry[0].changes[0].value.messages[0].id, msg, Cell, ConversationID, MyMsg.entry[0].changes[0].value.messages[0].timestamp, "", "audio", url + mediaId + filename, "", "");
                        //   await AddTextMessage(MyMsg.entry[0].changes[0].value.messages[0].id, MyMsg.entry[0].changes[0].value.messages[0].text.body, Cell, ConversationID, MyMsg.entry[0].changes[0].value.messages[0].timestamp, "", MyMsg.entry[0].changes[0].value.messages[0].type, "");
                        AddNoToDB(Cell, "true", Cell);
                        Console.WriteLine("Audio downloaded successfully!");
                    }

                }
                if (MyMsg.entry[0].changes[0].value.messages[0].type == "button")
                {
                    string Cell = "";
                    string ConversationID = "";

                    try
                    {
                        Cell = MyMsg.entry[0].changes[0].value.contacts[0].wa_id;
                        ConversationID = "";
                    }
                    catch
                    {

                    }

                    try
                    {
                        await AddTextMessage(MyMsg.entry[0].changes[0].value.messages[0].id, MyMsg.entry[0].changes[0].value.messages[0].button.text, Cell, ConversationID, MyMsg.entry[0].changes[0].value.messages[0].timestamp, "", "text", "");
                        AddNoToDB(Cell, "true", Cell);
                    }
                    catch (Exception ex)
                    {
                        _clsDatabase.WriteToEventLogMeta(ex.Message);
                    }

                }

            }
            if (body.Contains("message_template_id"))
            {
                cls_MessageTemplates cls_MessageTemplates = new cls_MessageTemplates();
                await cls_MessageTemplates.Start(body);
            }
            if (body.Contains("statuses"))
            {
                try
                {
                    var MyMsg = new MetaMessage();
                    MyMsg = JsonConvert.DeserializeObject<MetaMessage>(body);

                    AddStatusUpdateDB(MyMsg.entry[0].changes[0].value.statuses[0].id, MyMsg.entry[0].changes[0].value.statuses[0].status, MyMsg.entry[0].changes[0].value.statuses[0].recipient_id, Convert.ToDouble(MyMsg.entry[0].changes[0].value.statuses[0].timestamp));
                }
                catch (Exception ex)
                {
                    _clsDatabase.WriteToEventLog(ex.Message);
                }

            }
            
        }


        private void CleanupOrphanedTriggers()
        {
            clsDatabase _db = new clsDatabase();
            string cleanupSql = @"
        DECLARE @triggerName NVARCHAR(500);
        DECLARE @sql NVARCHAR(MAX);

        DECLARE trigger_cursor CURSOR FOR 
        SELECT t.name 
        FROM sys.triggers t
        INNER JOIN sys.sql_modules m ON t.object_id = m.object_id
        WHERE t.parent_id = OBJECT_ID('dbo.WhatsAppMsges_Meta')
          AND (m.definition LIKE '%SqlTableDependency%' OR t.name LIKE 'tr_%');

        OPEN trigger_cursor;
        FETCH NEXT FROM trigger_cursor INTO @triggerName;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @sql = 'DROP TRIGGER [dbo].[' + @triggerName + ']';
            EXEC sp_executesql @sql;
            FETCH NEXT FROM trigger_cursor INTO @triggerName;
        END

        CLOSE trigger_cursor;
        DEALLOCATE trigger_cursor;";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                try
                {
                    connection.Open();
                    using (SqlCommand cmd = new SqlCommand(cleanupSql, connection))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    // Log the error but don't stop the webhook from trying to process
                    _db.WriteToEventLog("Trigger Cleanup Error: " + ex.Message);
                }
            }
        }
        private void AddStatusUpdateDB(string WhatsAppID, string Status, string RecipID, double DateSend)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO WhatsAppStatusMeta
                         (ID, status, recipient_id, timestamp)
VALUES        (@WAId,@Status,@RecipID,@DateSend)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@WAId", SqlDbType.NVarChar).Value = WhatsAppID;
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

        private async Task  AddTextMessage(string WhatsAppID, string Msg, string Cell, string Conversation, string DateSend, string SendBy, string msgType,string? QuotedMsg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = @"INSERT INTO WhatsAppMsges_Meta
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSendReceipt, InOut, SendBy, msgType, QuotedMsg, pcDone)
VALUES        (@MsgID,@WhatsappID,@Msg,@To,@Conversation,@DateSend,@InOut,@SendBy,@msgType,@QuotedMsg, 0)";
           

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
                DateTime _sendDate = _db.UnixTimeStampToDateTime(Convert.ToDouble(DateSend));
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = msgType;
               
                    cmd.Parameters.Add("@InOut", SqlDbType.NVarChar).Value = "IN";
                
                
                if (QuotedMsg == "" || QuotedMsg == null)
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = QuotedMsg;
                }
               

                try
                {
                   await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task AddImageMsgToDB(string WhatsAppID, string Msg, string Cell, string Conversation, string DateSend, string SendBy, string msgType, string FileName, string From_me, string QuotedMsg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = @"INSERT INTO WhatsAppMsges_Meta
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSendReceipt, InOut, SendBy, msgType, FileName,QuotedMsg, pcDone)
                        VALUES(@MsgID, @WhatsappID, @Msg, @To, @Conversation, @DateSend, @InOut, @SendBy, @msgType, @FileName, @QuotedMsg, 0)";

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
                DateTime _sendDate = _db.UnixTimeStampToDateTime(Convert.ToDouble(DateSend));
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                cmd.Parameters.Add("@InOut", SqlDbType.NVarChar).Value = "IN";
                
              
                if (QuotedMsg == "" || QuotedMsg == null)
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = QuotedMsg;
                }
               
                try
                {
                  await  cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task AddDocumentMsgToDB(string WhatsAppID, string Msg, string Cell, string Conversation, string DateSend, string SendBy, string msgType, string FileName, string From_me, string QuotedMsg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = @"INSERT INTO WhatsAppMsges_Meta
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSendReceipt, InOut, SendBy, msgType, FileName,QuotedMsg, pcDone)
                        VALUES(@MsgID, @WhatsappID, @Msg, @To, @Conversation, @DateSend, @InOut, @SendBy, @msgType, @FileName, @QuotedMsg, 0)";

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
                DateTime _sendDate = _db.UnixTimeStampToDateTime(Convert.ToDouble(DateSend));
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = _sendDate;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                cmd.Parameters.Add("@InOut", SqlDbType.NVarChar).Value = "IN";


                if (QuotedMsg == "" || QuotedMsg == null)
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = DBNull.Value;
                }
                else
                {
                    cmd.Parameters.Add("@QuotedMsg", SqlDbType.NVarChar).Value = QuotedMsg;
                }

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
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

    }
}
