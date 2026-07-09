using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using MySql.Data.MySqlClient;

namespace SMSWizardServiceCloud.Classes.Web_Dealers
{
    internal class cls_GetWebDealers
    {
        public async Task Start()
        {
          DataTable data = await GetData();
            foreach (DataRow row in data.Rows)
            {
                AddToDB(row);
            }
        }

        private async Task<DataTable> GetData()
        {
           
            clsDatabase _db = new clsDatabase();
            MySqlCommand cmd = new MySqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT * FROM `c8a_gf_entry_meta` WHERE `id` > "+ await getmaxno() + " AND `form_id` = 3";


            MySqlDataAdapter da = new MySqlDataAdapter();
            using (MySqlConnection connection = new MySqlConnection(_db.ConnectionMySQL()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            return dt;
          

        }


        private void AddToDB(DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Web_Dealers
                         (id, form_ID, entry_id, meta_key, meta_value)
VALUES        (@ID,@Form_ID,@Entry_ID,@Meta_Key,@Meta_Value)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = row[0].ToString();
                cmd.Parameters.Add("@Form_ID", SqlDbType.NVarChar).Value = row[1].ToString();
                cmd.Parameters.Add("@Entry_ID", SqlDbType.NVarChar).Value = row[2].ToString();
                cmd.Parameters.Add("@Meta_Key", SqlDbType.NVarChar).Value = row[3].ToString();
                cmd.Parameters.Add("@Meta_Value", SqlDbType.NVarChar).Value = row[4].ToString();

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

        private async Task<string> getmaxno()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

           


            ssql = @"SELECT        MAX(id) AS Expr1
FROM            Web_Dealers";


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

    }
}
