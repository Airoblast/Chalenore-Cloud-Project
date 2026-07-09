using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI.WebControls;

namespace ZMD_Service
{
    class clsDatabase
    {
        public  SqlConnection CellDbCon = new SqlConnection();
        public  void CloseCellDb()
        {
            if (CellDbCon.State == ConnectionState.Open)
            {
                CellDbCon.Close();

            }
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

        public string ConnectionString()
        {
            return ConnectionStringEvolve();
            //return ConnectionStringChallenore();
        }

        public void InsertRemoteSend(string Cell, string msg, string SendBy,string ConversationID, string msgType, string FileName, string media)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSend
                         (Cell, Msg, EMS, SendBy, ConversationID, Type, FileName, Base64)
VALUES        (@Cell,@Msg, 1,@SendBy,@ConversationID,@Type,@FileName,@Base64)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
               
                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = msg;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = ConversationID;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                cmd.Parameters.Add("@Base64", SqlDbType.NVarChar).Value = media;

                try
                {
                    if (SendBy == "ChatBot")
                    {
                        if (msg.Contains("Just reply with"))
                        {
                            if (checklastchatbot(Cell, "Just reply with") == true)
                            {
                                return;
                            }
                        }
                        if (msg.Contains("Our office hours"))
                        {
                            if (checklastchatbot(Cell, "Our Office hours") == true)
                            {
                                return;
                            }
                        }

                    }
                   cmd.ExecuteNonQuery();
                   
                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);
                    
                }

            }
        }

        public async Task InsertRemoteSend_Meta(string Cell, string msg, string SendBy, string ConversationID, string msgType, string FileName, string media)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSend_Meta
                         (Cell, Msg, EMS, SendBy, ConversationID, Type, FileName, Base64)
