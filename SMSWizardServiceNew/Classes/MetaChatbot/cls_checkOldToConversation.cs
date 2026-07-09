using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.MetaChatbot
{
    internal class cls_checkOldToConversation
    {


        public async Task Start()
        {
            DataTable _dt = await GetChats();
            foreach (DataRow row in _dt.Rows)
            {
                Newconversation(row[1].ToString(), "T000003");

                //SendReply(row[1].ToString(), "3");
            }

        }

        private async Task<DataTable> GetChats()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        ToNumber, MAX(DateSendReceipt) AS DateSendReceipt
            into #r1
            FROM            WhatsAppMsges_Meta
			where (WhatsAppMsges_Meta.InOut = 'IN')
            GROUP BY ToNumber


            SELECT        COUNT(WhatsAppMsges_Meta.WhatsAppID) AS Expr1, WhatsAppMsges_Meta.ToNumber, WhatsAppMsges_Meta.Conversation, WhatsAppMsges_Meta.InOut, DATEDIFF(minute, MAX(#r1.DateSendReceipt), GETDATE()) AS Min, 
                                     WhatsAppMsges_Meta.Outgoing, Conversations.Status
            FROM            WhatsAppMsges_Meta LEFT OUTER JOIN
                                     Conversations ON WhatsAppMsges_Meta.ToNumber = Conversations.ToCell Inner Join
            				#r1 On WhatsAppMsges_Meta.ToNumber = #r1.ToNumber and WhatsAppMsges_Meta.DateSendReceipt = #r1.DateSendReceipt
            WHERE        (WhatsAppMsges_Meta.Conversation = '') AND (WhatsAppMsges_Meta.DateSendReceipt > CONVERT(DATETIME, '2025-02-19 00:00:00', 102)) AND (WhatsAppMsges_Meta.InOut = 'IN') AND (Status IS NULL)
            GROUP BY WhatsAppMsges_Meta.ToNumber, WhatsAppMsges_Meta.Conversation, WhatsAppMsges_Meta.InOut, WhatsAppMsges_Meta.Outgoing, Conversations.Status, WhatsAppMsges_Meta.Authentication
            HAVING        (DATEDIFF(minute, MAX(#r1.DateSendReceipt), GETDATE()) > 30) and  (DATEDIFF(minute, MAX(#r1.DateSendReceipt), GETDATE()) < 1000) AND (WhatsAppMsges_Meta.Outgoing IS NULL) AND (WhatsAppMsges_Meta.Authentication IS NULL)
            ORDER BY WhatsAppMsges_Meta.ToNumber


            drop table #r1";

            //            ssql = @"SELECT        ToNumber, MAX(DateSend) AS DateSend, MAX(WhatsAppID) AS WhatsAppID
            //INTO              [#r1]
            //FROM            WhatsAppMsges
            //GROUP BY ToNumber
            //HAVING        (MAX(DateSend) > CONVERT(DATETIME, '2024-12-02 00:00:00', 102))


            //SELECT        COUNT(WhatsAppMsges.WhatsAppID) AS Expr1, WhatsAppMsges.ToNumber, WhatsAppMsges.Conversation, WhatsAppMsges.InOut, DATEDIFF(minute, MAX([#r1].DateSend), GETDATE()) AS Min, WhatsAppMsges.Pc
            //FROM            WhatsAppMsges INNER JOIN
            //                         [#r1] ON WhatsAppMsges.WhatsAppID = [#r1].WhatsAppID
            //WHERE        (WhatsAppMsges.Conversation = '')  AND (WhatsAppMsges.InOut = 'IN')
            //GROUP BY WhatsAppMsges.ToNumber, WhatsAppMsges.Conversation, WhatsAppMsges.InOut, WhatsAppMsges.Pc, WhatsAppMsges.Authentication
            //HAVING        (WhatsAppMsges.Pc IS NULL) AND (WhatsAppMsges.Authentication IS NULL)
            //ORDER BY WhatsAppMsges.ToNumber


            //drop table #r1";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                return dt;
            }
        }

        private void Newconversation(string Cellno, string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Conversations
                         (ConversationID, ToCell, Status, DateOpened)
VALUES        (@ConvID,@Cell, 'Open', GetDate())";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNo("Conversations", "C", 6);
                cmd.Parameters.Add("@ConvID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cellno;
                try
                {
                    cmd.ExecuteNonQuery();
                    LinkNewconversation(MsgID, TeamID);
                    NewconversationLast5Msgs(Cellno, MsgID);
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private void NewconversationLast5Msgs(string Cellno, string ConversationID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       TOP (5) WhatsAppMsges_Meta
SET                 Conversation = @Convers
WHERE        (DateSendReceipt >= DATEADD(day, - 2, GETDATE())) AND (ToNumber = @Cell) AND (Conversation = '')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Convers", SqlDbType.NVarChar).Value = ConversationID;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cellno;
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
        private void LinkNewconversation(string ConversationID, string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO ConversationLink
                         (ConversationID, TeamUserLink)
VALUES        (@ConvID,@TeamUser)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ConvID", SqlDbType.NVarChar).Value = ConversationID;
                cmd.Parameters.Add("@TeamUser", SqlDbType.NVarChar).Value = TeamID;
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

        private async void SendReply(string Cell, string template)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        Name, Template
FROM            WhatsappTemplates
WHERE        (Name = '" + template + "')";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            string msg = dt.Rows[0][1].ToString();
            msg = msg.Replace("%Client%", await GetClient(Cell, "Name", ""));


            _db.InsertRemoteSend(Cell, msg, "ChatBot", await CheckConversationID(Cell), "text", "", "");


        }

        private async Task<string> GetClient(string Cell, string Detail, string IDNo)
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

            if (Detail != "Name")
            {
                ssql = @"SELECT        data.Acc, data.Name, data.Postal_Address, data.Arrears, data.FirstInst, data.LastInst, data.Dealer, data.Goods, data.Bank_Type, data.Bank_Branch, data.Bank_Acc_No, data.DODate, data.Inst, data.Acc_Total, data.Now_Due, 
                         data.CrCtrlr, data.[Full First Name], data.Surname, data.ID_No, data.Emp_No, data.Work_Address, data.Street_Address, data.Cell, data.Tel_Home, data.Tel_Work, data.Tel_Fax, data.Employer, data.Bureaux_Score, 
                         data.Date_Of_Score, data.Auth_No, data.GoodBad, data.SAccCode, data.BDay, data.DealerCode, data.EasyPay, data.Email, data.AUTOID, data.HasWhatsApp, [Last Account].ID_No AS Expr1
FROM            data INNER JOIN
                         [Last Account] ON data.ID_No = [Last Account].ID_No AND data.Acc = [Last Account].Expr1
WHERE      (data.Cell like '%" + Cell + "') AND (data.ID_No = '" + IDNo + "')";
            }
            else
            {
                ssql = @"SELECT        data.Acc, data.Name, data.Postal_Address, data.Arrears, data.FirstInst, data.LastInst, data.Dealer, data.Goods, data.Bank_Type, data.Bank_Branch, data.Bank_Acc_No, data.DODate, data.Inst, data.Acc_Total, data.Now_Due, 
                         data.CrCtrlr, data.[Full First Name], data.Surname, data.ID_No, data.Emp_No, data.Work_Address, data.Street_Address, data.Cell, data.Tel_Home, data.Tel_Work, data.Tel_Fax, data.Employer, data.Bureaux_Score, 
                         data.Date_Of_Score, data.Auth_No, data.GoodBad, data.SAccCode, data.BDay, data.DealerCode, data.EasyPay, data.Email, data.AUTOID, data.HasWhatsApp, [Last Account].ID_No AS Expr1
FROM            data INNER JOIN
                         [Last Account] ON data.ID_No = [Last Account].ID_No AND data.Acc = [Last Account].Expr1
WHERE      (data.Cell like '%" + Cell + "')";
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

    }
}
