using DocumentFormat.OpenXml.Wordprocessing;
using Newtonsoft.Json;
using OpenPop.Mime;
using RestSharp;
using SMSWizardServiceCloud.Models;
using SMSWizardServiceNew.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using DocumentFormat.OpenXml.Office2010.Excel;
using System.Windows.Interop;
using System.IO;
using System.Net;
using System.Data.Common;

namespace SMSWizardServiceCloud.Classes
{
    internal class clsLoadMessages
    {
        public async Task Start()
        {
           
            for (int i = 0; i < 200; i++)
            {
                //Loadmsgs_Root _msges;
                //if (i == 0)
                //{
                //    _msges = await getmsges((i + 1) * 100, ((i + 1)) - 1);
                //}
                //else
                //{
                //     _msges = await getmsges((i + 1) * 100, ((i + 1) * 100) - 1);
                //}
               
                Loadmsgs_Root _msges = await getmsges(i + 1, ((i + 1) * 1) - 1);
                Console.WriteLine(i);
                foreach (var msge in _msges.messages)
                {
                    Console.WriteLine(msge.id);
                    
                    
                    //if (msge.type == "image")
                    //{
                    //    byte[] data;
                    //    using (WebClient client = new WebClient())
                    //    {
                    //        data = client.DownloadData(msge.image.link);
                    //    }
                    //    string fileextention = msge.image.link;
                    //    fileextention = fileextention.Substring(fileextention.Length - 10, 10);
                    //    fileextention = fileextention.Substring(fileextention.IndexOf("."), fileextention.Length - fileextention.IndexOf("."));
                    //    string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\images\chats\";
                    //    DateTime d = DateTime.Now;
                    //    if (!Directory.Exists(Savelocation + d.Year.ToString()))
                    //        Directory.CreateDirectory(Savelocation + d.Year.ToString());
                    //    if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                    //        Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                    //    if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                    //        Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
                    //    if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day))
                    //        Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day);
                    //    Savelocation = Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day + @"\";
                    //    string url = "https://smswizard.challenorfinance.co.za/images/chats/" + d.Year.ToString() + @"/" + d.Month.ToString() + @"/" + d.Day + @"/";
                    //    File.WriteAllBytes(Savelocation + msge.id + fileextention, data);
                    //}

                    AddNoToDB(msge.from, "true", msge.chat_id);
                    if (!await CheckID(msge.id))
                    {
                        try
                        {
                            AddSendMsgtoDB(msge.id, msge.text.body, msge.from, "", msge.timestamp, "", "text", "");
                        }
                        catch
                        {

                        }

                    }

                }
            }
           

            Console.WriteLine("Done Importing Images");
        }

        private async Task<bool> CheckID(string id)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        WhatsAppID
FROM            WhatsAppMsges
WHERE        (WhatsAppID = @ID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = id;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            if(dt.Rows.Count == 0)
            {
                return false;
            }
            return true;
        }
        private async Task<Loadmsgs_Root> getmsges(double count, double offset)
        {
            var options = new RestClientOptions("https://gate.whapi.cloud/messages/list?count="+ count.ToString() +"&offset="+ offset.ToString() +"&from_me=false");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            request.AddHeader("authorization", "Bearer VbPEOv5F4c2c7Nb7jxMG5C9rrXMiB5oz");
            var response = await client.GetAsync(request);

            var settings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
            var MyMsg = new Loadmsgs_Root();
            MyMsg = JsonConvert.DeserializeObject<Loadmsgs_Root>(response.Content, settings);

            return MyMsg;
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
                   // _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private void AddSendMsgtoDB(string WhatsAppID, string Msg, string Cell, string Conversation, double DateSend, string SendBy, string msgType, string FileName)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO WhatsAppMsges
                         (MessageID, WhatsAppID, Message, ToNumber, Conversation, DateSend, InOut, SendBy, msgType, FileName)
VALUES        (@MsgID,@WhatsappID,@Msg,@To,@Conversation,@DateSend, 'IN',@SendBy,@msgType,@FileName)";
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
