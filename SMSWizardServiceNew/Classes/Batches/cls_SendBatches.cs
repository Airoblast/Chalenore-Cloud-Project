using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Office2010.Excel;
using Google.Apis.PeopleService.v1.Data;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceCloud.Models;
using SMSWizardServiceNew.Classes;
using SMSWizardServiceNew.Models;
using Syncfusion.DocIO;
using Syncfusion.DocIO.DLS;
using Syncfusion.DocToPDFConverter;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Security;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Dynamic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using ZMD_Service.Classes;
using static Org.BouncyCastle.Crypto.Engines.SM2Engine;
using static SMSWizardServiceCloud.Classes.MetaChatbot.cls_MetaTemplatetoSMS;

namespace SMSWizardServiceCloud.Classes.Batches
{
    internal class cls_SendBatches
    {

        MailingLists SelectedMailingList = new MailingLists();
        List<Templates> _SMSTemplate = new List<Templates>();
        MemoryStream documentStream;
        List<string> columns = new List<string>();

        List<mod_TemplateParameters> modelpar = new List<mod_TemplateParameters>();
        public async Task Start()
        {
            DataTable data = await GetData();
            foreach (DataRow row in data.Rows)
            {
                if (row["Template"].ToString() != "Statement")
                {
                    await LoadSelectedTemp(row["Template"].ToString());
                    await LoadSelectedTempSMS(SelectedMailingList.MailingList[0].SMSTemplate);
                    DataTable _batchData = await GetBatchData(row["BatchNo"].ToString());
                    columns = _batchData.Columns.Cast<DataColumn>()
                                 .Select(x => x.ColumnName)
                                 .ToList();
                    foreach (DataRow datarow in _batchData.Rows)
                    {
                       await ProcessTemplate(datarow, row["Name"].ToString());
                    }
                }
                else
                {

                }
            }
        }

        private async Task<DataTable> GetData()
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

          
            ssql = @"SELECT        BatchHeader.BatchNo, BatchHeader.Template, BatchItems.Status, MailingListTemplates.Name
FROM            BatchHeader INNER JOIN
                         BatchItems ON BatchHeader.BatchNo = BatchItems.BatchNo INNER JOIN
                         MailingListTemplates ON BatchHeader.Template = MailingListTemplates.Name
GROUP BY BatchHeader.BatchNo, BatchHeader.Template, BatchItems.Status, MailingListTemplates.Name
HAVING        (BatchItems.Status IS NULL)";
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

        private async Task<DataTable> GetTemplate(string Name)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            DateTime _D = DateTime.Now;

            ssql = @"SELECT        MailingListTemplates.*
FROM            MailingListTemplates
WHERE        (Name = @Name)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = Name;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            return dt;


        }

        private async Task<DataTable> GetTemplateMeta(string Name)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            DateTime _D = DateTime.Now;

