using DocumentFormat.OpenXml.Office2010.Excel;
using SMSWizardServiceCloud.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using ZMD_Service.Classes;

namespace SMSWizardServiceCloud.Classes
{
    internal class cls_ConversationEmail
    {

        public async Task Start()
        {
            DataTable _data = GetLongoverdue();

            foreach (DataRow row in _data.Rows)
            {

                await SendEmailToteam(row[2].ToString(), row[7].ToString());
                //await SendEmailToteam2(row[2].ToString(), row[7].ToString());
                AddEmailSend(row[2].ToString(), row[4].ToString());

            }


        }

        private void AddEmailSend(string ConversationID, string MessageID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"INSERT INTO EmailsSend
                         (ConversationID, DateSend, MessageID)
VALUES        (@ConversationID, GETDATE(),@MessageID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = ConversationID;
                cmd.Parameters.Add("@MessageID", SqlDbType.NVarChar).Value = MessageID;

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


        private async Task SendEmailToteam(string ConversationID, string Team)
        {
            DataTable _dt = await getEmailAddress(ConversationID);
            foreach(DataRow row in _dt.Rows)
            {
                string email = row[0].ToString();
                EMail eMail = new EMail();
                if (email != "")
                {
                    eMail.SendMail(email, "Message in  " + ConversationID + " ", "New Message in conversation " + ConversationID + " Team " + Team, "", "", "", "", "");
                }
            }
           

        }
        private async Task SendEmailToteam2(string ConversationID, string Team)
        {
            string email = await getEmailAddress2(ConversationID);
            EMail eMail = new EMail();
            if (email != "")
            {
                eMail.SendMail(email, "New Message in conversation " + ConversationID, "New Message in conversation " + ConversationID + " Team " + Team, "", "", "", "", "");
            }

        }

        private async Task<DataTable> getEmailAddress(string ConversationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        TeamsEmail.EmailAddress, Conversations.ConversationID
FROM            Conversations INNER JOIN
                         ConversationLink ON Conversations.ConversationID = ConversationLink.ConversationID INNER JOIN
                         TeamsEmail ON ConversationLink.TeamUserLink = TeamsEmail.teamID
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
            return dt;


        }
        private async Task<string> getEmailAddress2(string ConversationID)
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


        private DataTable GetLongoverdue()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        WhatsAppMsges.DateSendReceipt, WhatsAppMsges.InOut, WhatsAppMsges.Conversation, WhatsAppMsges.ToNumber, WhatsAppMsges.MessageID, DATEDIFF(MINUTE, WhatsAppMsges.DateSendReceipt, GETDATE()) 
                         AS DateDiff, EmailsSend.DateSend AS Expr1,  Teams.TeamName
FROM            WhatsAppMsges_Meta AS WhatsAppMsges INNER JOIN
                         vw_LastMsgInConversation ON WhatsAppMsges.Conversation = vw_LastMsgInConversation.ConversationID AND WhatsAppMsges.MessageID = vw_LastMsgInConversation.MessageID INNER JOIN
                         ConversationLink ON vw_LastMsgInConversation.ConversationID = ConversationLink.ConversationID INNER JOIN
                         Teams ON ConversationLink.TeamUserLink = Teams.TeamID LEFT OUTER JOIN
                         EmailsSend ON vw_LastMsgInConversation.MessageID = EmailsSend.MessageID AND vw_LastMsgInConversation.ConversationID = EmailsSend.ConversationID
WHERE        (WhatsAppMsges.InOut = 'IN') AND (EmailsSend.DateSend IS NULL) AND (DATEDIFF(MINUTE, WhatsAppMsges.DateSend, GETDATE()) > 15)
ORDER BY WhatsAppMsges.Conversation";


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

    }
}
