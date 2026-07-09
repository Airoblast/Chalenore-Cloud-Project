using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;

namespace SMSWizardServiceCloud.Classes
{
    internal class cls_FurnitureVibe
    {
        public async Task Start()
        {
            DataTable dt = await GetFVData();
            Console.WriteLine(dt.Rows.Count.ToString());
            foreach (DataRow row in dt.Rows)
            {
               // Console.WriteLine();
               if(await AddToChalenore(row) == true)
                {
                    await UpdateChalenore(row);
                }
                
            }
        }

        public Task<DataTable> GetFVData()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql = @"SELECT application_type, employer, surname, occupation, permanent_contract, firstname1, nettsalary, rsa_id, months_employed, date_of_birth, owner_tenant, address1, address2, Suburb, city, province, postcode, country, loan_amount, applicant_email, phone_work_area_code, phone_work_number, phone_home_area_code, phone_home_number, marital_status, phone_cell, dealer_email_customer, sex, spouse_employed, marketing_question, store_name, sales_person, contact_number, dealership_email, dealer_code, created_by, entry_id, entry_date FROM loanApplications_internal  WHERE date_pulled IS NULL";

            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionStringFurnatureVibe()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
                return Task.FromResult(dt);
            }
            return Task.FromResult<DataTable>(null);
        }

        public async Task<bool> AddToChalenore(DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            MySqlCommand cmd = new MySqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO loanApplications_internal(application_type, employer, surname, occupation, permanent_contract, firstname1, nettsalary, rsa_id, months_employed, date_of_birth, owner_tenant, address1, address2, Suburb, city, province, postcode, country, loan_amount, applicant_email, phone_work_area_code, phone_work_number, phone_home_area_code, phone_home_number, marital_status, phone_cell, dealer_email_customer, sex, spouse_employed, marketing_question, store_name, sales_person, contact_number, dealership_email, dealer_code, created_by, entry_date) 
		VALUES (?application_type,?employer,?surname,?occupation,?permanent_contract,?firstname1,
                ?nettsalary,?rsa_id,?months_employed,?date_of_birth,?owner_tenant,?address1,
                ?address2, ?Suburb,?city,?province,?postcode,?country,?loan_amount_dealer,?applicant_email,
                ?phone_work_area_code,?phone_work_number,?phone_home_area_code,?phone_home_number,?marital_status,
                ?phone_cell,?dealer_email_customer,?sex,?spouse_employed,?marketing_question,
                ?store_name,?sales_person,?contact_number,?dealership_email,?dealer_code, ?created_by, ?entry_date)";
            MySqlDataAdapter da = new MySqlDataAdapter();
            using (MySqlConnection connection = new MySqlConnection(_db.ConnectionChalfinMySQL()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add(new MySqlParameter("?application_type", row[0].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?employer", row[1].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?surname", row[2].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?occupation", row[3].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?permanent_contract", row[4].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?firstname1", row[5].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?nettsalary", row[6].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?rsa_id", row[7].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?months_employed", row[8].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?date_of_birth", row[9].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?owner_tenant", row[10].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?address1", row[11].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?address2", row[12].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?Suburb", row[13].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?city", row[14].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?province", row[15].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?postcode", row[16].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?country", row[17].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?loan_amount_dealer", row[18].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?applicant_email", row[19].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?phone_work_area_code", row[20].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?phone_work_number", row[21].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?phone_home_area_code", row[22].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?phone_home_number", row[23].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?marital_status", row[24].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?phone_cell", row[25].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?dealer_email_customer", row[26].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?sex", row[27].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?spouse_employed", row[28].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?marketing_question", row[29].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?store_name", "FURNITURE VIBE ONLINE"));
                cmd.Parameters.Add(new MySqlParameter("?sales_person", "MARK"));
                cmd.Parameters.Add(new MySqlParameter("?contact_number", "0825636108"));
                cmd.Parameters.Add(new MySqlParameter("?dealership_email", "credit@furniturevibe.co.za"));
                cmd.Parameters.Add(new MySqlParameter("?dealer_code", "00418"));
                cmd.Parameters.Add(new MySqlParameter("?created_by", row[35].ToString()));
                //cmd.Parameters.Add(new MySqlParameter("?entry_id", SqlDbType.String).Value = row[36].ToString()));
                cmd.Parameters.Add(new MySqlParameter("?entry_date", DateTime.Now));
                try
                {
                   cmd.ExecuteNonQuery();
                    return true;

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;

                }

            }
        }

        public async Task<bool> UpdateChalenore(DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE loanApplications_internal
SET date_pulled = getdate()
WHERE entry_id = " + row[36].ToString() + ";";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionStringFurnatureVibe()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                try
                {
                    cmd.ExecuteNonQuery();
                    return true;

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;

                }

            }
        }

        public async Task<bool> UpdateFVAsDone(DataRow row)
        {
            clsDatabase _db = new clsDatabase();
            MySqlCommand cmd = new MySqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE loanApplications_internal
SET Synced = '"+ DateTime.Now +@"'
WHERE entery_id = "+ row[36].ToString() +";";
            MySqlDataAdapter da = new MySqlDataAdapter();
            using (MySqlConnection connection = new MySqlConnection(_db.ConnectionMySQLFV()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
               
                try
                {
                    cmd.ExecuteNonQuery();
                    return true;

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    return false;

                }

            }
        }





    }


}
