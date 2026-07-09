using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Interop;
using ZMD_Service;
using ZMD_Service.Classes;
using static SMSWizardServiceNew.Models.mod_Contacts;

namespace SMSWizardServiceCloud.Classes.MetaChatbot
{
    internal class cls_MetaChatBot
    {
        public async Task Start()
        {
            createfolders("documents");
            createfolders("images");
            bool processed = false;

            cls_checkOldToConversation _CheckOldToConversation = new cls_checkOldToConversation();
            await _CheckOldToConversation.Start();
            clsDatabase _db = new clsDatabase();
            DataTable _msges = await GetUnsyncedMsges();
            foreach (DataRow row in _msges.Rows)
            {
                if (await CheckStop(row) == true)
                {

                }
                try
                {
                    if (await CheckAfterHours(Convert.ToDateTime(row[7].ToString())) == false)
                    {
                        processed = await ProcessOutofOfficeHours(row, "AfterHours");
                        _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                    }
                }
                catch(Exception ex)
                {
                    return;
                }
                if (await ProcessMsg(row) == true)
                {
                    processed = true;
                }
                if (processed == false)
                {
                    //string Lastmsg = await GetLastMsg(row[3].ToString());
                    //switch(Lastmsg){
                    //    case "1":
                    //        //AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
                    //        SendAccountDetails(row[3].ToString(), row[2].ToString());
                    //        _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                    //        break;

                    //}
                    Dealer dealer = await CheckWebDealer(row[3].ToString().ToUpper());
                    if (dealer != null)
                    {
                        if (await ProcessWebdealerConversation(row, dealer) == true)
                        {
                            return;
                        }
                    }

                    bool inconversation = await CheckConversationStatus(row[3].ToString());
                    if (inconversation == true)
                    {

                        UpdateSendMsgtoDB(row[1].ToString(), await CheckConversationID(row[3].ToString()));
                        //await SendEmailToteam(await CheckConversationID(row[3].ToString()));
                        //await SendEmailToteam2(await CheckConversationID(row[3].ToString()));
                        _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                        return;
                    }
                    bool inPconversation = await CheckPConversationStatus(row[3].ToString());
                    if (inPconversation == true)
                    {
                        UpdateSendMsgtoDBP(row[1].ToString());
                        _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                        return;
                    }
                    //bool inPconversation = await CheckPConversationStatus(row[3].ToString());
                    //if (inPconversation == true)
                    //{

                    //    UpdateSendMsgtoDBP(row[1].ToString());
                    //    _db.RunqEvolveCF("UPDATE       WhatsAppMsges  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");
                    //    return;
                    //}
                    //await MarkAsRead(row[1].ToString());
                    //AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
                    SendReply(row[3].ToString(), "NotReconised");
                    _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + row[0].ToString() + "')");

                }
            }
        }

        private void createfolders(string type)
        {
            string Savelocation = @"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\" + type + @"\chats\";
            System.DateTime d = System.DateTime.Now;
            if (!Directory.Exists(Savelocation + d.Year.ToString()))
                Directory.CreateDirectory(Savelocation + d.Year.ToString());
            if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
            if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString()))
                Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString());
            if (!Directory.Exists(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day))
                Directory.CreateDirectory(Savelocation + d.Year.ToString() + @"\" + d.Month.ToString() + @"\" + d.Day);
        }
        private async Task<bool> CheckAfterHours(System.DateTime dateReceved)
        {
            System.DateTime _dt = System.DateTime.Now;
            TimeSpan start = new TimeSpan(08, 0, 0); //10 o'clock
            TimeSpan end = new TimeSpan(16, 30, 0); //12 o'clock
            TimeSpan now = System.DateTime.Now.TimeOfDay;

            if (System.DateTime.Now.DayOfWeek.ToString() == "Saterday")
            {
                start = new TimeSpan(08, 0, 0); //10 o'clock
                end = new TimeSpan(13, 30, 0); //12 o'clock
            }
            if (System.DateTime.Now.DayOfWeek.ToString() == "Sunday")
            {
                return false;
            }
            if ((now > start) && (now < end))
            {
                return true;
                //match found
            }
            else { return false; }

        }
        private async Task<bool> ProcessOutofOfficeHours(DataRow _msg, string Template)
        {
            clsDatabase _db = new clsDatabase();
            //await MarkAsRead(_msg[1].ToString());


            SendReply(_msg[3].ToString(), Template);
            return true;

        }
        private async Task<DataTable> GetUnsyncedMsges()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        MessageID, WhatsAppID, Message, ToNumber, Conversation, MetaConversationID, MetaConversationExpiration, DateSendReceipt, DateDelivred, DateRead, InOut, SendBy, Synced, msgType, FileName, File_Name, Outgoing, 
                         QuotedMsg, PcDone, Authentication, NewUser, Chat_ID, Captune, from_Name, MetaTemplate, IsProcessed
