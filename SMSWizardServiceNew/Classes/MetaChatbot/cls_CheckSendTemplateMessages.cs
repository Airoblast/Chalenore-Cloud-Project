using DocumentFormat.OpenXml.Drawing.Diagrams;
using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using Google.Apis.PeopleService.v1.Data;
using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceCloud.dto;
using SMSWizardServiceCloud.MetaWhatsapp.Models;
using SMSWizardServiceCloud.Models;
using SMSWizardServiceNew.Classes;
using SMSWizardServiceNew.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Interop;
using ZMD_Service;
using static SMSWizardServiceCloud.Models.WhatsAppTemplateBody;

namespace SMSWizardServiceCloud.Classes.MetaChatbot
{
    internal class cls_CheckSendTemplateMessages
    {

        public async Task Start()
        {
            // Do not send messages between 10 PM (22:00) and 8 AM (08:00)
            int currentHour = DateTime.Now.Hour;
            if (currentHour >= 22 || currentHour < 8)
            {
                return;
            }

            DataTable _data = GetMessagestoSend();


            foreach (DataRow row in _data.Rows)
            {
                string type = row["Type"].ToString(); // Cleaner than row[3]

                try
                {
                    switch (type)
                    {
                        case "TEXT": await SendText(row); break;
                        case "DOCUMENT": await SendDocument(row); break;
                        case "BUTTON": await SendButton(row); break;
                        case "IMAGE": await SendImage(row); break;
                        case "IMAGE-Button": await SendImageButton(row); break;
                    }
                }
                catch (Exception ex)
                {
                    // Log general processing errors and trigger the retry increment
                    DeleteMsgAfterSendError(row["ID"].ToString(), "System Error: " + ex.Message);
                }
            }
        }

        private DataTable GetMessagestoSend()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT ID, ToNumber, Template, Type, ParameterJson, HeaderJson, FileURL, FileName, Send, SendBy, Msg, Error, Success, MetaID, BatchID, ButtonLink, RetryCount, FileName2, ButtonLink2
             FROM RemoteSendTemplate
             WHERE (Send IS NULL) AND (RetryCount < 3)";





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

       

        private async Task SendDocument(DataRow _row)
        {
            string accessToken = clsGlobals.MetaWhatsAppToken; ;
            string phoneNumber = _row[1].ToString();
            string documentUrl = _row[6].ToString();
            string templateName = _row[2].ToString();
            string filename = _row[7].ToString();

            var client = new RestClient("https://graph.facebook.com/v22.0/" + clsGlobals.WhatsAppPhoneID + "/messages");
            var request = new RestRequest("", Method.Post);
            request.AddHeader("Authorization", $"Bearer {accessToken}");
            request.AddHeader("Content-Type", "application/json");
            List<mod_TemplateParameters> _parameters = new List<mod_TemplateParameters>();
           
            _parameters = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_row[4].ToString());
            try
            {
                var _par = new ParameterInfo[_parameters.Count];
                int i = 0;
                foreach (var param in _parameters)
                {
                    _par[i] = new ParameterInfo { type = "text", text = param.Description };

                    i++;

                }
            }
            catch { }
            
            List<ParameterInfo> BodyParamaers = new List<ParameterInfo>();
            try
            {
 foreach (var param in _parameters)
            {
                ParameterInfo _bodyP = new ParameterInfo();
                _bodyP.type = "text";
                _bodyP.text = param.Description;
                BodyParamaers.Add(_bodyP);

            }
            }
            catch
            {

            }


