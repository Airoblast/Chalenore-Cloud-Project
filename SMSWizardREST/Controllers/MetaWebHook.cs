using DataBase;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SMSWizardREST.Classes;
using SMSWizardREST.Model;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using static SMSWizardREST.Model.Messages;

namespace SMSWizardREST.Controllers
{
    [ApiController]
    [Route("/")]
    public class MetaWebhookController : ControllerBase
    {
        [Route("[controller]/")]
        [HttpPost]
        public async Task<IActionResult> ReceiveWebhook([FromBody] object payload)
        {
            Console.WriteLine($"Received webhook: {payload}");
            clsDatabase _clsDatabase = new clsDatabase();
            string payloadText = payload?.ToString() ?? "";
            _clsDatabase.WriteToEventLogMeta(payloadText);

            //SharedModels.Classes.SystemEventLogger.Log(
            //    "WA_INBOUND",
            //    "WhatsApp Webhook Received",
            //    "SMSWizardREST",
            //    details: payloadText,
            //    ipAddress: HttpContext?.Connection?.RemoteIpAddress?.ToString());

            cls_ChalenoreFinanaceMeta _cf = new cls_ChalenoreFinanaceMeta();
            await _cf.start(payloadText);
            return Ok();
        }

        [Route("[controller]/")]
        [HttpGet]
        public IActionResult VerifyWebhook([FromQuery(Name = "hub.mode")] string hubMode,
                                    [FromQuery(Name = "hub.challenge")] string hubChallenge,
                                    [FromQuery(Name = "hub.verify_token")] string hubVerifyToken)
        {
            if (hubMode == "subscribe" && hubVerifyToken == "VbPEOv5F4c2c7Nb7jxMG5C9rrXMiB5oz")
            {
                return Content(hubChallenge, "text/plain");
            }
            return Unauthorized();
        }

        [Route("/PostQuickMessage")]
        [HttpPost]
        public List<MessagePut> PostQuickMessage(MessageQuick _MsgDetails)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            if (_MsgDetails.SendAsSMS == "True")
            {
                ssql =
                   @"INSERT INTO RemoteSend
                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc)
VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc);";

            }
            else
            {

                if (!_MsgDetails.to.Contains("@"))
                {
                    if (_MsgDetails.Quoted == null)
                    {
                        ssql =
                        @"INSERT INTO RemoteSend
                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc, WhatsAppID)
VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc, @WhatsAppID);

INSERT INTO WhatsAppMsges
                         (WhatsAppID, Message, InOut, MessageID, ToNumber, SendBy, DateSend, msgType, Conversation, Synced)
VALUES        (@WhatsappID,@Msg, 'OUT',@MessageID,@Cell,@SendBy, GETDATE(), 'text',@ConversationID, GETDATE());";
                        //                        ssql =
                        //                       @"INSERT INTO WhatsAppMsges
                        //                         (WhatsAppID, Message, InOut, MessageID, ToNumber, SendBy, DateSend, msgType, Conversation, Synced)
                        //VALUES        (@WhatsappID,@Msg, 'OUT',@MessageID,@Cell,@SendBy, GETDATE(), 'text',@ConversationID, GETDATE());";
                    }
                    else
                    {
                        ssql =
                        @"INSERT INTO RemoteSend
                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc, Quoted, WhatsAppID)
VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc, @Quoted, @WhatsAppID);

INSERT INTO WhatsAppMsges
                         (WhatsAppID, Message, InOut, MessageID, ToNumber, SendBy, DateSend, msgType, Conversation, Synced)
VALUES        (@WhatsappID,@Msg, 'OUT',@MessageID,@Cell,@SendBy, GETDATE(), 'text',@ConversationID, GETDATE());";
                    }
                }
                else
                {
                    if (_MsgDetails.Quoted == null)
                    {
                        ssql =
                        @"INSERT INTO RemoteSend
                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc, WhatsAppID)
VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc, @WhatsAppID);";
                    }
                    else
                    {
                        ssql =
                        @"INSERT INTO RemoteSend
                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc, Quoted, WhatsAppID)
VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc, @Quoted, @WhatsAppID);";
                    }
                }

            }
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string text = _MsgDetails.to.Replace(" ", "");
                string MsgID = _db.Get_NextNo("WhatsApp", "WM", 6);


                cmd.Parameters.Add("@MessageID", SqlDbType.NVarChar).Value = MsgID;
                if (!text.Contains("@"))
                {
                    string cell = new string(text.Where(p => char.IsDigit(p)).ToArray());
                    cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = cell;
                }
                else
                {
                    cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = text;
                }

                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = _MsgDetails.body;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = _MsgDetails.SendBy;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = _MsgDetails.ConversationID;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _MsgDetails.MsgType;
                cmd.Parameters.Add("@SendAsSMS", SqlDbType.NVarChar).Value = _MsgDetails.SendAsSMS;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = _MsgDetails.Pc;
                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = DateTime.Now.ToString("yyyyMMddHHmmss");
                if (_MsgDetails.Quoted == null)
                {

                }
                else
                {
                    cmd.Parameters.Add("@Quoted", SqlDbType.NVarChar).Value = _MsgDetails.Quoted;
                }

                try
                {
                    cmd.ExecuteNonQuery();

                    SharedModels.Classes.SystemEventLogger.Log(
                        _MsgDetails.SendAsSMS == "True" ? "SMS_SENT" : "WA_SENT",
                        _MsgDetails.SendAsSMS == "True" ? "SMS Queued for Sending" : "WhatsApp Message Sent",
                        "SMSWizardREST",
                        user: _MsgDetails.SendBy,
                        details: "{\"to\":\"" + text + "\",\"conversationId\":\"" + _MsgDetails.ConversationID + "\",\"messageId\":\"" + MsgID + "\"}",
                        cellNo: text.Contains("@") ? null : text);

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

        [Route("/PostMetaDocumentTemplate")]
        [HttpPost]
        public IActionResult PostMetaDocumentTemplate(MetaTemplateDocument _MsgDetails)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSendTemplate
                         (ToNumber, Template, Type, FileURL, FileName, SendBy, ParameterJson, BatchID)
VALUES        (@ToNumber,@Template,'DOCUMENT',@Url, @FileName, 'AutoStatement', @ParameterJson, @BatchID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@ToNumber", SqlDbType.NVarChar).Value = _MsgDetails.CellNo;
                cmd.Parameters.Add("@Template", SqlDbType.NVarChar).Value = _MsgDetails.TemplateName;
                cmd.Parameters.Add("@Url", SqlDbType.NVarChar).Value = _MsgDetails.Url;
                cmd.Parameters.Add("@ParameterJson", SqlDbType.NVarChar).Value = _MsgDetails.Json;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = _MsgDetails.FileName;
                cmd.Parameters.Add("@BatchID", SqlDbType.NVarChar).Value = object.ReferenceEquals(_MsgDetails.BatchID, null) ? DBNull.Value : _MsgDetails.BatchID;

                try
                {

                    cmd.ExecuteNonQuery();
                    return Ok(true);
                }
                catch (Exception ex)
                {
                    return BadRequest(ex.Message);

                }

            }

        }

        [Route("/PostMetaButtonTemplate")]
        [HttpPost]
        public IActionResult PostMetaButtonTemplate(MetaTemplateDocument _MsgDetails)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSendTemplate
                          (ToNumber, Template, Type, FileURL, FileName, SendBy, ParameterJson, BatchID, ButtonLink, FileName2, ButtonLink2, Msg)
VALUES        (@ToNumber,@Template,'BUTTON',@Url, @FileName, 'AutoStatement', @ParameterJson, @BatchID, @ButtonLink, @FileName2, @ButtonLink2, @Msg)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@ToNumber", SqlDbType.NVarChar).Value = _MsgDetails.CellNo;
                cmd.Parameters.Add("@Template", SqlDbType.NVarChar).Value = _MsgDetails.TemplateName;
                cmd.Parameters.Add("@Url", SqlDbType.NVarChar).Value = _MsgDetails.Url;
                cmd.Parameters.Add("@ParameterJson", SqlDbType.NVarChar).Value = _MsgDetails.Json;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = _MsgDetails.FileName;
                cmd.Parameters.Add("@BatchID", SqlDbType.NVarChar).Value = object.ReferenceEquals(_MsgDetails.BatchID, null) ? DBNull.Value : _MsgDetails.BatchID;
                cmd.Parameters.Add("@ButtonLink", SqlDbType.NVarChar).Value = string.IsNullOrEmpty(_MsgDetails.ButtonLink) ? DBNull.Value : _MsgDetails.ButtonLink;
                cmd.Parameters.Add("@FileName2", SqlDbType.NVarChar).Value = string.IsNullOrEmpty(_MsgDetails.FileName2) ? DBNull.Value : _MsgDetails.FileName2;
                cmd.Parameters.Add("@ButtonLink2", SqlDbType.NVarChar).Value = string.IsNullOrEmpty(_MsgDetails.ButtonLink2) ? DBNull.Value : _MsgDetails.ButtonLink2;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = string.IsNullOrEmpty(_MsgDetails.Msg) ? DBNull.Value : _MsgDetails.Msg;

                try
                {

                    cmd.ExecuteNonQuery();
                    return Ok(true);
                }
                catch (Exception ex)
                {
                    return BadRequest(ex.Message);

                }

            }

        }

        [Route("/PostQuickMetaMessage")]
        [HttpPost]
        public List<MessagePut> PostQuickMetaMessage(dto_sendTemplateMsg _MsgDetails)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
            @"INSERT INTO RemoteSendTemplate
                         (ToNumber, Template, Type, ParameterJson, HeaderJson, SendBy, Msg, BatchID)
