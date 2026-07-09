using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Office2010.Excel;
using RestSharp.Serializers;
using SMSWizardServiceCloud.Models;
using SMSWizardServiceNew.Classes;
using SMSWizardServiceNew.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;
using ZMD_Service;
using DocumentFormat.OpenXml.Spreadsheet;
using SMSWizardServiceCloud.Classes.FurnatureVibe;
using SMSWizardServiceCloud.Classes.Teds;

namespace SMSWizardServiceCloud.Classes
{
    internal class cls_UpdateSMSLog
    {
        public async Task Start()
        {
            //cls_getApplications _ga = new cls_getApplications();
           // await _ga.Start();
           

            clsDatabase _db = new clsDatabase();
            if (clsGlobals.StatementsActive == true)
            {
                //_db.WriteToEventLog("SMS LOG runnine");
            }
            else
            {


               // _db.WriteToEventLog("SMS LOG Start");

                await UpdateSend();
                await UpdateReceipt();
                //clsGlobals.StatementsActive = false;
                // _db.WriteToEventLog("SMS LOG Done");
            }
            
        }

        private string getlastmsgkey()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        MAX(cast([Key] as numeric) ) AS Expr1
FROM            SendLog";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            return dt.Rows[0][0].ToString();
        }
        private string getlastmsgkeyReceipt()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        MAX(cast([Key] as numeric) ) AS Expr1
FROM            RecvLog";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            return dt.Rows[0][0].ToString();
        }


        private async Task UpdateSend()
        {
            
            string url = @"https://www.xml2sms.gsm.co.za/sendlog/?username=challenor&password=f1nanc3&watermark=" + getlastmsgkey();
            System.Xml.XmlTextReader xmldata = new System.Xml.XmlTextReader(url);
        

            XmlSerializer xmlSerializer = new XmlSerializer(typeof(Aatsms));
            
            string data = DownloadString(url);
            Aatsms result;
            using (TextReader reader = new StringReader(data))
            {
                result = (Aatsms)xmlSerializer.Deserialize(reader);
            }

            foreach(var item in result.Message)
            {
                AddMsg(item);
            }

        }

        private void AddMsg(SMS_Message msg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
          
                ssql =
              @"INSERT INTO SendLog
                         ([Key], tonumber, message, timesent, timedelivered, statusdescription)
VALUES        (@Key,@ToNo,@Msg,@TimeSend,@TimeDel,@Status)";
           

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Key", SqlDbType.NVarChar).Value = msg.Key;
                cmd.Parameters.Add("@ToNo", SqlDbType.NVarChar).Value = msg.Tonumber;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = msg.SMSMessage;
                cmd.Parameters.Add("@TimeSend", SqlDbType.NVarChar).Value = msg.Timesent;
                cmd.Parameters.Add("@TimeDel", SqlDbType.NVarChar).Value = msg.Timedelivered;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = msg.Statusdescription;

                try
                {
                    cmd.ExecuteNonQuery();

                }
                catch (Exception ex)
                {
                    UpdateMsg(msg);
                   // _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private void UpdateMsg(SMS_Message msg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE       SendLog
SET                tonumber = @ToNo, message = @Msg, timesent = @TimeSend, timedelivered = @TimeDel, statusdescription = @Status
WHERE        ([Key] = @Key)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Key", SqlDbType.NVarChar).Value = msg.Key;
                cmd.Parameters.Add("@ToNo", SqlDbType.NVarChar).Value = msg.Tonumber;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = msg.SMSMessage;
                cmd.Parameters.Add("@TimeSend", SqlDbType.NVarChar).Value = msg.Timesent;
                cmd.Parameters.Add("@TimeDel", SqlDbType.NVarChar).Value = msg.Timedelivered;
                cmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = msg.Statusdescription;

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
        private void AddMsgRecv(Recv_Message msg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"INSERT INTO RecvLog
                         ([Key], message, timereceived, fromnumber)
VALUES        (@Key,@Msg,@TimeRec,@FromNo)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Key", SqlDbType.NVarChar).Value = msg.Key;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = msg.Message;
                cmd.Parameters.Add("@TimeRec", SqlDbType.NVarChar).Value = msg.Timereceived;
                cmd.Parameters.Add("@FromNo", SqlDbType.NVarChar).Value = msg.Fromnumber;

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

     
        public static string DownloadString(string address)
        {
            string text;
            using (var client = new WebClient())
            {
                text = client.DownloadString(address);
            }
            return text;
        }

        private async Task UpdateReceipt()
        {
            string url = @"https://www.xml2sms.gsm.co.za/Recvlog/?username=challenor&password=f1nanc3&watermark=" + getlastmsgkeyReceipt();
            System.Xml.XmlTextReader xmldata = new System.Xml.XmlTextReader(url);


            XmlSerializer xmlSerializer = new XmlSerializer(typeof(Rec_Aatsms));

            string data = DownloadString(url);
            Rec_Aatsms result;
            using (TextReader reader = new StringReader(data))
            {
                result = (Rec_Aatsms)xmlSerializer.Deserialize(reader);
            }

            foreach (var item in result.Message)
            {
                AddMsgRecv(item);
            }

        }
    }
}