FROM            WhatsAppMsges_Meta
WHERE        (Synced IS NULL OR
                         Synced < CONVERT(DATETIME, '2000-01-01 00:00:00', 102))";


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

        private async Task<bool> CheckStop(DataRow _msg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        CellNo
FROM            WhatsAppStop
WHERE        (CellNo = @Cell)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = _msg[3].ToString();
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if (dt.Rows.Count > 0)
            {
                return true;
            }


            return false;

        }

        private async Task<bool> ProcessMsg(DataRow _msg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        BotOption, OptionType, Team, Triger
FROM            ChatBot
Where (Triger = @Triger )";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Triger", SqlDbType.NVarChar).Value = _msg[2].ToString().ToUpper();
                da.SelectCommand = cmd;
                da.Fill(dt);

            }


            foreach (DataRow row in dt.Rows)
            {

                if (_msg[2].ToString().ToUpper() == row[3].ToString())
                {
                    if (row[1].ToString() == "Menu")
                    {
                        Dealer dealer = await CheckWebDealer(_msg[3].ToString().ToUpper());
                        if (dealer != null)
                        {
                            if (await ProcessWebdealerConversation(_msg,  dealer) == true)
                            {
                                return true;
                            }
                        }
                        else
                        {
                            if (await ProcessMenue(_msg, row) == true)
                            {
                                return true;
                            }
                        }

                    }
                    if (row[1].ToString() == "TeamConversation")
                    {
                        Dealer dealer = await CheckWebDealer(_msg[3].ToString().ToUpper());
                        if (dealer != null)
                        {
                            if (await ProcessWebdealerConversation(_msg,  dealer) == true)
                            {
                                return true;
                            }
                        }

                        Dealer Client = await CheckClient(_msg[3].ToString().ToUpper());
                        if (dealer != null)
                        {
                            if (await ProcessClientConversation(_msg, row, dealer) == true)
                            {
                                return true;
                            }
                        }

                        if (await ProcessTeamConversation(_msg, row) == true)
                        {
                            return true;
                        }
                    }
                    if (row[1].ToString() == "Close Conversation")
                    {
                        if (await _CloseConversation(_msg, row) == true)
                        {
                            return true;
                        }
                    }
                   
                    //if (row[1].ToString() == "Stop WhatsApp")
                    //{
                    //    if (await _StopWhatsApp(_msg, row) == true)
                    //    {
                    //        return true;
                    //    }
                    //}

                    //if (row[1].ToString() == "Allow WhatsApp")
                    //{
                    //    if (await _AllowWhatsApp(_msg, row) == true)
                    //    {
                    //        return true;
                    //    }
                    //}

                    return false;
                }


            }
            return false;

        }

        private async Task<Boolean> CheckPConversationStatus(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            System.DateTime _dt = System.DateTime.Now;



            ssql = @"SELECT        ToNumber, Outgoing, DateSendReceipt
FROM            WhatsAppMsges_Meta
WHERE  (ToNumber = '" + CellNo + @"') AND     (Outgoing = 'Yes')  AND ( DateSendReceipt > DATEADD(HOUR, -24, GETDATE()))";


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
                    return false;
                }
                else
                {
                    return true;
                }
            }
        }

        private void UpdateSendMsgtoDBP(string WhatsAppID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       WhatsAppMsges_Meta
SET                Outgoing = @Pc
WHERE        (WhatsAppID = @WhatsappID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@Pc", SqlDbType.NVarChar).Value = "Yes";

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

        private async Task<bool> ProcessMenue(DataRow _msg, DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            if (row[0].ToString() == "MainMenu")
            {
                //await MarkAsRead(_msg[1].ToString());

                //AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
                SendReply(_msg[3].ToString(), row[0].ToString());
                _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
                return true;
            }
            return false;
        }
        private async Task<Dealer> CheckWebDealer(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = @"SELECT       DealerCode, DealerName, Cell, Contact, Owner, SalesRep
FROM            Dealers
WHERE        (Fax like '%" + CellNo.Substring(2, 9) + @"%') OR (Cell like '%" + CellNo.Substring(2, 9) + @"%') OR (Tel like '%" + CellNo.Substring(2, 9) + @"%') OR (ContactNo like '%" + CellNo.Substring(2, 9) + @"%')";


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

                    return null;
                }
                else
                {
                    Dealer dealer = new Dealer();
                    dealer.DealerCode = dt.Rows[0][0].ToString();
                    dealer.name = dt.Rows[0][1].ToString();
                    dealer.SalesCode = dt.Rows[0][5].ToString();
                    dealer.DealerContact = dt.Rows[0][3].ToString();
                    return dealer;
                }
            }
        }


        private async Task<Dealer> CheckClient(string CellNo)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = @"SELECT        data.Name, data.Acc, case when substring(data.Tel_Home, 0, 1) = 0 then  '27' + Substring(data.Tel_Home, 2, 10) else '27' + data.Tel_Home end AS Cell,
