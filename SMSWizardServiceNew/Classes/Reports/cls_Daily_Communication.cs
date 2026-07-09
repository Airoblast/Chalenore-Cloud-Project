using Pop3EmailReader;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit;
using MimeKit;
using System.Security.Authentication;
using System.Data;
using System.Data.SqlClient;
using ZMD_Service;
using System.IO;
using DocumentFormat.OpenXml.Bibliography;
using SMSWizardServiceCloud.dto;
using System.Data.OleDb;
using System.Globalization;
using SMSWizardServiceNew.Classes;

namespace SMSWizardServiceCloud.Classes.Reports
{
    internal class cls_Daily_Communication
    {
        public async Task Start()
        {
            clsDatabase _db = new clsDatabase();
            _db.WriteToEventLog("Daily Communication Started");
            try
            {
                //int i = -39;
                //for (i = -39; i < -1; i++)
                //{
                //    DataTable _dt1 = await Users();
                //    foreach (DataRow row in _dt1.Rows)
                //    {
                //        cls_UserPBXData cls_UserPBXData = new cls_UserPBXData();
                //        DateTime _date1 = DateTime.Now.AddDays(i);
                //        cls_UserPBXData = await getPBXData(row[0].ToString(), _date1);
                //        await UpdatePBX(row[0].ToString(), cls_UserPBXData, _date1);
                //    }

                //    Console.WriteLine(i.ToString());
                //}
                


                DataTable _dt = await Users();
                DirectoryInfo di = new DirectoryInfo(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\");
                DateTime _date = DateTime.Now.AddDays(0);


                foreach (DataRow row in _dt.Rows)
                {
                    int Value = 0;
                    cls_UserPBXData cls_UserPBXData = new cls_UserPBXData();
                    await Add_DailyStatLine(row[0].ToString(), _date);
                    try
                    {

                        Value = await GetSentMailsFromMailboxAsync(row[1].ToString(), row[2].ToString(), _date);


                        await UpdateEmails(row[0].ToString(), Value, _date);
                    }
                    catch (Exception ex)
                    {

                        _db.WriteToEventLog(ex.Message);

                    }

                    Value = await getSMSes(row[0].ToString(), _date);
                    await UpdateSMS(row[0].ToString(), Value, _date);
                    Value = await getWhatsApps(row[0].ToString(), _date);
                    await UpdateWhatsApp(row[0].ToString(), Value, _date);
                    try
                    {
                        cls_UserPBXData = await getPBXData(row[0].ToString(), _date);
                        await UpdatePBX(row[0].ToString(), cls_UserPBXData, _date);
                    }
                    catch
                    {

                    }


                    Value = 0;
                    foreach (var fi in di.GetFiles("*.*"))
                    {
                        if (fi.Name.Contains("Creditors_Message_Counters_SLS9"))
                            Value = Value + await ProcessFileFile1(fi.Name, row[3].ToString());

                        if (fi.Name.Contains("Debtors_Message_Counters_SLS9"))
                            Value = Value + await ProcessFileFile1(fi.Name, row[3].ToString());
                    }
                    if (Value != 0) {
                        await UpdateComments(row[0].ToString(), Value, _date);
                    }

                    Value = 0;
                }
                DateTime _dy = DateTime.Now.AddDays(-1);
                foreach (var fi in di.GetFiles("*.*"))
                {
                    MoveFiles(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\", @"C:\Hosting\ChallenorFinance\ReportData\DoneProcessing\DailyCommunication", fi.Name);

                }
            }
            catch(Exception ex)
            {
                _db.WriteToEventLog(ex.Message);
                Console.WriteLine(ex.Message);
            }
           

        }


        public async Task StartCall()
        {
            int i = -40;
            for (i = -40; i < 1; i++)
            {
                DateTime _date = DateTime.Now.AddDays(i);
                DataTable _dt = await Users();


                foreach (DataRow row in _dt.Rows)
                {
                    int Value = 0;
                    cls_UserPBXData cls_UserPBXData = new cls_UserPBXData();

                    try
                    {
                        cls_UserPBXData = await getPBXData(row[0].ToString(), _date);
                        await UpdatePBX(row[0].ToString(), cls_UserPBXData, _date);
                    }
                    catch
                    {

                    }


                    Value = 0;
                }
            }
           
           
        }


        private async Task<int> ProcessFileFile1(string FileName, string User)
        {
            //int[] fieldLengths = { 7, 40, 18, 56, 10 };

            //DataTable _dt = await ExtractFixedWidthDataFile1(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\" + FileName, fieldLengths);
            DataTable _dt = await GetDataTableFromCsv(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\" + FileName, false);
            // string Month = await ExtractMonth(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\" + FileName);
            //string year = await ExtractYear(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\" + FileName);
            int i = 0;
            int value = 0;
            foreach (DataRow row in _dt.Rows)
            {
                if (i >= 9)
                {
                    if (User == row[0].ToString())
                    {
                        if (User == "tracy" && row[0].ToString() == "mike")
                        {
                            if (row[1].ToString() != "")
                            {

                                value = Convert.ToInt16(row[1].ToString());
                            }
                        }
                        else
                        {
                            if (row[1].ToString() != "")
                            {

                                value = Convert.ToInt16(row[1].ToString());
                            }
                        }
                            
                    }
                    // await AddToDB(Month, year, row[1].ToString(), row[2].ToString(), row[3].ToString(), row[4].ToString(), "01-" + Month + "-" + year);
                }
                i++;
            }
            return value;



            Console.WriteLine("Dataadded");
        }
        private async Task<int> ProcessFileFile2(string FileName, string User)
        {
            int[] fieldLengths = { 10, 6 };

            DataTable _dt = await ExtractFixedWidthDataFile2(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\" + FileName, fieldLengths);
            // string Month = await ExtractMonth(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\" + FileName);
            //string year = await ExtractYear(@"C:\Hosting\ChallenorFinance\ReportData\ToProcess\DailyCommunication\" + FileName);
            int i = 0;
            int value = 0;
            foreach (DataRow row in _dt.Rows)
            {
                if (i >= 9)
                {
                    if (User == row[0].ToString())
                    {
                        if(User == "tracy" && row[0].ToString() == "mike")
                        {
                            value = value + Convert.ToInt32(row[1].ToString());
                        }
                        else
                        {
                            value = Convert.ToInt32(row[1].ToString());
                        }


                           
                        
                    }
                    // await AddToDB(Month, year, row[1].ToString(), row[2].ToString(), row[3].ToString(), row[4].ToString(), "01-" + Month + "-" + year);
                }
                i++;
            }
            return value;



            Console.WriteLine("Dataadded");
        }

        private async Task<int> getSMSes(string User, DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT        SendBy, COUNT(Msg) AS Expr1
FROM            RemoteSend
WHERE      (SendBy = @User) AND (DateCreated BETWEEN CONVERT(DATETIME, @DateFrom, 102) AND CONVERT(DATETIME, @DateTo, 102))
GROUP BY SendBy";





            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                DateTime _d = _date.AddDays(-1);
                DateTime _dt = _date.AddDays(0);
                cmd.Parameters.Add("@User", SqlDbType.VarChar).Value = User;
                cmd.Parameters.Add("@DateFrom", SqlDbType.VarChar).Value = _d.ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@DateTo", SqlDbType.VarChar).Value = _dt.ToString("yyyy-MM-dd");
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            try
            {
                return Convert.ToInt16(dt.Rows[0][1].ToString());
            }
            catch (Exception ex)
            {
                return 0;
            }

        }

        private async Task<int> getWhatsApps(string User, DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT        SendBy, COUNT(Msg) AS Expr1
FROM            RemoteSend_Meta
WHERE      (SendBy = @User) AND (DateCreated BETWEEN CONVERT(DATETIME, @DateFrom, 102) AND CONVERT(DATETIME, @DateTo, 102))
GROUP BY SendBy";





            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                DateTime _d = _date.AddDays(-1);
                DateTime _dt = _date.AddDays(0);
                cmd.Parameters.Add("@User", SqlDbType.VarChar).Value = User;
                cmd.Parameters.Add("@DateFrom", SqlDbType.VarChar).Value = _d.ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@DateTo", SqlDbType.VarChar).Value = _dt.ToString("yyyy-MM-dd");
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            try
            {
                return Convert.ToInt16(dt.Rows[0][1].ToString());
            }
            catch (Exception ex)
            {
                return 0;
            }

        }

       
        private async Task<DataTable> Users()
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT        PName, MailBoxUsername, MailBoxPassword, ChallenorSystemUsername
FROM            PWords
WHERE        (NOT (MailBoxUsername IS NULL) AND MailBoxUsername <> '')";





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
        public async Task<Int32> GetSentMailsFromMailboxAsync(string _username, string _password, DateTime _date, string folderName = "INBOX.Sent")
        {
            var sentMails = new List<MimeMessage>();

            using (var client = new ImapClient())
            {
                try
                {
                    // 1. Connect to the IMAP server
                    await client.ConnectAsync("mail.challenorfinance.co.za", 993, true);

                    // 2. Authenticate
                    await client.AuthenticateAsync(_username, _password);

                    // 3. Select the Sent folder
                    // Most providers use "Sent" or "Sent Items". You might need to adjust this.
                    // You can list all folders using `client.Get=Folders(client.PersonalNamespaces[0])` to find the correct name.
                    IMailFolder sentFolder;
                    try
                    {
                        sentFolder = await client.GetFolderAsync(folderName);
                        await sentFolder.OpenAsync(FolderAccess.ReadOnly);
                    }
                    catch (FolderNotFoundException)
                    {
                        Console.WriteLine($"Error: Folder '{folderName}' not found on the IMAP server. " +
                                          "Common alternatives are 'Sent Items' or check your mail client for the exact name.");
                        return 0; // Return empty list
                    }


                    // 4. Search for messages
                    // We're searching in the "Sent" folder, which typically contains emails *sent by* the mailbox owner.
                    // To be extra sure, we can add a search criterion for the "FROM" address.
                    // However, if we assume the "Sent" folder only contains mails sent *from* this mailbox,
                    // the `SearchQuery.From(senderEmailAddress)` might be redundant but adds robustness.
                    // SearchQuery.From is case-insensitive.
                    DateTime yesterday = _date.AddDays(-1);
                    SearchQuery query;
                    query = SearchQuery.SentOn(yesterday);
                    //query = SearchQuery.All;
                    //var query = SearchQuery.SentOn(DateTime.Now.AddDays(-1));

                    // Find all UIDs (Unique IDs) of messages matching the query
                    var uids = await sentFolder.SearchAsync(query);

                    if (uids.Count == 0)
                    {
                        Console.WriteLine($"No emails found sent from '{_date.AddDays(-1).ToString("yyyy-MM-dd")}' in folder '{folderName}'. for User {_username}");
                        return 0;
                    }

                    Console.WriteLine($"Found {uids.Count} emails sent from '{_date.AddDays(-1).ToString("yyyy-MM-dd")}' in folder '{folderName}'. for User {_username}");
                    return uids.Count;
                    // 5. Retrieve the messages
                    // You can retrieve specific message parts or the full message.
                    // Fetching headers first can be more efficient if you only need subject/sender/date.
                    // If you need the full body, you'll fetch the full message.
                    //foreach (var uid in uids)
                    //{
                    //    try
                    //    {
                    //        // Fetch the full message. Use `sentFolder.FetchAsync` for parts or `sentFolder.GetMessageAsync` for full.
                    //        var message = await sentFolder.GetMessageAsync(uid);
                    //        sentMails.Add(message);
                    //        Console.WriteLine($" - Subject: {message.Subject} | To: {string.Join(", ", message.To)} | Date: {message.Date}");
                    //    }
                    //    catch (Exception ex)
                    //    {
                    //        Console.WriteLine($"Error retrieving message UID {uid}: {ex.Message}");
                    //    }
                    //}

                    // 6. Disconnect
                    await client.DisconnectAsync(true); // true to quit gracefully
                }
                catch (AuthenticationException ex)
                {
                    Console.WriteLine($"Authentication failed: {ex.Message} for User {_username}");
                    Console.WriteLine("Ensure your username and password are correct, and if using Gmail/Outlook, " +
                                      "you might need an App Password or to enable 'Less secure app access'.");
                }
                catch (ImapCommandException ex)
                {
                    Console.WriteLine($"IMAP command failed: {ex.Message}");
                }
                catch (ImapProtocolException ex)
                {
                    Console.WriteLine($"IMAP protocol error: {ex.Message}");
                }
                catch (System.Net.Sockets.SocketException ex)
                {
                    Console.WriteLine($"Network error: {ex.Message}");
                    Console.WriteLine("Check your internet connection or IMAP host/port.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"An unexpected error occurred: {ex.Message} for User {_username}");
                }
            }
            return 0;
        }

        public async Task ListFoldersAsync(string _username, string _password)
        {
            using (var client = new ImapClient())
            {
                try
                {
                    await client.ConnectAsync("mail.challenorfinance.co.za", 993, true);
                    await client.AuthenticateAsync(_username + "@challenorfinance.co.za", _password);

                    Console.WriteLine("\nAvailable IMAP Folders:");
                    foreach (var folder in await client.GetFoldersAsync(client.PersonalNamespaces[0]))
                    {
                        Console.WriteLine($"- {folder.FullName}");
                    }

                    await client.DisconnectAsync(true);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error listing folders: {ex.Message}");
                }
            }
        }


        private async Task UpdateEmails(string UserID, int Value,DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE       Daily_Communication
SET                Emails = @Value
WHERE        (Date = @Date) AND (Employee = @UserID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Date", SqlDbType.DateTime).Value = _date.AddDays(-1).ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@UserID", SqlDbType.VarChar).Value = UserID;
                cmd.Parameters.Add("@Value", SqlDbType.VarChar).Value = Value;

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                        _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task Add_DailyStatLine(string UserID, DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"INSERT INTO Daily_Communication
                         (Date, Employee, Calls)
VALUES        (@Date,@UserID, 0)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Date", SqlDbType.DateTime).Value = _date.AddDays(-1).ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@UserID", SqlDbType.VarChar).Value = UserID;
            
                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                        _db.WriteToEventLog(ex.Message + "Date is " + _date.AddDays(-1).ToString("yyyy-MM-dd"));

                }

            }
        }

        private async Task UpdateSMS(string UserID, int Value, DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE       Daily_Communication
SET                SMS = @Value
WHERE        (Date = @Date) AND (Employee = @UserID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Date", SqlDbType.DateTime).Value = _date.AddDays(-1).ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@UserID", SqlDbType.VarChar).Value = UserID;
                cmd.Parameters.Add("@Value", SqlDbType.VarChar).Value = Value;

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    //    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task UpdateWhatsApp(string UserID, int Value, DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE       Daily_Communication
SET                WhatsApp = @Value
WHERE        (Date = @Date) AND (Employee = @UserID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Date", SqlDbType.DateTime).Value = _date.AddDays(-1).ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@UserID", SqlDbType.VarChar).Value = UserID;
                cmd.Parameters.Add("@Value", SqlDbType.VarChar).Value = Value;

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    //    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task<cls_UserPBXData> getPBXData(string User, DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";



            ssql = @"SELECT PBX.extfield1 AS [user], COUNT(PBX.uniqueid) AS [Total Calls], SUM(PBX.duration) / 60 AS [Total Duration], PWords.PName
FROM     PBX INNER JOIN
                  PWords ON PBX.extfield1 = PWords.PBXUserToUsername
WHERE  (PBX.datetime BETWEEN CONVERT(DATETIME, @DateFrom, 102) AND CONVERT(DATETIME, @DateTo, 102)) AND (PWords.PName = @User) 
GROUP BY PBX.extfield1, PWords.PName";





            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                DateTime _d = _date.AddDays(-1);
                DateTime _dt = _date.AddDays(0);
                cmd.Parameters.Add("@User", SqlDbType.VarChar).Value = User;
                cmd.Parameters.Add("@DateFrom", SqlDbType.VarChar).Value = _d.ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@DateTo", SqlDbType.VarChar).Value = _dt.ToString("yyyy-MM-dd");
                da.SelectCommand = cmd;
                da.Fill(dt);

            }
            try
            {
                cls_UserPBXData cls_UserPBXData = new cls_UserPBXData();
                cls_UserPBXData.TotalCalls = Convert.ToInt32(dt.Rows[0][1].ToString());
                cls_UserPBXData.duration = dt.Rows[0][2].ToString();

                return cls_UserPBXData;
            }
            catch (Exception ex)
            {
                return null;
            }

        }
        private async Task UpdatePBX(string UserID, cls_UserPBXData UserData, DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE Daily_Communication
SET          Calls = @Calls, CallMin = @CallMin
WHERE  (Date = @Date) AND (Employee = @UserID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            { 
                try
                {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Date", SqlDbType.DateTime).Value = _date.AddDays(-1).ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@UserID", SqlDbType.VarChar).Value = UserID;
                cmd.Parameters.Add("@Calls", SqlDbType.VarChar).Value = UserData.TotalCalls;
                cmd.Parameters.Add("@CallMin", SqlDbType.VarChar).Value = UserData.duration;

               
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    //    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private void MoveFiles(string sourcePath, string DestinationPath, string FileName)
        {
            DateTime d = DateTime.Now;
            if (!Directory.Exists(DestinationPath))
                Directory.CreateDirectory(DestinationPath);

            File.Move(sourcePath + FileName, DestinationPath + @"\" + FileName);
        }

        public async Task<DataTable> ExtractFixedWidthDataFile1(string filePath, int[] fieldLengths)
        {
            DataTable dataTable = new DataTable("FixedWidthData"); // Create a new DataTable

            // Define columns for the DataTable
            // Ensure these column names match how you access them later (e.g., row["Field1"])
            dataTable.Columns.Add("Field1", typeof(string));
            dataTable.Columns.Add("Field2", typeof(string));
            dataTable.Columns.Add("Field3", typeof(string));
            dataTable.Columns.Add("Field4", typeof(string)); // Matching the int type
            dataTable.Columns.Add("Field5", typeof(string));

            int lineNumber = 16;

            // Use StreamReader to read the file line by line
            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    int currentPosition = 0;
                    DataRow newRow = dataTable.NewRow(); // Create a new row for the DataTable

                    try
                    {
                        // Ensure the line is long enough for all fields
                        int totalExpectedLength = 0;
                        foreach (int length in fieldLengths)
                        {
                            totalExpectedLength += length;
                        }

                        if (line.Length < totalExpectedLength)
                        {
                            Console.WriteLine($"Warning: Line {lineNumber} is shorter than expected total length ({line.Length} < {totalExpectedLength}). Skipping or partial extraction.");
                            // For this example, we'll try to extract what's available up to the line's end.
                        }

                        // Extract each field based on its defined length and assign to DataRow
                        // Field 1 (string)
                        int length1 = fieldLengths[0];
                        newRow["Field1"] = GetSubstringSafely(line, currentPosition, length1).Trim();
                        currentPosition += length1;

                        // Field 2 (string)
                        int length2 = fieldLengths[1];
                        newRow["Field2"] = GetSubstringSafely(line, currentPosition, length2).Trim();
                        currentPosition += length2;

                        // Field 3 (integer - requires parsing)
                        int length3 = fieldLengths[2];
                        newRow["Field3"] = GetSubstringSafely(line, currentPosition, length3).Trim();
                        currentPosition += length3;

                        // Field 4 (string)
                        int length4 = fieldLengths[3];
                        newRow["Field4"] = GetSubstringSafely(line, currentPosition, length4).Trim();
                        currentPosition += length4;

                        // Field 5 (string)
                        int length5 = fieldLengths[4];
                        newRow["Field5"] = GetSubstringSafely(line, currentPosition, length5).Trim();
                        currentPosition += length5;

                        dataTable.Rows.Add(newRow); // Add the populated row to the DataTable
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        Console.WriteLine($"Error: Line {lineNumber} is malformed or shorter than expected. Could not extract all fields. Line: '{line}'");
                        // Continue to the next line if a line is malformed
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing line {lineNumber}: {ex.Message}. Line: '{line}'");
                    }
                }
            }
            return dataTable;
        }

        public async Task<DataTable> ExtractFixedWidthDataFile2(string filePath, int[] fieldLengths)
        {
            DataTable dataTable = new DataTable("FixedWidthData"); // Create a new DataTable

            // Define columns for the DataTable
            // Ensure these column names match how you access them later (e.g., row["Field1"])
            dataTable.Columns.Add("Field1", typeof(string));
            dataTable.Columns.Add("Field2", typeof(string));


            int lineNumber = 16;

            // Use StreamReader to read the file line by line
            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    int currentPosition = 0;
                    DataRow newRow = dataTable.NewRow(); // Create a new row for the DataTable

                    try
                    {
                        // Ensure the line is long enough for all fields
                        int totalExpectedLength = 0;
                        foreach (int length in fieldLengths)
                        {
                            totalExpectedLength += length;
                        }

                        if (line.Length < totalExpectedLength)
                        {
                            Console.WriteLine($"Warning: Line {lineNumber} is shorter than expected total length ({line.Length} < {totalExpectedLength}). Skipping or partial extraction.");
                            // For this example, we'll try to extract what's available up to the line's end.
                        }

                        // Extract each field based on its defined length and assign to DataRow
                        // Field 1 (string)
                        int length1 = fieldLengths[0];
                        newRow["Field1"] = GetSubstringSafely(line, currentPosition, length1).Trim();
                        currentPosition += length1;

                        // Field 2 (string)
                        int length2 = fieldLengths[1];
                        newRow["Field2"] = GetSubstringSafely(line, currentPosition, length2).Trim();
                        currentPosition += length2;

                     

                        dataTable.Rows.Add(newRow); // Add the populated row to the DataTable
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        Console.WriteLine($"Error: Line {lineNumber} is malformed or shorter than expected. Could not extract all fields. Line: '{line}'");
                        // Continue to the next line if a line is malformed
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing line {lineNumber}: {ex.Message}. Line: '{line}'");
                    }
                }
            }
            return dataTable;
        }
        private static string GetSubstringSafely(string s, int startIndex, int length)
        {
            if (startIndex >= s.Length)
            {
                return string.Empty; // Start index is beyond string length
            }
            if (startIndex + length > s.Length)
            {
                return s.Substring(startIndex); // Get remaining part of the string
            }
            return s.Substring(startIndex, length);
        }

        private async Task UpdateComments(string UserID, int Value, DateTime _date)
        {
            clsDatabase _db = new clsDatabase();
            SqlCommand cmd = new SqlCommand();
            DataSet ds = new DataSet();
            DataTable dt = new DataTable();
            string ssql = "";

            ssql =
          @"UPDATE       Daily_Communication
SET                Comments = @Value
WHERE        (Date = @Date) AND (Employee = @UserID)";


            SqlDataAdapter da = new SqlDataAdapter();
            using (SqlConnection connection = new SqlConnection(_db.ConnectionString()))
            {
                connection.Open();
                cmd.Connection = connection;
                cmd.CommandText = ssql;
                cmd.Parameters.Add("@Date", SqlDbType.DateTime).Value = _date.AddDays(-1).ToString("yyyy-MM-dd");
                cmd.Parameters.Add("@UserID", SqlDbType.VarChar).Value = UserID;
                cmd.Parameters.Add("@Value", SqlDbType.VarChar).Value = Value;

                try
                {
                    await cmd.ExecuteNonQueryAsync();

                }
                catch (Exception ex)
                {
                    //    _db.WriteToEventLog(ex.Message);

                }

            }
        }

        private async Task<DataTable> LoadExcel(string FilePath, string Header)
        {

            System.Data.DataTable dtexcel = new System.Data.DataTable();
            //bool hasHeaders = false;
            //string HDR = "No";
            string strConn = @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + FilePath + ";OLE DB Services = -2;Extended Properties='Excel 12.0;HDR=NO;IMEX=" + Header + "'";
            //OleDbConnection conn = new OleDbConnection(strConn);
            //conn.Open();
            //DataTable schemaTable = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, New Object() { Nothing, Nothing, Nothing, "TABLE"})

            using (OleDbConnection conn = new OleDbConnection(strConn))
            {
                conn.Open();

                System.Data.DataTable schemaTable = conn.GetOleDbSchemaTable(
           OleDbSchemaGuid.Tables,
           new object[] { null, null, null, "TABLE" });
                DataRow schemaRow = schemaTable.Rows[0];
                string sheet = schemaRow["TABLE_NAME"].ToString();
                OleDbDataAdapter objDA = new System.Data.OleDb.OleDbDataAdapter("select * from [" + sheet + "]", conn);
                DataSet excelDataSet = new DataSet();
                objDA.Fill(excelDataSet);
                objDA.Fill(dtexcel);
                conn.Close();
                conn.Dispose();
                objDA.Dispose();
            }


            return dtexcel;


        }

        static async Task<DataTable> GetDataTableFromCsv(string path, bool isFirstRowHeader)
        {
            string header = isFirstRowHeader ? "Yes" : "No";

            string pathOnly = Path.GetDirectoryName(path);
            string fileName = Path.GetFileName(path);

            string sql = @"SELECT * FROM [" + fileName + "]";

            using (OleDbConnection connection = new OleDbConnection(
                      @"Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + pathOnly +
                      ";Extended Properties=\"Text;HDR=" + header + "\""))
            using (OleDbCommand command = new OleDbCommand(sql, connection))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
            {
                System.Data.DataTable dataTable = new System.Data.DataTable();
                dataTable.Locale = CultureInfo.CurrentCulture;
                adapter.Fill(dataTable);
                return dataTable;
            }
        }

    }
}
