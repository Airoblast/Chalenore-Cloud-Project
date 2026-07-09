using SMSWizardServiceCloud.Classes.Web_Dealers;
using SMSWizardServiceNew.Classes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes
{
    internal class clsSendSMS
    {
        public async Task CheckandSend(bool SendasSMS)
        {
          

            clsDatabase _db = new clsDatabase();
           

               // clsGlobals.CheckandSendActive = true;
                // _db.WriteToEventLog("Check and Send Start");


                //clsGlobals.StatementsActive = false;

                DeleteBlanks();
                LoadSettings();
                DataTable dt = GetMessagestoSend(SendasSMS);

                foreach (DataRow row in dt.Rows)
                {
                   
                        if (row[0].ToString().Contains("C"))
                        {
                            return;
                        }
                        await SendSMS(row[0].ToString(), row[1].ToString(), row[4].ToString(), row[3].ToString());
                    


                }

              
                // _db.WriteToEventLog("Check and Send Done");
            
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

            string key = "";
            try
            {
                using (WebResponse response = await request.GetResponseAsync())
                {
                    using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                    {
                        string resBody = await reader.ReadToEndAsync();
                        XmlDocument xmlDoc = new XmlDocument();
                        xmlDoc.LoadXml(resBody);
                        XmlNode submitResultNode = xmlDoc.SelectSingleNode("//submitresult");
                        if (submitResultNode != null && submitResultNode.Attributes["key"] != null)
                        {
                            key = submitResultNode.Attributes["key"].Value;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                clsDatabase _db = new clsDatabase();
                _db.WriteToEventLog("SMS Send Error: " + ex.Message);
            }

            SaveSMS(Cell, Save_SMS, SendBy, key);
            DeleteMsgAfterSend(Code, key);
        }

        private DataTable GetMessagestoSend(bool SendasSMS)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            if (SendasSMS)
            {
                ssql = @"SELECT Cell, Msg, EMS, SendBy, Code, ConversationID, Type, FileName, Base64, fn, CASE WHEN SendAsSMS IS NULL THEN '' ELSE SendAsSMS END AS SendAsSMS, Pc, Quoted, WhatsAppID
FROM     RemoteSend
WHERE  ( MessageSend is NULL) AND (SendAsSMS = '" + SendasSMS + "')";
            }
            else
            {
                ssql = @"SELECT Cell, Msg, EMS, SendBy, Code, ConversationID, Type, FileName, Base64, fn, CASE WHEN SendAsSMS IS NULL THEN '' ELSE SendAsSMS END AS SendAsSMS, Pc, Quoted, WhatsAppID
FROM     RemoteSend
WHERE  ( MessageSend is NULL) AND (SendAsSMS = '" + SendasSMS + "'  OR SendAsSMS is null) and (Msg = N'Dear Customer, Please use your ID number to open your Challenor Finance statement which was sent earlier.')";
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

            return dt;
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

        private void SaveSMS(string Cell, string msg, string SendBy, string key)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO SavedSMSes
                         (Line, UserN, Msg, Cell, Datesend, [Key])
VALUES        (@Line,@UserN,@Msg,@Cell, GETDATE(), @Key)";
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
                cmd.Parameters.Add("@Key", SqlDbType.NVarChar).Value = key;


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

        private void DeleteMsgAfterSend(string Code, string key)
        {
            clsDatabase _db = new clsDatabase();
            // _db.Runq("DELETE FROM RemoteSend WHERE        (Code = '" + Code + "')");
            _db.Runq("UPDATE RemoteSend SET          MessageSend = 'True', [Key] = '" + key + "' WHERE  (Code = '" + Code + "')");
        }

    }
}