            WhatsAppTemplateBody body = CreateWhatsAppTemplateBodyDocument(phoneNumber, templateName, BodyParamaers, documentUrl, filename);
            request.AddJsonBody(body);
            var response = await client.ExecuteAsync(request);
            Console.WriteLine(response.Content); 
            if (response.IsSuccessful)
            {
               
                var SuccessMeta = JsonConvert.DeserializeObject<SuccessMetaMessage>(response.Content);
                DeleteMsgAfterSendSuccess(_row[0].ToString(), SuccessMeta.messages[0].message_status, SuccessMeta.messages[0].id);
                //if (_row["BatchID"].ToString() == null || _row["BatchID"].ToString() == "")
                //{

                //}
                //else
                //{
                //    UpdateBatchItemSuccess(_row["BatchID"].ToString(), SuccessMeta.messages[0].id);
                //}
            }
            else
            {
                var MetaErro = JsonConvert.DeserializeObject<MetaError>(response.Content);
                DeleteMsgAfterSendError(_row[0].ToString(), MetaErro.error.error_data.details);
                if (_row["BatchID"].ToString() == null || _row["BatchID"].ToString() == "")
                {

                }
                else
                {
                    UpdateBatchItemSuccess(_row["BatchID"].ToString(), MetaErro.error.error_data.details);
                }
            }

        }

        private async Task SendImage(DataRow _row)
        {
            string accessToken = clsGlobals.MetaWhatsAppToken; ;
            string phoneNumber = _row[1].ToString();
            string documentUrl = _row[6].ToString();
            string templateName = _row[2].ToString();
            string filename = _row[7].ToString();

            var client = new RestClient("https://graph.facebook.com/v22.0/" + clsGlobals.WhatsAppPhoneID + "/messages");
            var request = new RestRequest("", Method.Post);
            request.AddHeader("Authorization", $"Bearer {accessToken}");
            request.AddHeader("Content-Type", "application/json");
            List<mod_TemplateParameters> _parameters = new List<mod_TemplateParameters>();

            _parameters = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_row[4].ToString());
            try
            {
                var _par = new ParameterInfo[_parameters.Count];
                int i = 0;
                foreach (var param in _parameters)
                {
                    _par[i] = new ParameterInfo { type = "text", text = param.Description };

                    i++;

                }
            }
            catch { }

            List<ParameterInfo> BodyParamaers = new List<ParameterInfo>();
            try
            {
                foreach (var param in _parameters)
                {
                    ParameterInfo _bodyP = new ParameterInfo();
                    _bodyP.type = "text";
                    _bodyP.text = param.Description;
                    BodyParamaers.Add(_bodyP);

                }
            }
            catch
            {

            }