            ssql = @"SELECT        MetaTemplates.*
FROM            MetaTemplates
WHERE        (Name = @TempName)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@TempName", SqlDbType.NVarChar).Value = Name;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            return dt;


        }

        private async Task<DataTable> GetBatchData(string BatchNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            DateTime _D = DateTime.Now;

            ssql = @"SELECT        BatchNo, [Account No], Name, [Postal Address 1], [Postal Address 2], [Postal Address 3], [Postal Address 4], [Postal Code], Overdue, CAST([First Payment Date] AS DATE) as [First Payment Date], [Last Payment Date], [Creditor Name], [Item Desc], [Acc Type], Branch, 
                         [Bank Account No.], DOM, [Monthly Install], [Current Balance], Total_Due, [Credit Controller], First_Names, Surname, [SA ID No], [Empl. No], Work_Address, Column26, Column27, Column28, Column29, Column30, Street_Address,
                          Column32, Column33, Column34, Column35, Cellphone, [Home Tel], [Work Tel], WhatsApp_No, Employer, [Imperica Score], [Imperica date], [Auth. No.], [(G)ood (B)ad], [Date of Birth], EasyPayNo, Supplier_Type, Language, 
                         Email, Status, [Letter Date], ID
FROM            BatchItems
WHERE        (BatchNo = @BatchNo) AND (Status is NULL)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@BatchNo", SqlDbType.NVarChar).Value = BatchNo;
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
              @"UPDATE    BatchItems
SET           Status = @Status
WHERE     (BatchNo = @BatchNo) AND ([Account No] = @AccountNo)";
            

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
        private async Task ProcessTemplate(DataRow row, string TemplateName)
        {
            try
            {
                if (row["Email"].ToString() != "")
                {
                   if (SelectedMailingList.MailingList[0].WordDoc != "")
                    {


                        if (await SendWhatsApp(row, TemplateName) == true)
                        {
                            await UpdateStatus(row["BatchNo"].ToString(), "WhatsApp Send", row["Account No"].ToString());
                            if (row["Email"].ToString().Contains("@"))
                            {
                                await SendMails(row);
                                await UpdateStatus(row["BatchNo"].ToString(), "WhatsApp and Email Send", row["Account No"].ToString());
                                row["Status"] = "Email";
                            }
                        }
                        else
                        {
                            if (row["Email"].ToString().Contains("@"))
                            {
                                await SendMails(row);
                                await UpdateStatus(row["BatchNo"].ToString(), "Email Send", row["Account No"].ToString());
                                row["Status"] = "Email";
                                if (row["Cellphone"].ToString() == "0" && row["WhatsApp_No"].ToString() == "0")
                                {
                                    return;
                                }
                                else
                                {
                                    await SendSMS(row, TemplateName);
                                    await UpdateStatus(row["BatchNo"].ToString(), "SMS and Email Send", row["Account No"].ToString());
                                }
                            }
                            else
                            {
                                if (row["Cellphone"].ToString() == "0" && row["WhatsApp_No"].ToString() == "0")
                                {
                                    await UpdateStatus(row["BatchNo"].ToString(), "Failed Cell No is 0", row["Account No"].ToString());
                                }
                                else
                                {
                                    await SendSMS(row, TemplateName);
                                    await UpdateStatus(row["BatchNo"].ToString(), "SMS Send", row["Account No"].ToString());
                                }

                            }

                            // await UpdateStatus(row["BatchNo"].ToString(), "Failed", row["Account No"].ToString());

                        }
                    }
                    else
                    {
                        if (await SendWhatsAppRate(row, TemplateName) == true)
                        {
                            await UpdateStatus(row["BatchNo"].ToString(), "WhatsApp Send", row["Account No"].ToString());
                            if (row["Email"].ToString().Contains("@"))
                            {
                                await SendMails(row);
                                await UpdateStatus(row["BatchNo"].ToString(), "WhatsApp AND Email Send", row["Account No"].ToString());
                                row["Status"] = "Email";
                            }

                        }
                       else if (row["Email"].ToString().Contains("@"))
                            {
                                await SendMails(row);
                                await UpdateStatus(row["BatchNo"].ToString(), "Email Send", row["Account No"].ToString());
                                row["Status"] = "Email";
                            }
                            else
                            {
                                if (row["Cellphone"].ToString() == "0" && row["WhatsApp_No"].ToString() == "0")
                                {
                                    await UpdateStatus(row["BatchNo"].ToString(), "Failed Cell No is 0", row["Account No"].ToString());
                                }
                                else
                                {
                                    await SendSMS(row, TemplateName);
                                    await UpdateStatus(row["BatchNo"].ToString(), "SMS Send", row["Account No"].ToString());
                                if (row["Email"].ToString().Contains("@"))
                                {
                                    await SendMails(row);
                                    await UpdateStatus(row["BatchNo"].ToString(), "SMS AND Email Send", row["Account No"].ToString());
                                    row["Status"] = "Email";
                                }
                            }

                            }

                            // await UpdateStatus(row["BatchNo"].ToString(), "Failed", row["Account No"].ToString());

                        
                    }

                }
                else
                {

                    if (await SendWhatsApp(row, TemplateName) == true)
                    {
                        await UpdateStatus(row["BatchNo"].ToString(), "WhatsApp Send", row["Account No"].ToString());

                    }
                    else
                    {
                        if (row["Cellphone"].ToString() == "0" && row["WhatsApp_No"].ToString() == "0")
                        {
                            await UpdateStatus(row["BatchNo"].ToString(), "Failed Cell No is 0", row["Account No"].ToString());
                        }
                        else
                        {
                            await SendSMS(row, TemplateName);
                            await UpdateStatus(row["BatchNo"].ToString(), "SMS Send", row["Account No"].ToString());
                        }
                    }


                }
            }
            catch (Exception ex)
            {
                await UpdateStatus(row["BatchNo"].ToString(), ex.Message, row["Account No"].ToString());
            }
        }


        private async Task SendMails(DataRow row)
        {


            int i = 0;
            string msg;
            if (SelectedMailingList.MailingList[0].WordDoc != "") 
            {
                await CreatePDF(row);
            }

           
            string Subject = SelectedMailingList.MailingList[0].Subject;
            string EMailMsg = SelectedMailingList.MailingList[0].EMailMsg;
            foreach (var columnname in columns)
            {
                if (columnname == "First Payment Date")
                {
                    EMailMsg = EMailMsg.Replace("{" + columnname + "}", Convert.ToDateTime(row[columnname].ToString()).ToString("yyyy-MM-dd"));
                    Subject = Subject.Replace("{" + columnname + "}", row[columnname].ToString());
                    
                }
                else
                {
                    EMailMsg = EMailMsg.Replace("{" + columnname + "}", row[columnname].ToString());
                    Subject = Subject.Replace("{" + columnname + "}", row[columnname].ToString());
                    
                }
               
            }
            try
            {
                EMailMsg = EMailMsg.Replace(@"{AccountGuid}", await GetAccGuid(row["Account No"].ToString()));
                EMailMsg = EMailMsg.Replace(@"%7BAccountGuid%7D", await GetAccGuid(row["Account No"].ToString()));
            }
            catch
            {

            }
            try
            {
                EMailMsg = EMailMsg.Replace(@"{AccountGuid}", await GetAccGuid(row["Account Id"].ToString()));
                EMailMsg = EMailMsg.Replace(@"%7BAccountGuid%7D", await GetAccGuid(row["Account No"].ToString()));
            }
            catch
            {

            }
            string path = "";
            if (SelectedMailingList.MailingList[0].WordDoc != "")
            {
                 path = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\MailingList\" + SelectedMailingList.MailingList[0].PDFName + "";

            }

            EMailMsg = EMailMsg + SelectedMailingList.MailingList[0].Signature;
            path = path.Replace("docx", "pdf");
            EMail _mail = new EMail();
            await _mail.SendMailAsync(row["EMail"].ToString(), Subject, EMailMsg, "", path, "FailesStatements", "", SelectedMailingList.MailingList[0].FromAddress, SelectedMailingList.MailingList[0].FromUserName, SelectedMailingList.MailingList[0].FromPassword);






        }

        private async Task<bool> SendWhatsApp(DataRow row, string TemplateName)
        {

            string msg;


            DateTime d = DateTime.Now;
            Guid g = Guid.NewGuid();
            await CreatePDFWhatsApp(row, g.ToString(), d);
            string EMailMsg = SelectedMailingList.MailingList[0].WhatsAppMsg;
            foreach (var columnname in columns)
            {
                EMailMsg = EMailMsg.Replace("{" + columnname + "}", row[columnname].ToString());

            }
            //var path = @"Documents\MailingList\" + SelectedMailingList.MailingList[0].WordDoc + "";

            var path = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\documents\chats\" + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\" + g + SelectedMailingList.MailingList[0].PDFName;

            string filename = SelectedMailingList.MailingList[0].PDFName;
            filename = filename.Replace("docx", "pdf");
            var check = path;
            check = check.Replace("docx", "pdf");
            // EMail _mail = new EMail();
            // await _mail.SendMail(row["EMail"].ToString(), Subject, EMailMsg, "", check, "FailesStatements", "", SelectedMailingList.MailingList[0].FromAddress);


            string url = "https://smswizard.challenorfinance.co.za/documents/chats/" + d.Year.ToString() + @"/" + d.Month.ToString() + @"/" + d.Day + @"/" + g + filename;
           
            MessagePut _cellcheck = new MessagePut();
            string CEllNo = "";

            try
            {
                _cellcheck = await CheckNo(row["WhatsApp_No"].ToString());
                if (_cellcheck.success == true)
                {
                    CEllNo = row["WhatsApp_No"].ToString();
                }
                else
                {
                    try
                    {
                        _cellcheck = await CheckNo(row["Cellphone"].ToString());
                        if (_cellcheck.success == true)
                        {
                            CEllNo = row["Cellphone"].ToString();
                        }
                    }
                    catch
                    {

                    }
                }
            }
            catch
            {

            }



            if (CEllNo != "")
            {
                if (CEllNo.Substring(0, 2) != "27")
                {
                    CEllNo = "27" + CEllNo;
                }

                DataTable _temp = await GetTemplate(TemplateName);
                DataTable _tempMeta = await GetTemplateMeta(_temp.Rows[0][7].ToString());
                List<mod_TemplateParameters> _msgPar = new List<mod_TemplateParameters>();
                
                    modelpar = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_temp.Rows[0][8].ToString());
                

                foreach (var par in modelpar)
                {
                    mod_TemplateParameters _tpar = new mod_TemplateParameters();
                    _tpar.Id = par.Id;
                    _tpar.Description = row[par.Description].ToString();
                    _msgPar.Add(_tpar);
                }

                if (_tempMeta.Rows[0][1].ToString() == "TEXT")
                {
                    dto_sendTemplateMsg _msg = new dto_sendTemplateMsg();
                    _msg.ToNumber = CEllNo;
                    _msg.Template = _temp.Rows[0][7].ToString();
                    _msg.Type = "TEXT";
                    _msg.HeaderJson = "[]";
                    _msg.ParameterJson = JsonConvert.SerializeObject(_msgPar,
                     Newtonsoft.Json.Formatting.None,
                                  new JsonSerializerSettings
                                  {
                                      NullValueHandling = NullValueHandling.Ignore
                                  });
                    _msg.SendBy = "BatchSend";
                    _msg.Msg = "";
                    _msg.BatchID = row["ID"].ToString();
                    await SendTEXTMeta(_msg);
                    return true;
                }
                if (_tempMeta.Rows[0][1].ToString() == "DOCUMENT")
                {
                    MetaTemplateDocument _msg = new MetaTemplateDocument();
                    _msg.CellNo = CEllNo;
                    _msg.TemplateName = _temp.Rows[0][7].ToString();
                    _msg.Url = url;
                    _msg.FileName = filename;
                    _msg.BatchID = row["ID"].ToString();
                    _msg.Json = JsonConvert.SerializeObject(_msgPar,
                     Newtonsoft.Json.Formatting.None,
                                  new JsonSerializerSettings
                                  {
                                      NullValueHandling = NullValueHandling.Ignore
                                  });
                    await SendPDFMeta(_msg);
                    return true;
                }

               
            }
            return false;

        }

        private async Task<bool>  SendWhatsAppRate(DataRow row, string TemplateName)
        {

            string msg;


            DateTime d = DateTime.Now;
            Guid g = Guid.NewGuid();
           // await CreatePDFWhatsApp(row, g.ToString(), d);
            string EMailMsg = SelectedMailingList.MailingList[0].WhatsAppMsg;
            foreach (var columnname in columns)
            {
                EMailMsg = EMailMsg.Replace("{" + columnname + "}", row[columnname].ToString());

            }
            //var path = @"Documents\MailingList\" + SelectedMailingList.MailingList[0].WordDoc + "";

           // var path = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\documents\chats\" + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\" + g + SelectedMailingList.MailingList[0].PDFName;

            //string filename = SelectedMailingList.MailingList[0].PDFName;
           // filename = filename.Replace("docx", "pdf");
           // var check = path;
          //  check = check.Replace("docx", "pdf");
            // EMail _mail = new EMail();
            // await _mail.SendMail(row["EMail"].ToString(), Subject, EMailMsg, "", check, "FailesStatements", "", SelectedMailingList.MailingList[0].FromAddress);


         //   string url = "https://smswizard.challenorfinance.co.za/documents/chats/" + d.Year.ToString() + @"/" + d.Month.ToString() + @"/" + d.Day + @"/" + g + filename;

            MessagePut _cellcheck = new MessagePut();
            string CEllNo = "";

            try
            {
                _cellcheck = await CheckNo(row["WhatsApp_No"].ToString());
                if (_cellcheck.success == true)
                {
                    CEllNo = row["WhatsApp_No"].ToString();
                }
                else
                {
                    try
                    {
                        _cellcheck = await CheckNo(row["Cellphone"].ToString());
                        if (_cellcheck.success == true)
                        {
                            CEllNo = row["Cellphone"].ToString();
                        }
                    }
                    catch
                    {

                    }
                }
            }
            catch
            {

            }



            if (CEllNo != "")
            {
                if (CEllNo.Substring(0, 2) != "27")
                {
                    CEllNo = "27" + CEllNo;
                }

                DataTable _temp = await GetTemplate(TemplateName);
                DataTable _tempMeta = await GetTemplateMeta(_temp.Rows[0][7].ToString());
                if (_tempMeta.Rows[0][1].ToString() == "TEXT")
                {
                    List<mod_TemplateParameters> _msgPar = new List<mod_TemplateParameters>();

                    modelpar = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_temp.Rows[0][8].ToString());


                    foreach (var par in modelpar)
                    {
                        mod_TemplateParameters _tpar = new mod_TemplateParameters();
                        _tpar.Id = par.Id;
                        _tpar.Description = row[par.Description].ToString();
                        _msgPar.Add(_tpar);
                    }
                    dto_sendTemplateMsg _msg = new dto_sendTemplateMsg();
                    _msg.ToNumber = CEllNo;
                    _msg.Template = _temp.Rows[0][7].ToString();
                    _msg.Type = "TEXT";
                    _msg.SendBy = "BatchSend";
                    _msg.Msg = "";
                    _msg.ParameterJson = JsonConvert.SerializeObject(_msgPar,
                     Newtonsoft.Json.Formatting.None,
                                  new JsonSerializerSettings
                                  {
                                      NullValueHandling = NullValueHandling.Ignore
                                  });
                    _msg.HeaderJson = "[]";

                    bool _Success = await SendTextMeta(_msg);
                }
                else
                {

                
                    List<mod_TemplateParameters> _msgPar = new List<mod_TemplateParameters>();

                    modelpar = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_temp.Rows[0][8].ToString());


                    foreach (var par in modelpar)
                    {
                        mod_TemplateParameters _tpar = new mod_TemplateParameters();
                        _tpar.Id = par.Id;
                        _tpar.Description = row[par.Description].ToString();
                        _msgPar.Add(_tpar);
                    }
                    string AccountGuide = await GetAccGuid(row["Account No"].ToString());
                    MetaTemplateDocument _msg = new MetaTemplateDocument();
                    _msg.CellNo = CEllNo;
                    _msg.TemplateName = _temp.Rows[0][7].ToString();
                    _msg.Url = "";
                    _msg.FileName = AccountGuide;
                    _msg.Json = JsonConvert.SerializeObject(_msgPar,
                     Newtonsoft.Json.Formatting.None,
                                  new JsonSerializerSettings
                                  {
                                      NullValueHandling = NullValueHandling.Ignore
                                  });
                    await SendButtonMeta(_msg);
                }
                return true;
            }
            return false;

        }

        private async Task<bool> SendSMS(DataRow row, string TemplateName)
        {

            string msg;


            DateTime d = DateTime.Now;
            Guid g = Guid.NewGuid();
          
            string EMailMsg = _SMSTemplate[0].Msg;
            foreach (var columnname in columns)
            {
                if(columnname == "First Payment Date")
                {
                    EMailMsg = EMailMsg.Replace("{" + columnname + "}", Convert.ToDateTime(row[columnname].ToString()).ToString("yyyy-MM-dd"));
                }
                else
                {
                    EMailMsg = EMailMsg.Replace("{" + columnname + "}", row[columnname].ToString());
                }
                try
                {
                    EMailMsg = EMailMsg.Replace(@"{AccountGuid}", await GetAccGuid(row["Account No"].ToString()));
                    EMailMsg = EMailMsg.Replace(@"%7BAccountGuid%7D", await GetAccGuid(row["Account No"].ToString()));

                }
                catch
                {

                }

            }
            //var path = @"Documents\MailingList\" + SelectedMailingList.MailingList[0].WordDoc + "";

           
          
            MessagePut _cellcheck = new MessagePut();
            string CEllNo = "";
           

            
                CEllNo = row["Cellphone"].ToString();
          
            if(CEllNo == "0")
            {
                CEllNo = row["WhatsApp_No"].ToString();
            }
            

            if (CEllNo != "")
            {
                if (CEllNo.Substring(0, 2) != "27")
                {
                    CEllNo = "27" + CEllNo;
                }

                DataTable _temp = await GetTemplate(TemplateName);
                List<mod_TemplateParameters> _msgPar = new List<mod_TemplateParameters>();
                modelpar = JsonConvert.DeserializeObject<List<mod_TemplateParameters>>(_temp.Rows[0][8].ToString());


               
                MessageQuick _msg = new MessageQuick();
                _msg.to = CEllNo;
                _msg.body = EMailMsg;
                _msg.SendBy = "Auto LetterSend";
                _msg.ConversationID = "";
                _msg.MsgType = "text";
                _msg.SendAsSMS = "True";
                _msg.Pc = "Yes";
                List<MessagePut> _Success = await SendMsg(_msg);
                
                return true;
            }
            return false;

        }

        private async Task<List<MessagePut>> SendMsg(MessageQuick _Msg)
        {
            string output = JsonConvert.SerializeObject(_Msg,
              Newtonsoft.Json.Formatting.None,
                              new JsonSerializerSettings
                              {
                                  NullValueHandling = NullValueHandling.Ignore
                              });
            var options = new RestClientOptions("https://smswizardrest.challenorfinance.co.za/PostQuickMessage");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            //request.AddHeader("authorization", "Bearer " + ChannelToken + "");
            request.AddJsonBody(output, false);
            var response = await client.PostAsync(request);
            try
            {
                var MyChannels = new List<MessagePut>();
                MyChannels = JsonConvert.DeserializeObject<List<MessagePut>>(response.Content);
                return MyChannels;
            }
            catch
            {
                return null;
            }
        }

        private async Task CreatePDF(DataRow row)
        {
            var path = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\MailingList\" + SelectedMailingList.MailingList[0].WordDoc + "";
            var PDFpath = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\MailingList\" + SelectedMailingList.MailingList[0].PDFName + "";

           
            using (WordDocument document = new WordDocument())
            {
                try
                {
                    Stream docStream = File.OpenRead(path);
                    document.Open(docStream, FormatType.Docx);
                    docStream.Dispose();
                    //Finds all occurrences of a misspelled word and replaces with properly spelled word.
                    foreach (var columnname in columns)
                    {
                        if (columnname == "First Payment Date")
                        {
                            document.Replace("{" + columnname + "}", Convert.ToDateTime(row[columnname].ToString()).ToString("yyy-MM-dd"), true, true);

                        }
                        else
                        {
                            document.Replace("{" + columnname + "}", row[columnname].ToString(), true, true);

                        }

                        
                    }
                    try
                    {
                        document.Replace(@"{AccountGuid}", await GetAccGuid(row["Account ID"].ToString()), true, true);
                    }
                    catch
                    {

                    }
                    try
                    {
                        document.Replace(@"{AccountGuid}", await GetAccGuid(row["Account No"].ToString()), true, true);
                    }
                    catch
                    {

                    }



                    //Saves the resultant file in the given path.
                    path = path.Replace(SelectedMailingList.MailingList[0].WordDoc, "C_" + SelectedMailingList.MailingList[0].WordDoc);
                    docStream = File.Create(Path.GetFullPath(path));
                    document.Save(docStream, FormatType.Docx);
                    docStream.Dispose();
                    //Get the path of existing Word document
                   
                    //Loads an existing Word document
                    WordDocument wordDocument = new WordDocument(path, FormatType.Docx);

                    //Creates an instance of the DocToPDFConverter
                    DocToPDFConverter converter = new DocToPDFConverter();

                    //Converts Word document into PDF document
                    PdfDocument pdfDocument = converter.ConvertToPDF(wordDocument);

                    //Releases all resources used by DocToPDFConverter
                    converter.Dispose();

                    //Closes the instance of document objects
                    wordDocument.Close();

                    PdfSecurity security = pdfDocument.Security;
                    security.KeySize = PdfEncryptionKeySize.Key256BitRevision6;
                    security.Algorithm = PdfEncryptionAlgorithm.AES;
                    //Customize permission in the document
                    security.Permissions = PdfPermissionsFlags.Print | PdfPermissionsFlags.FullQualityPrint;
                    //Provide owner and user password
                    security.OwnerPassword = "SyncOPÜ256PDF";
                    security.UserPassword = row["SA ID No"].ToString();

                    //Saves the PDF file 
                    pdfDocument.Save(PDFpath);

                    //Closes the instance of document objects
                    pdfDocument.Close(true);
                    //WordService _service = new WordService();
                    //documentStream = _service.ConvertWordtoPDF(path, row["SA ID No"].ToString(), PDFpath);

                }
                catch (Exception ex)
                {

                }
                //Opens the input Word document.

            }
        }

        private async Task CreatePDFWhatsApp(DataRow row, string Guid, DateTime d)
        {
            var path = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\MailingList\" + SelectedMailingList.MailingList[0].WordDoc + "";
            var PDFpath = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\Documents\MailingList\" + SelectedMailingList.MailingList[0].PDFName + "";

            var check = path;
            var checkPDF = PDFpath;
            using (WordDocument document = new WordDocument())
            {
                try
                {
                    Stream docStream = File.OpenRead(check);
                    document.Open(docStream, FormatType.Docx);
                    docStream.Dispose();
                    //Finds all occurrences of a misspelled word and replaces with properly spelled word.
                    foreach (var columnname in columns)
                    {
                        if (columnname == "First Payment Date")
                        {
                            document.Replace("{" + columnname + "}", Convert.ToDateTime(row[columnname].ToString()).ToString("yyy-MM-dd"), true, true);

                        }
                        else
                        {
                            document.Replace("{" + columnname + "}", row[columnname].ToString(), true, true);
                        }
                        
                    }
                    try
                    {
                        document.Replace(@"{AccountGuid}", await GetAccGuid(row["Account ID"].ToString()), true, true);
                    }
                    catch
                    {

                    }
                    try
                    {
                        document.Replace(@"{AccountGuid}", await GetAccGuid(row["Account No"].ToString()), true, true);
                    }
                    catch
                    {

                    }

                    //Saves the resultant file in the given path.
                    var path2 = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\documents\chats\" + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\" + Guid + SelectedMailingList.MailingList[0].WordDoc;
                    var path2PDF = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\documents\chats\" + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\" + Guid + SelectedMailingList.MailingList[0].PDFName;
                    check = path2;
                    checkPDF = path2PDF;
                    check = check.Replace(SelectedMailingList.MailingList[0].WordDoc, "C_" + SelectedMailingList.MailingList[0].WordDoc);
                    docStream = File.Create(Path.GetFullPath(check));
                    document.Save(docStream, FormatType.Docx);
                    docStream.Dispose();
                    //Loads an existing Word document
                    WordDocument wordDocument = new WordDocument(check, FormatType.Docx);

                    //Creates an instance of the DocToPDFConverter
                    DocToPDFConverter converter = new DocToPDFConverter();

                    //Converts Word document into PDF document
                    PdfDocument pdfDocument = converter.ConvertToPDF(wordDocument);

                    //Releases all resources used by DocToPDFConverter
                    converter.Dispose();

                    //Closes the instance of document objects
                    wordDocument.Close();

                    PdfSecurity security = pdfDocument.Security;
                    security.KeySize = PdfEncryptionKeySize.Key256BitRevision6;
                    security.Algorithm = PdfEncryptionAlgorithm.AES;
                    //Customize permission in the document
                    security.Permissions = PdfPermissionsFlags.Print | PdfPermissionsFlags.FullQualityPrint;
                    //Provide owner and user password
                    security.OwnerPassword = "SyncOPÜ256PDF";
                    security.UserPassword = row["SA ID No"].ToString();

                    //Saves the PDF file 
                    pdfDocument.Save(path2PDF);

                    //Closes the instance of document objects
                    pdfDocument.Close(true);
                }
                catch (Exception ex)
                {

                }
                //Opens the input Word document.

            }
        }
        private async Task LoadSelectedTempSMS(string Selectedtemplate)
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"
SELECT        Name, msg
FROM            MsgTemplates
WHERE        (Name = '" + Selectedtemplate + @"')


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



            List<Templates> userList = new List<Templates>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Templates users = new Templates();
                users.Name = dt.Rows[i]["Name"].ToString();
                users.Msg = dt.Rows[i]["Msg"].ToString();

                userList.Add(users);


            }
            _SMSTemplate =  userList;
           
        }

        private async Task LoadSelectedTemp(string Selectedtemplate)
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql =
           @"SELECT        Name, Subject, EmailMsg, WhatsAppMsg, WordDocName AS WordDoc, FromAddress, PDFName, MetaTemplate, MetaParameters, SMSTemplate, SMSParameters, Signature, FromUserName, FromPassword
