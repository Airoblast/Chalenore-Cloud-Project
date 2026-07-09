using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Configuration;
using System.Data.Common;
using System.Data.SqlClient;
using System.Security.Cryptography;

using System.Threading;

namespace DataBase
{
    public class clsDatabase
    {
        public static AsyncLocal<string> CurrentUserID = new AsyncLocal<string>();

        public SqlConnection CellDbCon = new SqlConnection();
        public  void CloseCellDb()
        {
            if (CellDbCon.State == ConnectionState.Open)
            {
                CellDbCon.Close();

            }
        }
        
        public string ConnectionString()
        {
            try
            {
                string fileContents = File.ReadAllText(@"Connection.dll");
                return fileContents;
                Console.WriteLine(fileContents);
            }
            catch (IOException e)
            {
                Console.WriteLine("The file could not be read:");
                Console.WriteLine(e.Message);
            }
            return "";
            return @"Data Source=41.76.214.177;Initial Catalog=SMSWizard;;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;Encrypt=false";
        }

        public DateTime UnixTimeStampToDateTime(double unixTimeStamp)
        {
            // Unix timestamp is seconds past epoch
            DateTime dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
            dateTime = dateTime.AddSeconds(unixTimeStamp).ToLocalTime();
            return dateTime;
        }



        private void SetAuditUser(SqlConnection connection)
        {
            string userId = CurrentUserID.Value ?? "System";
            using (SqlCommand cmd = new SqlCommand("EXEC sp_set_session_context @key=N'UserID', @value=@UserID", connection))
            {
                cmd.Parameters.AddWithValue("@UserID", userId);
                cmd.ExecuteNonQuery();
            }
        }

        public  string Runq(string stringtorun)
        {

            using (SqlConnection connection = new SqlConnection(ConnectionString()))
            {
                connection.Open();
                SetAuditUser(connection);
                try
                {
                    SqlCommand strquerry = new SqlCommand(stringtorun, connection);
                    strquerry.CommandTimeout = 3600;
                    strquerry.ExecuteNonQuery();
                    WriteToEventLog("Write To DB Code " + stringtorun);
                }
                catch (SqlException ex)
                {
                    WriteToEventLog("Write To DB Error " + ex.Message);
                    WriteToEventLog("Write To DB Code " + stringtorun);
                    return ex.Message;
                }
            }
            return "0";
        }

        public  string Get_NextNo(string t, string p, long l)
        {
            //Format next document number
            //t=which sequence field to reference
            //p=number prefix

            long n = 0;
            string s = null;
            n = 0;
            s = "";



            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();
            DataTable table = new DataTable();

            using (SqlConnection connection = new SqlConnection(ConnectionString()))
            {
                connection.Open();
                SetAuditUser(connection);
                cmd.Connection = connection;
                cmd.CommandText = "SELECT        * FROM            [SEQNUMBERS]";
                adapter.SelectCommand = cmd;
                adapter.Fill(table);

                n = Convert.ToInt32(table.Rows[0][t].ToString()) + 1;
                //table.Rows(0).Item(t) = n

                string stringtorun = null;
                stringtorun = ("UPDATE [SEQNUMBERS] Set " + t + " = " + n + "");
                SqlCommand strquerry = new SqlCommand(stringtorun, connection);
                //TextBox1.Text = stringtorun
                strquerry.ExecuteNonQuery();


                s = Convert.ToString(n);
                n = s.Length;
                while (n < l)
                {
                    s = "0" + s;
                    n = n + 1;
                }
                s = p + s;
                return s;
            }

                //ShowProcess("Generating Item Information...")
          

        }

        public string Get_NextNoCF(string t, string p, long l)
        {
            //Format next document number
            //t=which sequence field to reference
            //p=number prefix

            long n = 0;
            string s = null;
            n = 0;
            s = "";



            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();
            DataTable table = new DataTable();

            using (SqlConnection connection = new SqlConnection(ConnectionString()))
            {
                connection.Open();
                SetAuditUser(connection);
                cmd.Connection = connection;
                cmd.CommandText = "SELECT        * FROM            [SEQNUMBERS]";
                adapter.SelectCommand = cmd;
                adapter.Fill(table);

                n = Convert.ToInt32(table.Rows[0][t].ToString()) + 1;
                //table.Rows(0).Item(t) = n

                string stringtorun = null;
                stringtorun = ("UPDATE [SEQNUMBERS] Set " + t + " = " + n + "");
                SqlCommand strquerry = new SqlCommand(stringtorun, connection);
                //TextBox1.Text = stringtorun
                strquerry.ExecuteNonQuery();


                s = Convert.ToString(n);
                n = s.Length;
                while (n < l)
                {
                    s = "0" + s;
                    n = n + 1;
                }
                s = p + s;
                return s;
            }

            //ShowProcess("Generating Item Information...")


        }