VALUES   (@Number,@Template,@Type,@Json, @HeaderJson, @SendBy, @Msg, @BatchID);";

            if (!_MsgDetails.ToNumber.StartsWith("27"))
            {
                _MsgDetails.ToNumber = "27" + _MsgDetails.ToNumber;
            }

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;



                cmd.Parameters.Add("@Number", SqlDbType.NVarChar).Value = _MsgDetails.ToNumber;
                cmd.Parameters.Add("@Template", SqlDbType.NVarChar).Value = _MsgDetails.Template;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _MsgDetails.Type;
                cmd.Parameters.Add("@Json", SqlDbType.NVarChar).Value = _MsgDetails.ParameterJson;
                cmd.Parameters.Add("@HeaderJson", SqlDbType.NVarChar).Value = _MsgDetails.HeaderJson;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = _MsgDetails.SendBy;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = _MsgDetails.Msg;
                cmd.Parameters.Add("@BatchID", SqlDbType.NVarChar).Value = object.ReferenceEquals(_MsgDetails.BatchID, null) ? DBNull.Value : _MsgDetails.BatchID;



                try
                {
                    cmd.ExecuteNonQuery();

                    SharedModels.Classes.SystemEventLogger.Log(
                        "WA_TEMPLATE_SENT",
                        "WhatsApp Template Sent: " + _MsgDetails.Template,
                        "SMSWizardREST",
                        user: _MsgDetails.SendBy,
                        details: "{\"to\":\"" + _MsgDetails.ToNumber + "\",\"template\":\"" + _MsgDetails.Template + "\",\"batchId\":\"" + _MsgDetails.BatchID + "\"}",
                        cellNo: _MsgDetails.ToNumber);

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

        [Route("ReprocessLogFile")]
        [HttpPost]
        public async Task<IActionResult> ReprocessLogFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Please upload a valid log file.");

            int successCount = 0;
            int errorCount = 0;
            List<string> errorReport = new List<string>();

            // Use StreamReader to read the file line by line
            using (var reader = new StreamReader(file.OpenReadStream()))
            {
                while (reader.Peek() >= 0)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    // Split on the FIRST pipe only. 
                    // Part[0] = Date/Time
                    // Part[1] = JSON Payload
                    string[] parts = line.Split(new char[] { '|' }, 2);

                    if (parts.Length < 2)
                    {
                        errorCount++;
                        errorReport.Add($"Skipped invalid line (no delimiter found): {line.Substring(0, Math.Min(line.Length, 50))}...");
                        continue;
                    }

                    string jsonPayload = parts[1];

                    try
                    {
                        // Initialize your existing processing class
                        cls_ChalenoreFinanaceMeta _cf = new cls_ChalenoreFinanaceMeta();

                        // Await the existing start method to process the JSON
                        await _cf.start(jsonPayload);

                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        errorCount++;
                        // Log the error for this specific line but continue processing the rest
                        errorReport.Add($"Error processing line starting with {parts[0]}: {ex.Message}");
                    }
                }
            }

            // Return a summary of what happened
            return Ok(new
            {
                Message = "Batch processing complete.",
                TotalProcessed = successCount,
                TotalFailed = errorCount,
                Errors = errorReport
            });
        }


    }
}
