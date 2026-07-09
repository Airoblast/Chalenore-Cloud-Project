using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using ZMD_Service.Classes;

namespace SMSWizardServiceCloud.Classes.Web_Dealers
{
    internal class cls_WebDealerEmail
    {

        public async Task Start()
        {
            DataTable data = await GetData();
            foreach (DataRow row in data.Rows)
            {
                EMail eMail = new EMail();
                eMail.SendMail(row[0].ToString(), row[1].ToString(), row[2].ToString(), "", "", "FailesStatements", "", "");
                UpdateSend(row);
            }
        }

        private async Task<DataTable> GetData()
        {

            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        Email, Subject, msg, ID
FROM            RemoteSendEmail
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

        private void UpdateSend(DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       RemoteSendEmail
SET                SendDate = GETDATE()
WHERE        (ID = @ID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = row[3].ToString();
                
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
