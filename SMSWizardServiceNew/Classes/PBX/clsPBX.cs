using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.PBX
{
    internal class clsPBX
    {
        public async Task Start()
        {
            //int i = -39;
            //for (i = -39; i < -1; i++)
            //{
                DataTable data = await GetData(-1);
                foreach (DataRow row in data.Rows)
                {
                    AddToDB(row);
                }
            //}
        }

        private void AddToDB(DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO PBX
                         (uniqueid, datetime, clid, dst, duration, disposition, calltype, extfield1)
VALUES        (@Id,@DateTime,@Clib,@dst,@duration, @disposition,@calltype,@extfield1)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionStringChallenore()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Id", SqlDbType.NVarChar).Value = row[0].ToString();
               // Console.WriteLine(row[1].ToString());
                cmd.Parameters.Add("@DateTime", SqlDbType.DateTime).Value = Convert.ToDateTime(row[1].ToString());
                cmd.Parameters.Add("@Clib", SqlDbType.NVarChar).Value = row[2].ToString();
                cmd.Parameters.Add("@dst", SqlDbType.NVarChar).Value = row[3].ToString();
                cmd.Parameters.Add("@duration", SqlDbType.NVarChar).Value = row[4].ToString();
                cmd.Parameters.Add("@disposition", SqlDbType.NVarChar).Value = row[5].ToString();
                cmd.Parameters.Add("@calltype", SqlDbType.NVarChar).Value = row[6].ToString();
                cmd.Parameters.Add("@extfield1", SqlDbType.NVarChar).Value = row[7].ToString();

                try
                {
                    cmd.ExecuteNonQuery();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    Console.WriteLine(ex.Message);
                }

            }
        }

        private async Task<DataTable> GetData(int days)
        {

            clsDatabase _db = new clsDatabase();
            MySqlCommand cmd = new MySqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            DateTime _date = DateTime.Now.AddDays(days);


            ssql = @"SELECT
   uniqueid,
	datetime,  
	clid,
	dst, 
	duration, 
	disposition, 
	calltype, 
	extfield1	
FROM
	cdr_" + _date.ToString("yyyyMM") + @"
WHERE
	datetime BETWEEN '" + _date.ToString("yyyy-MM-dd") + " 00:00' AND '" + _date.ToString("yyyy-MM-dd") + " 23:59'  ";

            // AND (calltype = 'Outbound' or CallType = 'Internal')
            //ssql = @"SELECT * FROM `wpro_gf_entry_meta` WHERE `id` > 0";

            MySqlDataAdapter da = new MySqlDataAdapter();
            using (MySqlConnection connection = new MySqlConnection(_db.ConnectionMySQLPBX()))
            {
                try
                {
                    connection.Open();
                    cmd.Connection = connection;
                    cmd.CommandText = ssql;
                    da.SelectCommand = cmd;
                    da.Fill(dt);
                    Console.WriteLine(dt.Rows.Count);
                }
                catch (MySql.Data.MySqlClient.MySqlException ex) { Console.WriteLine(ex.Message); }
                catch (Exception ex) { Console.WriteLine(ex.Message); }

              Console.WriteLine(dt.Rows.Count);
            }
            return dt;


        }

    }
}
