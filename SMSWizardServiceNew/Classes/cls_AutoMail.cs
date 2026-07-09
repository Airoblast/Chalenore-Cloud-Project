using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using ZMD_Service.Classes;
using ClosedXML.Excel;

namespace SMSWizardServiceCloud.Classes
{
    internal class cls_AutoMail
    {
        private XLWorkbook wb;
        string fileName = "";
        public async Task Start()
        {


            clsDatabase _db = new clsDatabase();
            DataTable _Mails = await GetAutoMails();

            foreach(DataRow row in _Mails.Rows)
            {
                if (row[2].ToString() == "FailedStatements")
                {
                    CreatefaildStatementReport(row[1].ToString(), "Failes Statements");
                    _db.RunqEvolveCF("UPDATE       AutoEmail  SET                SendDate = GETDATE() WHERE        (ID = "+ row[0].ToString() + ")");

                }
            }

            cls_ConversationEmail _Email = new cls_ConversationEmail();
            await _Email.Start();

        }



        
        private async Task<DataTable> GetAutoMails()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        AutoEmail.*
FROM            AutoEmail
WHERE        (SendDate IS NULL)";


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


        private async Task<DataTable> GetFailedStatements()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT   FailedStatements.AccountID AS ClientID, FailedStatements.Date, FailedStatements.Status, FailedStatements.ToAddress, data.Acc, data.Name
FROM         data INNER JOIN
                         LatestAccount ON data.Acc = LatestAccount.Expr1 RIGHT OUTER JOIN
                         FailedStatements ON LatestAccount.ID_No = CAST(FailedStatements.AccountID AS varchar)
WHERE     (FailedStatements.Date > DATEADD(day, - 7, GETDATE()))";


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

        public void CreatefaildStatementReport(string Email, string Subject)
        {
            System.DateTime dt = System.DateTime.Now;
           
            wb = new XLWorkbook();
            System.DateTime d = System.DateTime.Now;
            clsDatabase _db = new clsDatabase();
            fileName = @"C:\Hosting\ChallenorFinance\Files\" + "FailesStatements " + d.Day + "-" + d.Month + "-" + d.Year + ".xlsx";
            _db.WriteToEventLog("Process");
            DTVProcess();
            wb.SaveAs(fileName);

            EMail _mail = new EMail();
            _mail.SendMail(Email, Subject, "", "", fileName, "FailesStatements", "", "");
           

        }

        private async void DTVProcess()
        {
            clsDatabase _db = new clsDatabase();
            DataTable Table = new DataTable();
            DataTable nTable = new DataTable();
            DataTable BTable = new DataTable();


            Table = await GetFailedStatements();
            Table.Merge(nTable);


            var sheet = wb.Worksheets.Add("FailesStatements");
            var table = sheet.Cell(1, 1).InsertTable(Table, "Data", true);



        }
    }
}
