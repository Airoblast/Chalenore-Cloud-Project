using SMSWizardServiceNew.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.MetaChatbot
{
    internal class cls_MetaTemplatetoSMS
    {
        public async Task Start()
        {

            DataTable _data = GetMessagestoSend();

            foreach (DataRow row in _data.Rows) 
            {
                MessageQuick _msg = new MessageQuick();
                _msg.to = row[3].ToString();
                _msg.body = row[2].ToString();
                _msg.SendBy = row[11].ToString();
                _msg.ConversationID = "";
                _msg.MsgType = "text";
                _msg.SendAsSMS = "True";
                _msg.Pc = "Yes";
                
                await SendSMS(_msg);
                await UpdateWhatsappmsg(row[0].ToString());


            }

        }

        private async Task SendSMS(MessageQuick _MsgDetails)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            
                ssql =
                   @"INSERT INTO RemoteSend
                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc)
VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc);";

            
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

                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = _MsgDetails.body.Replace(",MetaTemplate", "");
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = _MsgDetails.SendBy;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = _MsgDetails.ConversationID;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _MsgDetails.MsgType;
                cmd.Parameters.Add("@SendAsSMS", SqlDbType.NVarChar).Value = _MsgDetails.SendAsSMS;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = _MsgDetails.Pc;
                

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


        private async Task UpdateWhatsappmsg(string MsgToUpdate)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
               @"UPDATE       WhatsAppMsges_Meta
SET                msgType = 'SMS'
WHERE        (MessageID = @MessageID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
               


                cmd.Parameters.Add("@MessageID", SqlDbType.NVarChar).Value = MsgToUpdate;
              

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


        private DataTable GetMessagestoSend()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT        MessageID, WhatsAppID, Message, ToNumber, Conversation, MetaConversationID, MetaConversationExpiration, DateSendReceipt, DateDelivred, DateRead, InOut, SendBy, Synced, msgType, FileName, File_Name, Outgoing, 
                         QuotedMsg, PcDone, Authentication, NewUser, Chat_ID, Captune, from_Name, MetaTemplate
FROM            WhatsAppMsges_Meta
WHERE        (Message LIKE N'%,MetaTemplate%') AND (DateRead IS NULL) AND (msgType = '') AND (DateSendReceipt <= DATEADD(HOUR, -8, GETDATE()))";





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


        public class MessageQuick
        {
            public string to { get; set; }
            public string body { get; set; }
            public string SendBy { get; set; }
            public string ConversationID { get; set; }
            public string MsgType { get; set; }
            public string SendAsSMS { get; set; }
            public string Pc { get; set; }

        }
    }
}