FROM            MailingListTemplates
WHERE  (Name LIKE '%" + Selectedtemplate + "%')";



            SqlDataAdapter da = new SqlDataAdapter();
            SqlConnection con = new SqlConnection();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(ds);

                dt = ds.Tables[0];
            }

           
            MailingLists userListList = new MailingLists();
            MailingLists userList = new MailingLists();
            List<MailingList> _WhatsAppMessage = new List<MailingList>();
            Int32 recordstart = 0 * 111;
            for (int i = recordstart; i < 111 + recordstart; i++)
            {
                try
                {
                    string Shortmsg;
                    MailingList users = new MailingList();
                    users.Name = dt.Rows[i]["Name"].ToString();
                    users.Subject = dt.Rows[i]["Subject"].ToString();
                    users.EMailMsg = dt.Rows[i]["EMailMsg"].ToString();
                    users.WhatsAppMsg = dt.Rows[i]["WhatsAppMsg"].ToString();
                    users.WordDoc = dt.Rows[i]["WordDoc"].ToString();
                    users.FromAddress = dt.Rows[i]["FromAddress"].ToString();
                    users.PDFName = dt.Rows[i]["PDFName"].ToString();
                    users.MetaParameters = dt.Rows[i]["MetaParameters"].ToString();
                    users.MetaTemplate = dt.Rows[i]["MetaTemplate"].ToString();
                    users.SMSTemplate = dt.Rows[i]["SMSTemplate"].ToString();
                    users.SMSParameters = dt.Rows[i]["SMSParameters"].ToString();
                    users.Signature = dt.Rows[i]["Signature"].ToString();
                    users.FromUserName = dt.Rows[i]["FromUserName"].ToString();
                    users.FromPassword = dt.Rows[i]["FromPassword"].ToString();
                    _WhatsAppMessage.Add(users);
                }
                catch
                {

                }





            }
            userList.TotalCount = dt.Rows.Count;
            userList.totalPages = (dt.Rows.Count / 111);
            userList.page = 0;
            userList.MailingList = _WhatsAppMessage;
            userList.perPage = 111;

            SelectedMailingList =  userList;

        }

        private async Task<string> GetAccGuid(string AccountID)
        {

            string MyAccount;
            var client = new HttpClient();
            string url = "https://smswizardrest.challenorfinance.co.za/GetApplicationGuid?AccountID=" + AccountID;
            client.BaseAddress = new Uri(url);
            HttpResponseMessage response = await client.GetAsync("");
            if (response.IsSuccessStatusCode)
            {
                string content = response.Content.ReadAsStringAsync().Result;
                try
                {

                    return content;

                }
                catch
                {
                    return AccountID;
                }

            }
            else
            {
                return AccountID;
            }
        }

        private async Task<MessagePut> CheckNo(string Cell)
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
                    return JsonConvert.DeserializeObject<MessagePut>(content);


                }
                catch
                {
                    _MessagePut.success = false;
                    return _MessagePut;
                }

            }
            else
            {

                _MessagePut.success = false;
                return _MessagePut;

            }
        }

        private async Task<bool> SendPDFMeta(MetaTemplateDocument _Msg)
        {
            string output = JsonConvert.SerializeObject(_Msg,
              Newtonsoft.Json.Formatting.None,
                              new JsonSerializerSettings
                              {
                                  NullValueHandling = NullValueHandling.Ignore
                              });
            var options = new RestClientOptions("https://smswizardrest.challenorfinance.co.za/PostMetaDocumentTemplate");
            var client = new RestClient(options);
            var request = new RestRequest("", Method.Post);
            request.AddHeader("accept", "application/json");
            //request.AddHeader("authorization", "Bearer " + ChannelToken + "");
            request.AddJsonBody(output, false);
            try
            {
                var response = await client.ExecuteAsync(request);
                if (response.IsSuccessful)
                {
                    return true;
                }
                else
                {
                    return false;
                }

            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> SendTEXTMeta(dto_sendTemplateMsg _Msg)
        {
            string output = JsonConvert.SerializeObject(_Msg,
              Newtonsoft.Json.Formatting.None,
                              new JsonSerializerSettings
                              {
                                  NullValueHandling = NullValueHandling.Ignore
                              });
            var options = new RestClientOptions("https://smswizardrest.challenorfinance.co.za/PostQuickMetaMessage");
            var client = new RestClient(options);
            var request = new RestRequest("", Method.Post);
            request.AddHeader("accept", "application/json");
            //request.AddHeader("authorization", "Bearer " + ChannelToken + "");
            request.AddJsonBody(output, false);
            try
            {
                var response = await client.ExecuteAsync(request);
                if (response.IsSuccessful)
                {
                    return true;
                }
                else
                {
                    return false;
                }

            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> SendButtonMeta(MetaTemplateDocument _Msg)
        {
            string output = JsonConvert.SerializeObject(_Msg,
              Newtonsoft.Json.Formatting.None,
                              new JsonSerializerSettings
                              {
                                  NullValueHandling = NullValueHandling.Ignore
                              });
            var options = new RestClientOptions("https://smswizardrest.challenorfinance.co.za/PostMetaButtonTemplate");
            var client = new RestClient(options);
            var request = new RestRequest("", Method.Post);
            request.AddHeader("accept", "application/json");
            //request.AddHeader("authorization", "Bearer " + ChannelToken + "");
            request.AddJsonBody(output, false);
            try
            {
                var response = await client.ExecuteAsync(request);
                if (response.IsSuccessful)
                {
                    return true;
                }
                else
                {
                    return false;
                }

            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> SendTextMeta(dto_sendTemplateMsg _Msg)
        {
            string output = JsonConvert.SerializeObject(_Msg,
              Newtonsoft.Json.Formatting.None,
                              new JsonSerializerSettings
                              {
                                  NullValueHandling = NullValueHandling.Ignore
                              });
            var options = new RestClientOptions("https://smswizardrest.challenorfinance.co.za/PostQuickMetaMessage");
            var client = new RestClient(options);
            var request = new RestRequest("", Method.Post);
            request.AddHeader("accept", "application/json");
            //request.AddHeader("authorization", "Bearer " + ChannelToken + "");
            request.AddJsonBody(output, false);
            try
            {
                var response = await client.ExecuteAsync(request);
                if (response.IsSuccessful)
                {
                    return true;
                }
                else
                {
                    return false;
                }

            }
            catch
            {
                return false;
            }
        }

    }
}