case when substring(data.Cell, 0, 1) = 0 then  '27' + Substring(data.Cell, 2, 10) else '27' + data.Cell end AS Cell2
FROM            data INNER JOIN
                         [Last Account] ON data.Acc = [Last Account].Expr1 AND data.ID_No = [Last Account].ID_No
WHERE       (data.Tel_Home like '%" + CellNo.Substring(2, 9) + @"%') or (data.Cell like '%" + CellNo.Substring(2, 9) + @"%')";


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

                    return null;
                }
                else
                {
                    Dealer dealer = new Dealer();
                    dealer.DealerCode = dt.Rows[0][0].ToString();
                    dealer.name = dt.Rows[0][1].ToString();
                    return dealer;
                }
            }
        }

        private async Task<string> GetTeamCode(string SalesCode)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = @"SELECT        SalesCode, TeamID
FROM            Teams
WHERE        (SalesCode = @SalesCode)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@SalesCode", SqlDbType.NVarChar).Value = SalesCode;
                da.SelectCommand = cmd;
                da.Fill(dt);
                if (dt.Rows.Count == 0)
                {
                    return "T000002";
                }
                else
                {
                   
                    return dt.Rows[0][1].ToString();
                }
            }


        }

        private async Task<bool> ProcessWebdealerConversation(DataRow _msg, Dealer dealer)
        {
            clsDatabase _db = new clsDatabase();
           // await MarkAsRead(_msg[1].ToString());
            bool inconversation = await CheckConversationStatus(_msg[3].ToString());
            if (inconversation == true)
            {
                SendReply(_msg[3].ToString(), "inconversation");
                _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
                return true;
            }
            // AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
            NewconversationWbDealer(_msg[3].ToString(), await GetTeamCode(dealer.SalesCode), dealer);

            //SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;

        }

        private async Task<bool> ProcessClientConversation(DataRow _msg, DataRow row, Dealer dealer)
        {
            clsDatabase _db = new clsDatabase();
            // await MarkAsRead(_msg[1].ToString());
            bool inconversation = await CheckConversationStatus(_msg[3].ToString());
            if (inconversation == true)
            {
                SendReply(_msg[3].ToString(), "inconversation");
                _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
                return true;
            }
            // AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
            NewconversationClient(_msg[3].ToString(), row[2].ToString(), dealer);
          
            SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;

        }

        private async void SendReply(string Cell, string template)
        {
            try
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


               await _db.InsertRemoteSend_Meta(Cell, msg, "ChatBot", await CheckConversationID(Cell), "text", "", "");
            }
            catch(Exception ex)
            {

            }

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

        private async Task<Boolean> CheckConversationStatus(string CellNo)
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
                    return false;
                }
                else
                {
                    return true;
                }
            }
        }

        private void NewconversationWbDealer(string Cellno, string TeamID, Dealer dealer)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            
            ssql =
                @"INSERT INTO Conversations
                         (ConversationID, ToCell, Status, DateOpened, ClientName, ClientAcc, Meta, Contact)