VALUES        (@Cell,@Msg, 1,@SendBy,@ConversationID,@Type,@FileName,@Base64)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = msg;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = ConversationID;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                cmd.Parameters.Add("@Base64", SqlDbType.NVarChar).Value = media;

                try
                {
                    if (SendBy == "ChatBot")
                    {
                        if (msg.Contains("Just reply with"))
                        {
                            if (checklastchatbot(Cell, "Just reply with") == true)
                            {
                                return;
                            }
                        }
                        if (msg.Contains("We're currently closed"))
                        {
                            if (checklastchatbot(Cell, "Our Office hours") == true)
                            {
                                return;
                            }
                        }

                    }
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        public void InsertRemoteSendStatements(string Cell, string msg, string SendBy, string ConversationID, string msgType, string FileName, string media)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSend
                         (Cell, Msg, EMS, SendBy, ConversationID, Type, FileName, Base64, Pc)
VALUES        (@Cell,@Msg, 1,@SendBy,@ConversationID,@Type,@FileName,@Base64, 'Yes')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = msg;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = SendBy;
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = ConversationID;
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = msgType;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = FileName;
                cmd.Parameters.Add("@Base64", SqlDbType.NVarChar).Value = media;

                try
                {
                    if (SendBy == "ChatBot")
                    {
                        if (msg.Contains("Just reply with"))
                        {
                            if (checklastchatbot(Cell, "Just reply with") == true)
                            {
                                return;
                            }
                        }
                        if (msg.Contains("Our office hours"))
                        {
                            if (checklastchatbot(Cell, "Our Office hours") == true)
                            {
                                return;
                            }
                        }

                    }
                    cmd.ExecuteNonQuery();

                }
                catch (Exception ex)
                {
                    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        public void InsertRemoteSendTepmplateStatement(string Cell, string Template, string Url)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSendTemplate
                                         (ToNumber, Template, Type, FileURL, FileName, SendBy)
                VALUES        (@ToNumber,@Template,'DOCUMENT',@Url, @FileName, 'AutoStatement')";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@ToNumber", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Template", SqlDbType.NVarChar).Value = Template;
                cmd.Parameters.Add("@Url", SqlDbType.NVarChar).Value = Url;
                cmd.Parameters.Add("@FileName", SqlDbType.NVarChar).Value = "Challenor Finance Statement.pdf";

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

        public void InsertSMSStatement(string Cell, string Msg)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
                @"INSERT INTO RemoteSend
                         (Cell, Msg, SendBy, ConversationID, Type,SendAsSMS,Pc)
VALUES        (@Cell,@Msg,@SendBy, @ConversationID, @Type, @SendAsSMS, @Pc)";
            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;

                cmd.Parameters.Add("@Cell", SqlDbType.NVarChar).Value = Cell;
                cmd.Parameters.Add("@Msg", SqlDbType.NVarChar).Value = Msg;
                cmd.Parameters.Add("@SendBy", SqlDbType.NVarChar).Value = "AutoStatment";
                cmd.Parameters.Add("@ConversationID", SqlDbType.NVarChar).Value = "";
                cmd.Parameters.Add("@Type", SqlDbType.NVarChar).Value = "test";
                cmd.Parameters.Add("@SendAsSMS", SqlDbType.NVarChar).Value = "True";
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


        private bool checklastchatbot(string cell, string message)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";
            //if (Cell.StartsWith("27"))
            //{
            //    Cell = Cell.Substring(2, Cell.Length - 2);
            //}
            //if (Cell.StartsWith("0"))
            //{
            //    Cell = Cell.Substring(1, Cell.Length - 1);
            //}

            ssql = @"SELECT         Cell, SendBy, MAX(DateCreated) AS Expr1, DATEDIFF(MINUTE, MAX(DateCreated), GETDATE()) AS DateDiff
FROM            dbo.RemoteSend_Meta
WHERE        (SendBy = 'ChatBot') AND (Cell = '" + cell + "') AND (Msg LIKE N'%" + message + @"%')
GROUP BY  Cell, SendBy";



            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                da.SelectCommand = cmd;
                da.Fill(dt);

            }

            if(dt.Rows.Count == 0)
            {
                return false;
            }
            if (Convert.ToInt64(dt.Rows[0][3].ToString()) >= 20)
            {
                return false;
            }
            return true;
        }


        public string ConnectionStringEvolve()
        {
            try
            {
                string exeDirectory = AppContext.BaseDirectory;
                string fileName = "Connection.dll";
                string fullPath = Path.Combine(exeDirectory, fileName);

                // 1. Read all lines into a string array
                string[] allLines = File.ReadAllLines(fullPath);

                // 2. Check if the file actually has at least 2 lines to avoid crashing
                if (allLines.Length >= 1)
                {
                    // 3. Get the second line (Index 1)
                    string row = allLines[0];
                    return row;
                }
                else
                {
                    Console.WriteLine("The file does not have a second row.");
                }
            }
            catch (IOException e)
            {
                Console.WriteLine("The file could not be read:");
                Console.WriteLine(e.Message);
                WriteToEventLog(e.Message);
            }
           
            return "";
            return @"Data Source=41.76.214.177;Initial Catalog=SMSWizard;;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;Encrypt=false";
        }

        public string ConnectionStringEvolveCF()
        {
            return @"Data Source=41.76.214.177;Initial Catalog=SMSWizard;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;Encrypt=false";
        }

        public string ConnectionStringChallenore()
        {
            return @"Data Source=41.76.214.177;Initial Catalog=SMSWizard;;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;Encrypt=false";
        }

        public string ConnectionStringFurnatureVibe()
        {
            return @"Data Source=41.76.214.177;Initial Catalog=FurnatureVibe;;Persist Security Info=True;User ID=SMSWizardREST;Password=cmtmCC#0321;Connection Timeout=15;Connection Lifetime=0;Min Pool Size=0;Max Pool Size=100;Pooling=true;Encrypt=false";
        }

        public string ConnectionMySQL()
        {
            return @"server = sql42.jnb2.host-h.net; port = 3306; user = challxwbvj_5; password = MLMzviJEs98; database = challxwbvj_db5";
        }

        public string ConnectionChalfinMySQL()
        {
            return @"server = sql23.jnb2.host-h.net; port = 3306; user = challxwbvj_3; password = HSgMuwi8; database = challxwbvj_db3_API";
        }

        public string ConnectionMySQLFV()
        {
            return "server=furniturevibe.co.za;uid=furnvibe_Gforms;pwd=Eoi7m0o!A69S@Q;database=furnvibe_gforms";
            //return @"server = furniturevibe.co.za; port = 3306; user = furnvibe_Gforms; password = Eoi7m0o!A69S@Q; database = furnvibe_gforms";
        }

        public string ConnectionMySQLFVWeb()
        {
            return "server=furniturevibe.co.za;uid=furnvibe_wp251;pwd=2(pu8S7gv@;database=furnvibe_wp251";
            //return @"server = furniturevibe.co.za; port = 3306; user = furnvibe_Gforms; password = Eoi7m0o!A69S@Q; database = furnvibe_gforms";
        }

        public string ConnectionMySQLPBX()
        {
            return "server=challenorfinance.cloudpbx.vivatelecoms.co.za;port=12012;uid=challenor123;pwd=Password123;database=cdr";
            //return @"server = furniturevibe.co.za; port = 3306; user = furnvibe_Gforms; password = Eoi7m0o!A69S@Q; database = furnvibe_gforms";
        }

        public void ConnectCellDb()
        {
           
            try
            {
                if (CellDbCon.State == ConnectionState.Closed)
                {
                    CellDbCon.ConnectionString = ConnectionString();
                    CellDbCon.Open();

                }
            }
            catch (Exception EX)
            {
                WriteToEventLog("ConnectCellDb " + EX.Message + " Chalenore");
               // throw;
            }

        }

        public bool Runq(string stringtorun)
        {
            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();
            DataTable table = new DataTable();

            using (SqlConnection connection = new SqlConnection(ConnectionString()))
            {
                connection.Open();
                SqlCommand strquerry = new SqlCommand(stringtorun, connection);
                //TextBox1.Text = stringtorun
                strquerry.ExecuteNonQuery();
                return true;
            }
        }


        public bool RunqEvolveCF(string stringtorun)
        {
            SqlCommand cmd = new SqlCommand();
            SqlDataAdapter adapter = new SqlDataAdapter();
            DataTable table = new DataTable();

            using (SqlConnection connection = new SqlConnection(ConnectionStringEvolveCF()))
            {
                connection.Open();
                SqlCommand strquerry = new SqlCommand(stringtorun, connection);
                //TextBox1.Text = stringtorun
                strquerry.ExecuteNonQuery();
                return true;
            }
        }
        public string Get_NextNo(string t, string p, long l)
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

        public string CheckDb()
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

        public DateTime UnixTimeStampToDateTime(double unixTimeStamp)
        {
            // Unix timestamp is seconds past epoch
            DateTime DateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, System.DateTimeKind.Utc);
            DateTime = DateTime.AddSeconds(unixTimeStamp).ToLocalTime();
            return DateTime;
        }
        public  string WriteToEventLog(string Entry, string AppName = "Chalenore Finance MSG Service", EventLogEntryType EventType = EventLogEntryType.Information, string LogName = "Application")
        {

            EventLog objEventLog = new EventLog();

            try
            {
                //Register the App as an Event Source

                if (!EventLog.SourceExists(AppName))
                {
                    EventLog.CreateEventSource(AppName, LogName);
                }

                objEventLog.Source = AppName;

                //WriteEntry is overloaded; this is one
                //of 10 ways to call it
                objEventLog.WriteEntry(Entry, EventType);
                return "true";
            }
            catch (Exception )
            {
                Console.WriteLine(Entry);
                return "false";

            }
        }


    }
}