            WhatsAppTemplateBody body = CreateWhatsAppTemplateBodyImage(phoneNumber, templateName, BodyParamaers, documentUrl, filename);
            request.AddJsonBody(body);
            var response = await client.ExecuteAsync(request);
            Console.WriteLine(response.Content);
            if (response.IsSuccessful)
            {

                var SuccessMeta = JsonConvert.DeserializeObject<SuccessMetaMessage>(response.Content);
                DeleteMsgAfterSendSuccess(_row[0].ToString(), SuccessMeta.messages[0].message_status, SuccessMeta.messages[0].id);
                //if (_row["BatchID"].ToString() == null || _row["BatchID"].ToString() == "")
                //{

                //}
                //else
                //{
                //    UpdateBatchItemSuccess(_row["BatchID"].ToString(), SuccessMeta.messages[0].id);
                //}
            }
            else
            {
                var MetaErro = JsonConvert.DeserializeObject<MetaError>(response.Content);
                DeleteMsgAfterSendError(_row[0].ToString(), MetaErro.error.error_data.details);
                if (_row["BatchID"].ToString() == null || _row["BatchID"].ToString() == "")
                {

                }
                else
                {
                    UpdateBatchItemSuccess(_row["BatchID"].ToString(), MetaErro.error.error_data.details);
                }
            }

        }

        private async Task SendImageButton(DataRow _row)
        {
            string accessToken = clsGlobals.MetaWhatsAppToken;
            string phoneNumber = _row[1].ToString();
            string imageUrl = _row[6].ToString(); // FileURL
            string templateName = _row[2].ToString();
            string buttonPayload = _row["ButtonLink"].ToString(); // Use the new DB column
            string sendBy = _row[8].ToString();
            string msg = _row[10].ToString();

            var client = new RestClient("https://graph.facebook.com/v22.0/" + clsGlobals.WhatsAppPhoneID + "/messages");
            var request = new RestRequest("", Method.Post);
            request.AddHeader("Authorization", $"Bearer {accessToken}");
            request.AddHeader("Content-Type", "application/json");

            // Deserialize Body Parameters
            List<mod_TemplateParameters> _parameters = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_row[4].ToString());
            List<ParameterInfo> bodyParameters = _parameters.Select(p => new ParameterInfo { type = "text", text = p.Description }).ToList();

            // Create the merged body (Image Header + Body + URL Button)
            WhatsAppTemplateBody body = CreateWhatsAppTemplateBodyImageWithButton(phoneNumber, templateName, bodyParameters, imageUrl, buttonPayload);

            request.AddJsonBody(body);
            var response = await client.ExecuteAsync(request);

            if (response.IsSuccessful)
            {
                var successMeta = JsonConvert.DeserializeObject<SuccessMetaMessage>(response.Content);
                await AddTextMessage(successMeta.messages[0].id, msg + ",MetaImageButton", phoneNumber, "", "", sendBy, "image");
                DeleteMsgAfterSendSuccess(_row[0].ToString(), successMeta.messages[0].message_status, successMeta.messages[0].id);
            }
            else
            {
                var metaError = JsonConvert.DeserializeObject<MetaError>(response.Content);
                DeleteMsgAfterSendError(_row[0].ToString(), metaError?.error?.error_data?.details ?? "Unknown Error");
            }
        }
        public static WhatsAppTemplateBody CreateWhatsAppTemplateBodyImageWithButton(
    string phoneNumber,
    string templateName,
    List<ParameterInfo> bodyParameters,
    string imageUrl,
    string buttonUrlSuffix)
        {
            var components = new List<WhatsAppTemplateBody.ComponentInfo>();

            // 1. Add Image Header
            components.Add(new WhatsAppTemplateBody.ComponentInfo
            {
                type = "header",
                parameters = new WhatsAppTemplateBody.ParameterInfo[]
                {
            new WhatsAppTemplateBody.ParameterInfo
            {
                type = "image",
                image = new WhatsAppTemplateBody.ImageInfo { link = imageUrl }
            }
                }
            });

            // 2. Add Body Text Parameters
            if (bodyParameters != null && bodyParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "body",
                    parameters = bodyParameters.ToArray()
                });
            }

            // 3. Add URL Button (The suffix that completes your template link)
            components.Add(new WhatsAppTemplateBody.ComponentInfo
            {
                type = "button",
                sub_type = "url",
                index = "0",
                parameters = new WhatsAppTemplateBody.ParameterInfo[]
                {
            new WhatsAppTemplateBody.ParameterInfo { type = "text", text = buttonUrlSuffix }
                }
            });

            return new WhatsAppTemplateBody
            {
                to = phoneNumber,
                template = new WhatsAppTemplateBody.TemplateInfo
                {
                    name = templateName,
                    language = new LanguageInfo { code = GetTemplateLang(templateName) },
                    components = components.ToArray()
                }
            };
        }

        private async Task SendText(DataRow _row)
        {
            string accessToken = clsGlobals.MetaWhatsAppToken; ;
            string phoneNumber = _row[1].ToString();
            string documentUrl = _row[5].ToString();
            string templateName = _row[2].ToString();
            string SendBy = _row[8].ToString();
            string Msg = _row[10].ToString();
            List<mod_TemplateParameters> _parameters = new List<mod_TemplateParameters>();

            _parameters = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_row[4].ToString());
            List<mod_TemplateParameters> _parametersHeader = new List<mod_TemplateParameters>();

            _parametersHeader = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_row[5].ToString());

            var client = new RestClient("https://graph.facebook.com/v22.0/" + clsGlobals.WhatsAppPhoneID + "/messages");
          // var client = new RestClient("https://graph.facebook.com/v22.0/625657643971581/messages");
            var request = new RestRequest("", Method.Post);
            request.AddHeader("Authorization", $"Bearer {accessToken}");
            request.AddHeader("Content-Type", "application/json");
            var _par = new ParameterInfo[_parameters.Count];
            int i = 0;
            foreach (var param in _parameters)
            {
                _par[i] = new ParameterInfo { type = "text", text = param.Description };

                i++;

            }

            i = 0;
            foreach (var param in _parametersHeader)
            {
                _par[i] = new ParameterInfo { type = "text", text = param.Description };

                i++;

            }


            List<ParameterInfo> HeaderParamaers = new List<ParameterInfo>();
            foreach (var param in _parametersHeader)
            {
                ParameterInfo _bodyP = new ParameterInfo();
                _bodyP.type = "text";
                _bodyP.text = param.Description;
                HeaderParamaers.Add(_bodyP);
            }

            List<ParameterInfo> BodyParamaers = new List<ParameterInfo>();
            foreach (var param in _parameters)
            {
                ParameterInfo _bodyP = new ParameterInfo();
                _bodyP.type = "text";
                _bodyP.text = param.Description;
                BodyParamaers.Add(_bodyP);

            }

            WhatsAppTemplateBody body = await CreateWhatsAppTemplateBodyWithHeader(phoneNumber, templateName, BodyParamaers, HeaderParamaers);

            request.AddJsonBody(body);
            var response = await client.ExecuteAsync(request);
            if (response.IsSuccessful)
            {
                string HeroHub = "";
                if (_row[2].ToString().Contains("Hub"))
                {
                    string HubAccountID = GetHeroHubApp(phoneNumber);
                    HeroHub = "Hero Hub Account ID: " + HubAccountID;
                }
                
                Console.WriteLine(response.Content);
                var MyMsg = new MetaMessage();
                MyMsg = JsonConvert.DeserializeObject<MetaMessage>(response.Content);
                try
                {
                    await AddTextMessage(MyMsg.messages[0].id, Msg + ",MetaTemplate " + _row[2].ToString() + " " + HeroHub, phoneNumber, "", "", SendBy, "text");
                }
                catch (Exception ex)
                {
                    //  _clsDatabase.WriteToEventLogMeta(ex.Message);
                }
                var SuccessMeta = JsonConvert.DeserializeObject<SuccessMetaMessage>(response.Content);

                DeleteMsgAfterSendSuccess(_row[0].ToString(), SuccessMeta.messages[0].message_status, SuccessMeta.messages[0].id);
                //if (_row["BatchID"].ToString() == null || _row["BatchID"].ToString() == "")
                //{

                //}
                //else
                //{
                //    UpdateBatchItemSuccess(_row["BatchID"].ToString(), SuccessMeta.messages[0].id);
                //}
            }
            else
            {
                var MetaErro = JsonConvert.DeserializeObject<MetaError>(response.Content);
                DeleteMsgAfterSendError(_row[0].ToString(), MetaErro.error.error_data.details);
                if (_row["BatchID"].ToString() == null || _row["BatchID"].ToString() == "")
                {

                }
                else
                {
                    UpdateBatchItemSuccess(_row["BatchID"].ToString(), MetaErro.error.error_data.details);
                }
            }
                
        }
        private static string GetTemplateLang(string TenplateName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT        Name, LanguageCode
FROM            MetaTemplates
WHERE        (Name = @TemplateName)";





            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@TemplateName", SqlDbType.NVarChar).Value = TenplateName;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            return dt.Rows[0][1].ToString();
        }

        private static string GetHeroHubApp(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT        ApplicationID, Phone_cell
FROM            ApplicationData
WHERE        (Phone_cell = @CellNo)";





            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@CellNo", SqlDbType.NVarChar).Value = CellNo;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if (dt.Rows.Count > 0)
            {
                return dt.Rows[0][0].ToString();
            }
            return "";
        }

        private async Task SendButton_old(DataRow _row)
        {
            string accessToken = clsGlobals.MetaWhatsAppToken;
            string phoneNumber = _row[1].ToString();
            string templateName = _row[2].ToString();

            // We will extract the button text dynamically from the JSON parameters below
            string buttonUrlText = "";

            string SendBy = _row[8].ToString();
            string Msg = _row[10].ToString();

            // Deserialize the parameters
            List<mod_TemplateParameters> _parameters = new List<mod_TemplateParameters>();
            try
            {
                if (_row[4] != DBNull.Value)
                {
                    _parameters = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_row[4].ToString());
                }
            }
            catch { /* Handle JSON error */ }

            var client = new RestClient("https://graph.facebook.com/v22.0/625657643971581/messages");
            var request = new RestRequest("", Method.Post);
            request.AddHeader("Authorization", $"Bearer {accessToken}");
            request.AddHeader("Content-Type", "application/json");

            List<ParameterInfo> BodyParamaers = new List<ParameterInfo>();

            // FIX: Iterate through parameters and separate Body from Button
            if (_parameters != null)
            {
                foreach (var param in _parameters)
                {
                    // Case-insensitive check for type
                    string paramType = param.Type?.ToUpper() ?? "BODY";

                    if (paramType == "BODY")
                    {
                        ParameterInfo _bodyP = new ParameterInfo();
                        _bodyP.type = "text";
                        _bodyP.text = param.Description;
                        BodyParamaers.Add(_bodyP);
                    }
                    else if (paramType == "BUTTON")
                    {
                        // This captures the "123123-123-123" from your JSON
                        buttonUrlText = param.Description;
                    }
                }
            }

            // Failsafe: If the JSON didn't have the button, check _row[7], but ensure it's not null
            if (string.IsNullOrEmpty(buttonUrlText) && _row[7] != DBNull.Value)
            {
                buttonUrlText = _row[7].ToString();
            }

            // CRITICAL FIX: Ensure we never send null to the helper method
            if (buttonUrlText == null) buttonUrlText = "";

            // Pass 'buttonUrlText' instead of the raw 'filename' variable
            WhatsAppTemplateBody body = CreateWhatsAppTemplateBodyWithButton(phoneNumber, templateName, BodyParamaers, buttonUrlText);

            request.AddJsonBody(body);
            var response = await client.ExecuteAsync(request);

            if (response.IsSuccessful)
            {
                Console.WriteLine(response.Content);
                var MyMsg = JsonConvert.DeserializeObject<MetaMessage>(response.Content);
                try
                {
                    await AddTextMessage(MyMsg.messages[0].id, Msg + ",MetaTemplate", phoneNumber, "", "", SendBy, "text");
                    var SuccessMeta = JsonConvert.DeserializeObject<SuccessMetaMessage>(response.Content);
                    DeleteMsgAfterSendSuccess(_row[0].ToString(), SuccessMeta.messages[0].message_status, SuccessMeta.messages[0].id);
                }
                catch (Exception ex)
                {
                    // Log error
                }
            }
            else
            {
                var MetaErro = JsonConvert.DeserializeObject<MetaError>(response.Content);
                // Add null check for error details to prevent crashing in the error handler
                string errorDetails = MetaErro?.error?.error_data?.details ?? "Unknown Meta Error";
                DeleteMsgAfterSendError(_row[0].ToString(), errorDetails);
            }
        }
        private async Task SendButton(DataRow _row)
        {
            string accessToken = clsGlobals.MetaWhatsAppToken; ;
            string phoneNumber = _row[1].ToString();
            string documentUrl = _row[5].ToString();
            string templateName = _row[2].ToString();
            string filename = _row[7].ToString();
            string filename2 = _row.Table.Columns.Contains("FileName2") ? _row["FileName2"].ToString() : "";
            string SendBy = _row[8].ToString();
            string Msg = _row[10].ToString();
            List<mod_TemplateParameters> _parameters = new List<mod_TemplateParameters>();

            _parameters = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_row[4].ToString());
            List<mod_TemplateParameters> _parametersHeader = new List<mod_TemplateParameters>();

            _parametersHeader = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_row[5].ToString());

            var client = new RestClient("https://graph.facebook.com/v22.0/625657643971581/messages");
            var request = new RestRequest("", Method.Post);
            request.AddHeader("Authorization", $"Bearer {accessToken}");
            request.AddHeader("Content-Type", "application/json");
            var _par = new ParameterInfo[_parameters.Count];
            int i = 0;
            foreach (var param in _parameters)
            {
                _par[i] = new ParameterInfo { type = "text", text = param.Description };

                i++;

            }

            //List<ParameterInfo> HeaderParamaers = new List<ParameterInfo>();
            //foreach (var param in _parametersHeader)
            //{
            //    ParameterInfo _bodyP = new ParameterInfo();
            //    _bodyP.type = "text";
            //    _bodyP.text = param.Description;
            //    HeaderParamaers.Add(_bodyP);
            //}

            List<ParameterInfo> BodyParamaers = new List<ParameterInfo>();
            foreach (var param in _parameters)
            {
                ParameterInfo _bodyP = new ParameterInfo();
                _bodyP.type = "text";
                _bodyP.text = param.Description;
                BodyParamaers.Add(_bodyP);

            }

            WhatsAppTemplateBody body;
            if (!string.IsNullOrEmpty(filename2))
            {
                body = CreateWhatsAppTemplateBodyWithTwoButtons(phoneNumber, templateName, BodyParamaers, filename, filename2);
            }
            else
            {
                body = CreateWhatsAppTemplateBodyWithButton(phoneNumber, templateName, BodyParamaers, filename);
            }

            request.AddJsonBody(body);
            var response = await client.ExecuteAsync(request);
            if (response.IsSuccessful)
            {
                string HeroHub = "";
                if (_row[2].ToString().Contains("Hub"))
                {
                    string HubAccountID = GetHeroHubApp(phoneNumber);
                    HeroHub = "Hero Hub Account ID: " + HubAccountID;
                }
                Console.WriteLine(response.Content);
                var MyMsg = new MetaMessage();
                MyMsg = JsonConvert.DeserializeObject<MetaMessage>(response.Content);
                try
                {
                    await AddTextMessage(MyMsg.messages[0].id, Msg + ",MetaTemplate " + _row[2].ToString() + " " + HeroHub, phoneNumber, "", "", SendBy, "text");
                    var SuccessMeta = JsonConvert.DeserializeObject<SuccessMetaMessage>(response.Content);
                    DeleteMsgAfterSendSuccess(_row[0].ToString(), SuccessMeta.messages[0].message_status, SuccessMeta.messages[0].id);
                }
                catch (Exception ex)
                {
                    //  _clsDatabase.WriteToEventLogMeta(ex.Message);
                }
                //DeleteMsgAfterSend(_row[0].ToString());
            }           
            else
            {
                var MetaErro = JsonConvert.DeserializeObject<MetaError>(response.Content);
                DeleteMsgAfterSendError(_row[0].ToString(), MetaErro.error.error_data.details);
            }
        }

       
        private async Task AddTextMessage(string WhatsAppID, string Msg, string Cell, string Conversation, string DateSend, string SendBy, string msgType)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = @"INSERT INTO WhatsAppMsges_Meta
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSendReceipt, InOut, SendBy, msgType, pcDone, MetaTemplate, Outgoing)
VALUES        (@MsgID,@WhatsappID,@Msg,@To,@Conversation,@DateSend,@InOut,@SendBy,@msgType, 0, 'true', 'Yes')";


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
                // DateTime _sendDate = _db.UnixTimeStampToDateTime(Convert.ToDouble(DateSend));
                cmd.Parameters.Add("@DateSend", SqlDbType.DateTime).Value = DateTime.Now;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@msgType", SqlDbType.NVarChar).Value = msgType;

                cmd.Parameters.Add("@InOut", SqlDbType.NVarChar).Value = "OUT";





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

   

