using Newtonsoft.Json;
using RestSharp;
using SMSWizardServiceNew.Classes;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZMD_Service;
using SMSWizardServiceCloud.Models;

namespace SMSWizardServiceCloud.Classes.Groups
{
    internal class clsGroups
    {
        public async Task start()
        {
            //if (await CheckGroups())
            //{
                await getgroups();
           // }

        }

        private async Task<bool> CheckGroups()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT *
FROM            Groups
";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
            }

            if (dt.Rows.Count > 0)
            {
                return false;
            }
            else
            {
                return true;
            }
        }
        private async Task getgroups()
        {
            var options = new RestClientOptions("https://gate.whapi.cloud/groups?count=100");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "application/json");
            request.AddHeader("authorization", "Bearer " + clsGlobals.ChannelToken + "");


            var response = await client.GetAsync(request);
            var MyData = new _Groups();
            MyData = JsonConvert.DeserializeObject<_Groups>(response.Content);
            MarkDelGroup();
            foreach (var group in MyData.groups)
            {
                //Console.WriteLine(group.id);
                if (await CheckGroup(group) == false)
                {
                    AddGroup(group);
                    if (await getGroupIcon(group.id))
                    {
                        UpdateGroup(group, true);
                    }
                }
                else
                {

                    if (await getGroupIcon(group.id))
                    {
                        UpdateGroup(group, true);
                    }
                    else
                    {
                        UpdateGroup(group, false);
                    }

                }
            }

        }

        private async Task<bool> getGroupIcon(string GroupID)
        {
            var options = new RestClientOptions("https://gate.whapi.cloud/groups/" + GroupID + "/icon");
            var client = new RestClient(options);
            var request = new RestRequest("");
            request.AddHeader("accept", "image/png");
            request.AddHeader("authorization", "Bearer " + clsGlobals.ChannelToken + "");
            var response = await client.GetAsync(request);
            byte[] bytes1 = response.RawBytes;
            if (bytes1.Length > 0)
            {
                using (MemoryStream ms = new MemoryStream(bytes1))
                {

                    using (FileStream file = new FileStream(@"C:\Hosting\ChallenorFinance\ChallenoreSMSWizard\wwwroot\images\Groups\" + GroupID + ".jpg", FileMode.Create, System.IO.FileAccess.Write))
                    {
                        byte[] bytes = new byte[ms.Length];
                        ms.Read(bytes, 0, (int)ms.Length);
                        file.Write(bytes, 0, bytes.Length);
                        ms.Close();
                        return true;
                    }



                }
            }
            return false;
        }

        private void AddGroup(_Group _group)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO Groups
                         (id, name, type, timestamp, not_spam, Deleted)
VALUES        (@ID,@Name,@Type,@timeStamp,@Not_Spam, 'false')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _group.id;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _group.name;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _group.type;
                cmd.Parameters.Add("@timeStamp", SqlDbType.DateTime).Value = _db.UnixTimeStampToDateTime(_group.timestamp);
                cmd.Parameters.Add("@Not_Spam", SqlDbType.NVarChar).Value = _group.not_spam;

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

        private void UpdateGroup(_Group _group, bool Icon)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       Groups
SET                name = @Name, type = @Type, timestamp = @timeStamp, not_spam = @Not_Spam,Deleted = 'false', Avatar = @Avatar
WHERE        (id = @ID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _group.id;
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar).Value = _group.name;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = _group.type;
                cmd.Parameters.Add("@timeStamp", SqlDbType.DateTime).Value = _db.UnixTimeStampToDateTime(_group.timestamp);
                cmd.Parameters.Add("@Not_Spam", SqlDbType.NVarChar).Value = _group.not_spam;
                if (Icon)
                {
                    cmd.Parameters.Add("@Avatar", SqlDbType.NVarChar).Value = @"https://smswizard.challenorfinance.co.za/images/groups/" + _group.id + ".jpg";
                    //Console.WriteLine(@"https://smswizard.challenorfinance.co.za/images/groups/" + _group.id + ".jpg");
                }
                else
                {
                    cmd.Parameters.Add("@Avatar", SqlDbType.NVarChar).Value = @"https://smswizard.challenorfinance.co.za/images/groups/noicon.webp";
                }
                try
                {
                    cmd.ExecuteNonQuery();

                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.ToString());
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private void MarkDelGroup()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"UPDATE       Groups
SET                Deleted = 'true'";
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
        private async Task<bool> CheckGroup(_Group _group)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"SELECT        id, name, type, timestamp, not_spam
FROM            Groups
WHERE        (id = @ID)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.Parameters.Add("@ID", SqlDbType.NVarChar).Value = _group.id;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);
            }

            if (dt.Rows.Count > 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