VALUES        (@ConvID,@Cell, 'Open', GETDATE(),@DealerName,@DealerCode, 'True', @Contact)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNo("Conversations", "C", 6);
                cmd.Parameters.Add("@ConvID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cellno;
                cmd.Parameters.Add("@DealerName", SqlDbType.NVarChar).Value = dealer.name;
                cmd.Parameters.Add("@DealerCode", SqlDbType.NVarChar).Value = dealer.DealerCode;
                cmd.Parameters.Add("@Contact", SqlDbType.NVarChar).Value = dealer.DealerContact;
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
        private async Task NewconversationClient(string Cellno, string TeamID, Dealer dealer)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Conversations
                         (ConversationID, ToCell, Status, DateOpened, ClientName, ClientAcc, Meta)
VALUES        (@ConvID,@Cell, 'Open', GETDATE(),@DealerName,@DealerCode, 1)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                string MsgID = _db.Get_NextNo("Conversations", "C", 6);
                cmd.Parameters.Add("@ConvID", SqlDbType.NVarChar).Value = MsgID;
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cellno;
                cmd.Parameters.Add("@DealerName", SqlDbType.NVarChar).Value = dealer.name;
                cmd.Parameters.Add("@DealerCode", SqlDbType.NVarChar).Value = dealer.DealerCode;
                try
                {
                    cmd.ExecuteNonQuery();
                    LinkNewconversation(MsgID, TeamID);
                    NewconversationLast5Msgs(Cellno, MsgID);
                    EMail eMail = new EMail();
                    DataTable _dt = await getEmailAddress(MsgID);
                    foreach (DataRow row in _dt.Rows)
                    {
                        string email = row[0].ToString();
                        if (email != "")
                        {
                            eMail.SendMail(email, "New Conversation " + Cellno + " ", "New Conversation Added for " + Cellno + " added to Team " + GetTeamName(TeamID), "", "", "", "", "");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task<string> GetTeamName(string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";


            ssql = @"SELECT        TeamID, TeamName
FROM            Teams
WHERE        (TeamID = @TeamID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@TeamID", SqlDbType.NVarChar).Value = TeamID;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            return dt.Rows[0][1].ToString();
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
        private async Task<bool> ProcessTeamConversation(DataRow _msg, DataRow row)
        {

            clsDatabase _db = new clsDatabase();
            //await MarkAsRead(_msg[1].ToString());
            bool inconversation = await CheckConversationStatus(_msg[3].ToString());
            if (inconversation == true)
            {
                SendReply(_msg[3].ToString(), "inconversation");
                _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
                return true;
            }
            // AddSendMsgtoDB(row[1].ToString(), row[2].ToString(), row[3].ToString(), "", Convert.ToSystem.DateTime(row[5].ToString()), "Client");
            Newconversation(_msg[3].ToString(), row[2].ToString());

            SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;

        }

        private async void Newconversation(string Cellno, string TeamID)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Conversations
                         (ConversationID, ToCell, Status, DateOpened, Meta)
VALUES        (@ConvID,@Cell, 'Open', GetDate(), 1)";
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
                    EMail eMail = new EMail();
                    DataTable _dt = await getEmailAddress(MsgID);
                    foreach (DataRow row in _dt.Rows)
                    {
                        string email = row[0].ToString();
                        if (email != "")
                        {
                            string teamname = await GetTeamName(TeamID);
                            eMail.SendMail(email, "New Conversation " + Cellno + " ", "New Conversation Added for " + Cellno + " added to Team " + teamname, "", "", "", "", "");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }
        private void UpdateSendMsgtoDB(string WhatsAppID, string Conversation)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       WhatsAppMsges_Meta
SET                Conversation = @Conversation
WHERE        (WhatsAppID = @WhatsappID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@WhatsappID", SqlDbType.NVarChar).Value = WhatsAppID;
                cmd.Parameters.Add("@Conversation", SqlDbType.NVarChar).Value = Conversation;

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

        private async Task<bool> _CloseConversation(DataRow _msg, DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            //await MarkAsRead(_msg[1].ToString());
            Closeconversation(_msg[3].ToString());
            SendReply(_msg[3].ToString(), row[0].ToString());
            _db.RunqEvolveCF("UPDATE       WhatsAppMsges_Meta  SET                Synced = GETDATE() WHERE        (MessageID = '" + _msg[0].ToString() + "')");
            return true;
        }

        private void Closeconversation(string Cellno)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       Conversations
SET                Status = 'Close', ClosedBy = 'Client', DateClosed = GETDATE()
WHERE        (Status = 'Open') AND (ToCell = " + Cellno + ")";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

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