public static WhatsAppTemplateBody CreateWhatsAppTemplateBodyWithHeaderButtons(
    string phoneNumber,
    string templateName,
    List<ParameterInfo> bodyParameters,
    List<ParameterInfo> headerParameters,
    List<ButtonParameterInfo> buttonParameters) // New parameter for buttons
        {
            var components = new List<WhatsAppTemplateBody.ComponentInfo>();

            if (headerParameters != null && headerParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "header",
                    parameters = headerParameters.ToArray()
                });
            }

            if (bodyParameters != null && bodyParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "body",
                    parameters = bodyParameters.ToArray()
                });
            }

            // Add button component
            if (buttonParameters != null && buttonParameters.Any())
            {
                var buttonComponent = new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "buttons",
                    parameters = buttonParameters.Select(bp => new WhatsAppTemplateBody.ParameterInfo
                    {
                        type = "button",
                       // sub_type = bp.SubType, // "quick_reply" or "url"
                       // index = bp.Index,      // The index of the button in your template (e.g., "0", "1")
                        text = bp.Value        // THIS IS THE KEY CHANGE: the payload or URL text
                    }).ToArray()
                };
                components.Add(buttonComponent);
            }

            return new WhatsAppTemplateBody
            {
                to = phoneNumber,
                template = new WhatsAppTemplateBody.TemplateInfo
                {
                    name = templateName,
                    components = components.ToArray()
                }
            };
        }
        public static async Task<WhatsAppTemplateBody> CreateWhatsAppTemplateBodyWithHeader(
       string phoneNumber,
       string templateName,
       List<ParameterInfo> bodyParameters,
       List<ParameterInfo> headerParameters)
        {
            var components = new List<WhatsAppTemplateBody.ComponentInfo>();

            if (headerParameters != null && headerParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "header",
                    parameters = headerParameters.ToArray()
                });
            }

            if (bodyParameters != null && bodyParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "body",
                    parameters = bodyParameters.ToArray()
                });
            }
            LanguageInfo _lang = new LanguageInfo();
            _lang.code = GetTemplateLang(templateName);
            return new WhatsAppTemplateBody
            {
                to = phoneNumber,
                template = new WhatsAppTemplateBody.TemplateInfo
                {
                    name = templateName,
                    language = _lang,
                    components = components.ToArray()
                }
            };
        }

        public static WhatsAppTemplateBody CreateWhatsAppTemplateBodyWithButton(
string phoneNumber,
string templateName,
List<ParameterInfo> bodyParameters, string AccountCode)
        {
            var components = new List<WhatsAppTemplateBody.ComponentInfo>();
                     

            if (bodyParameters != null && bodyParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "body",
                    parameters = bodyParameters.ToArray()
                });
            }

            components.Add(new WhatsAppTemplateBody.ComponentInfo
            {
                type = "button",
                sub_type = "url", // This is important for URL buttons
                index = "0", // Index of the button in your template
                parameters = new WhatsAppTemplateBody.ParameterInfo[]
               {
                    // The 'text' property for URL buttons holds the dynamic part of the URL
                    new WhatsAppTemplateBody.ParameterInfo { type = "text", text = AccountCode } // This would append to the base URL defined in your template, e.g., "https://example.com/track/" + "TRACK123"
               }
            });


            return new WhatsAppTemplateBody
            {
                to = phoneNumber,
                template = new WhatsAppTemplateBody.TemplateInfo
                {
                    name = templateName,
                    components = components.ToArray()
                }
            };
        }

        public static WhatsAppTemplateBody CreateWhatsAppTemplateBodyWithTwoButtons(
string phoneNumber,
string templateName,
List<ParameterInfo> bodyParameters, string button1Suffix, string button2Suffix)
        {
            var components = new List<WhatsAppTemplateBody.ComponentInfo>();
            if (bodyParameters != null && bodyParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "body",
                    parameters = bodyParameters.ToArray()
                });
            }

            components.Add(new WhatsAppTemplateBody.ComponentInfo
            {
                type = "button",
                sub_type = "url",
                index = "0",
                parameters = new WhatsAppTemplateBody.ParameterInfo[]
               {
                    new WhatsAppTemplateBody.ParameterInfo { type = "text", text = button1Suffix }
               }
            });

            components.Add(new WhatsAppTemplateBody.ComponentInfo
            {
                type = "button",
                sub_type = "url",
                index = "1",
                parameters = new WhatsAppTemplateBody.ParameterInfo[]
               {
                    new WhatsAppTemplateBody.ParameterInfo { type = "text", text = button2Suffix }
               }
            });

            LanguageInfo _lang = new LanguageInfo();
            _lang.code = GetTemplateLang(templateName);

            return new WhatsAppTemplateBody
            {
                to = phoneNumber,
                template = new WhatsAppTemplateBody.TemplateInfo
                {
                    name = templateName,
                    language = _lang,
                    components = components.ToArray()
                }
            };
        }



        public static WhatsAppTemplateBody CreateWhatsAppTemplateBodyDocument(
      string phoneNumber,
      string templateName,
      List<ParameterInfo> bodyParameters,
      string URL,
      string FileName)
        {
            var components = new List<WhatsAppTemplateBody.ComponentInfo>();
            
            // Add document header component
            components.Add(new WhatsAppTemplateBody.ComponentInfo
            {
                type = "header",
                parameters = new WhatsAppTemplateBody.ParameterInfo[]
                {
            new WhatsAppTemplateBody.ParameterInfo
            {
                type = "document",
                document = new WhatsAppTemplateBody.DocumentInfo
                {
                    link = URL,
                    filename = FileName
                }
            }
                }
            });

            if (bodyParameters != null && bodyParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "body",
                    parameters = bodyParameters.ToArray()
                });
            }

            return new WhatsAppTemplateBody
            {
                to = phoneNumber,
                
                template = new WhatsAppTemplateBody.TemplateInfo
                {
                    name = templateName,
                    
                    components = components.ToArray()
                }
            };
        }

        public static WhatsAppTemplateBody CreateWhatsAppTemplateBodyImage(
    string phoneNumber,
    string templateName,
    List<ParameterInfo> bodyParameters,
    string URL,
    string FileName)
        {
            var components = new List<WhatsAppTemplateBody.ComponentInfo>();

            // Add document header component
            components.Add(new WhatsAppTemplateBody.ComponentInfo
            {
                type = "header",
                parameters = new WhatsAppTemplateBody.ParameterInfo[]
                {
            new WhatsAppTemplateBody.ParameterInfo
            {
                type = "image",
                image = new WhatsAppTemplateBody.ImageInfo // Use the new image object
                {
                    link = URL
                }
            }
                }
            });

            if (bodyParameters != null && bodyParameters.Any())
            {
                components.Add(new WhatsAppTemplateBody.ComponentInfo
                {
                    type = "body",
                    parameters = bodyParameters.ToArray()
                });
            }

            return new WhatsAppTemplateBody
            {
                to = phoneNumber,

                template = new WhatsAppTemplateBody.TemplateInfo
                {
                    name = templateName,

                    components = components.ToArray()
                }
            };
        }

        private void DeleteMsgAfterSend(string Code)
        {
            clsDatabase _db = new clsDatabase();
            // _db.Runq("DELETE FROM RemoteSend WHERE        (Code = '" + Code + "')");
            _db.Runq("UPDATE RemoteSendTemplate SET          RemoteSendTemplate.Send = GETDATE(), Error = '' WHERE  (id = '" + Code + "')");
        }

        private void DeleteMsgAfterSendSuccess(string ID, string Success, string MetaID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE RemoteSendTemplate SET          RemoteSendTemplate.Send = GETDATE(), Success = @Success, Error = '', MetaID = @MetaID WHERE  (id = @ID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Success", SqlDbType.NVarChar).Value = Success;
                cmd.Parameters.Add("@MetaID", SqlDbType.NVarChar).Value = MetaID;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = ID;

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
        private void DeleteMsgAfterSendError(string ID, string Error)
        {
            clsDatabase _db = new clsDatabase();
            string ssql = @"
        UPDATE RemoteSendTemplate 
        SET RetryCount = RetryCount + 1,
            Error = @Error,
            Send = CASE WHEN RetryCount + 1 >= 3 THEN GETDATE() ELSE NULL END
        WHERE id = @ID";

            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                SqlCommand cmd = new SqlCommand(ssql, connection);
                connection.Open();
                cmd.Parameters.Add("@Error", SqlDbType.NVarChar).Value = Error;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = ID;

                try { cmd.ExecuteNonQuery(); }
                catch (Exception ex) { _db.WriteToEventLog(ex.Message); }
            }
        }

        private void UpdateBatchItemSuccess(string ID, string Status)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE       BatchItems
SET                Status = @Status
WHERE        (ID = @BatchID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = Status;
                cmd.Parameters.Add("@BatchID", SqlDbType.NVarChar).Value = ID;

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