        public  string CheckDb()
        {
            if (CellDbCon.State == ConnectionState.Open)
            {
                return "0";
            }
            else
            {
                return "1";
            }

        }

        public  string WriteToEventLog(string Error)
        {

            StreamWriter owrite;
            // Dim owrite As StreamWriter
            DateTime dt = DateTime.Now;
            string root = @"\hosting\ChallenorFinance\WebHookLogs\" + dt.Year + @"\" + dt.Month + @"\" + dt.Day + @"\";
            if (Directory.Exists(root))
            {
                //Directory.CreateDirectory(root);
            }
            else
            {
                Directory.CreateDirectory(root);
            }

            owrite = new StreamWriter(root + "DBLog.log", true);

            owrite.WriteLine(DateTime.Now + "|" + Error);

            owrite.Close();
            return "";
        }

        public string WriteToEventLogMeta(string Error)
        {

            StreamWriter owrite;
            // Dim owrite As StreamWriter
            DateTime dt = DateTime.Now;
            string root = @"\hosting\ChallenorFinance\WebHookLogsMeta\" + dt.Year + @"\" + dt.Month + @"\" + dt.Day + @"\";
            if (Directory.Exists(root))
            {
                //Directory.CreateDirectory(root);
            }
            else
            {
                Directory.CreateDirectory(root);
            }

            owrite = new StreamWriter(root + "DBLog.log", true);

            owrite.WriteLine(DateTime.Now + "|" + Error);

            owrite.Close();
            return "";
        }

        public string WriteToEventLogAmplifin(string Error)
        {

            StreamWriter owrite;
            // Dim owrite As StreamWriter
            DateTime dt = DateTime.Now;
            string root = @"\hosting\ChallenorFinance\AmplifinLogs\" + dt.Year + @"\" + dt.Month + @"\" + dt.Day + @"\";
            if (Directory.Exists(root))
            {
                //Directory.CreateDirectory(root);
            }
            else
            {
                Directory.CreateDirectory(root);
            }

            owrite = new StreamWriter(root + "AmplifinLog.log", true);

            owrite.WriteLine(DateTime.Now + "|" + Error);

            owrite.Close();
            return "";
        }

        public string WriteToEventLogREST(string Error)
        {

            StreamWriter owrite;
            // Dim owrite As StreamWriter
            DateTime dt = DateTime.Now;
            string root = @"\hosting\ChallenorFinance\RESTLogs\" + dt.Year + @"\" + dt.Month + @"\" + dt.Day + @"\";
            if (Directory.Exists(root))
            {
                //Directory.CreateDirectory(root);
            }
            else
            {
                Directory.CreateDirectory(root);
            }

            owrite = new StreamWriter(root + "DBLog.log", true);

            owrite.WriteLine(DateTime.Now + "|" + Error);

            owrite.Close();
            return "";
        }

        public string CalculateMD5Hash(string input)
        {
            // To calculate MD5 hash from an input string
            MD5 md5 = MD5.Create();
            byte[] inputBytes = Encoding.ASCII.GetBytes(input);

            byte[] hash = md5.ComputeHash(inputBytes);

            // convert byte array to hex string
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < hash.Length; i++)
            {
                //to make hex string use lower case instead of uppercase add parameter "X2"
                sb.Append(hash[i].ToString("X2"));
            }
            return sb.ToString();
        }

        public static double CalculatePmt(double annualInterestRate, int numberOfPayments, double loanAmount)
        {
            // Convert annual interest rate to monthly rate
            double monthlyRate = (annualInterestRate / 100) / 12;

            // Calculate PMT using the formula
            if (monthlyRate == 0)
            {
                return -loanAmount / numberOfPayments; // Handle zero interest rate case
            }
            else
            {
                double numerator = monthlyRate * loanAmount;
                double denominator = 1 - Math.Pow(1 + monthlyRate, -numberOfPayments);
                return -numerator / denominator; // Return negative as PMT represents an outflow
            }
        }

    }
}
