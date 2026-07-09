using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes.FurnatureVibe
{
    internal class cls_getApplications
    {
        public async Task Start()
        {
            DataTable data = await GetData();
            foreach (DataRow row in data.Rows)
            {
                AddToDB(row);
            }
          await  AddToLoanApplicatiions();
        }

        private async Task<DataTable> GetData()
        {

            clsDatabase _db = new clsDatabase();
            MySqlCommand cmd = new MySqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT * FROM `wpro_gf_entry_meta` WHERE `entry_id` > " + await getmaxno() + "";
            //ssql = @"SELECT * FROM `wpro_gf_entry_meta` WHERE `id` > 0";

            MySqlDataAdapter da = new MySqlDataAdapter();
            using (MySqlConnection connection = new MySqlConnection(_db.ConnectionMySQLFVWeb()))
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
                         ( form_ID, entry_id, meta_key, meta_value)
VALUES        (@Form_ID,@Entry_ID,@Meta_Key,@Meta_Value)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionStringFurnatureVibe()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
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


        private async Task AddToLoanApplicatiions()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"select '' as [Appliction Type], [11] as [Employer], [1] as [Surname], [25] as Ocupation, [13] as [Permanent_Contract], [2] as Firstname, [16] as netsallery, [21],[27],[9],[18],
[15.1], [15.2], [69], [66], [67], [68], 'South Africa' as country  ,  [40], [20], [31], [28], '' as homecode, [29], [19], [30], [37], [10], [36], [35], [5], [6] ,[7],[8], [38], '' as createdby, Entry_ID, GetDATE() as datecreated, null as datepuled, '' as dealername, '' as refno
into #r1
from
(
  select [entry_id], [meta_value],[meta_key]
  from [dbo].[Web_Dealers]
) d
pivot
(
  MAX([meta_value])
  for [meta_key] in ( [11], [1], [25], [13], [2], [16], [21],[27],[9],[18], [15.1], [15.2], [69], [66], [67], [68], [40], [20], [31], [28], [32], [29], [19], [30], [37], [10], [36], [35], [5], [6] ,[7],[8], [38])
) piv
order by entry_id

insert into loanApplications_internal
select * from #r1

drop table #r1
delete from Web_Dealers";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionStringFurnatureVibe()))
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

        private async Task<string> getmaxno()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";




            ssql = @"SELECT        MAX(entry_id) AS Expr1
FROM            loanApplications_internal";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionStringFurnatureVibe()))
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
