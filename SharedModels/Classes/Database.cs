using SharedModels.Model;

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace SharedModels.Classes
{
   public class clsDatabase_Shared
    {
        private readonly AppSettings _mySettings;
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
           // return _mySettings.SMSWizard_Connection;
            return @"Data Source=41.76.214.177;Initial Catalog=SMSWizard;;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;Encrypt=false";
        }


        public double CalculatePmtOld(double annualInterestRate, int numberOfPayments, double loanAmount)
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
                return (-numerator / denominator) - 69; // Return negative as PMT represents an outflow
            }
        }

        public double CalculatePmt(double annualInterestRate, int numberOfPayments, double loanAmount)
        {
            // Convert annual interest rate to monthly rate
            double monthlyRate = (annualInterestRate / 100) / 12;
            double pmtResult;

            // Calculate PMT using the formula
            if (monthlyRate == 0)
            {
                // Handle zero interest rate case
                pmtResult = -loanAmount / numberOfPayments;
            }
            else
            {
                double numerator = monthlyRate * loanAmount;
                double denominator = 1 - Math.Pow(1 + monthlyRate, -numberOfPayments);

                // Calculate the standard result
                pmtResult = (-numerator / denominator) - 69;
            }

            // Check if the result has no decimal value (i.e., it is a whole number)
            if (pmtResult % 1 == 0)
            {
                pmtResult += 1;
            }

            return pmtResult;
        }


        public DateTime UnixTimeStampToDateTime(double unixTimeStamp)
        {
            // Unix timestamp is seconds past epoch
            DateTime dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
            dateTime = dateTime.AddSeconds(unixTimeStamp).ToLocalTime();
            return dateTime;
        }

        public  string Runq(string stringtorun)
        {

            using (SqlConnection connection = new SqlConnection(ConnectionString()))
            {
                connection.Open();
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

        public double CalculatePreApprovalAmount(double monthlyPayment, double annualInterestRate, int termInMonths)
        {
            // Handle a 0% interest rate loan (edge case)
            if (annualInterestRate == 0)
            {
                return monthlyPayment * termInMonths;
            }

            // Convert annual percentage rate to a monthly decimal rate
            double monthlyRate = (annualInterestRate / 100) / 12;

            // Calculate the power term: (1 + r)^-n
            double powerTerm = Math.Pow(1 + monthlyRate, -termInMonths);

            // Calculate the PV using the formula
            double presentValue = monthlyPayment * ((1 - powerTerm) / monthlyRate);

            return presentValue;
        }
    }
}
